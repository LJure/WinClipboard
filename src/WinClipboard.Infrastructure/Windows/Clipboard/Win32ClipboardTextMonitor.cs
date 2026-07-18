using System.ComponentModel;
using System.Runtime.InteropServices;
using WinClipboard.Application.Clipboard.Contracts;
using WinClipboard.Application.Clipboard.Ports;

namespace WinClipboard.Infrastructure.Windows.Clipboard;

/// <summary>
/// 通过 message-only window 接收 <c>WM_CLIPBOARDUPDATE</c>，并在后台串行读取
/// Unicode 文本。Win32 消息循环只处理通知；可能遇到占用和延迟写入的剪贴板读取
/// 会排队到后台任务，避免阻塞 UI 或后续系统消息。
/// </summary>
public sealed class Win32ClipboardTextMonitor : IClipboardTextMonitor
{
	private const uint WmClipboardUpdate = 0x031D;
	private const uint WmClose = 0x0010;
	private const uint WmDestroy = 0x0002;
	private const uint WmNcCreate = 0x0081;
	private const int GwlpUserData = -21;
	private const uint CfUnicodeText = 13;
	private static readonly IntPtr HwndMessage = new(-3);
	private static readonly string WindowClassName = $"WinClipboard.MessageOnlyWindow.{Guid.NewGuid():N}";
	private static readonly WindowProcedureDelegate WindowProcedureDelegateInstance = WindowProcedure;
	private static readonly object WindowClassLock = new();
	private static ushort _windowClassAtom;

	private readonly object _captureQueueLock = new();
	private readonly CancellationTokenSource _lifetimeCancellation = new();
	private Task _captureQueue = Task.CompletedTask;
	private TaskCompletionSource _started = CreateCompletionSource();
	private TaskCompletionSource _stopped = CreateCompletionSource();
	private IClipboardTextCaptureSink? _sink;
	private Thread? _messageThread;
	private IntPtr _windowHandle;
	private GCHandle _selfHandle;
	private bool _isStarted;

	/// <summary>
	/// 发生监听或读取异常时发布诊断事件。事件处理器必须快速返回，且不得抛出异常，
	/// 因为它运行在监听器的后台任务上。
	/// </summary>
	public event EventHandler<Exception>? CaptureFailed;

	/// <inheritdoc />
	public async Task StartAsync(IClipboardTextCaptureSink sink, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(sink);
		if (!OperatingSystem.IsWindows())
		{
			throw new PlatformNotSupportedException("Win32 剪贴板监听器只能在 Windows 上运行。");
		}

		if (_isStarted)
		{
			throw new InvalidOperationException("Win32 剪贴板监听器已经启动。");
		}

		_sink = sink;
		_isStarted = true;
		_messageThread = new Thread(MessageLoop)
		{
			IsBackground = true,
			Name = "WinClipboard.ClipboardMonitor",
		};
		_messageThread.Start();

		await _started.Task.WaitAsync(cancellationToken);
	}

	/// <inheritdoc />
	public async Task StopAsync(CancellationToken cancellationToken)
	{
		if (!_isStarted)
		{
			return;
		}

		_lifetimeCancellation.Cancel();
		var windowHandle = _windowHandle;
		if (windowHandle != IntPtr.Zero)
		{
			PostMessage(windowHandle, WmClose, IntPtr.Zero, IntPtr.Zero);
		}

		await _stopped.Task.WaitAsync(cancellationToken);
		Task captureQueue;
		lock (_captureQueueLock)
		{
			captureQueue = _captureQueue;
		}

		await captureQueue.WaitAsync(cancellationToken);
	}

	/// <summary>释放监听器拥有的线程同步资源，并确保消息窗口已经停止。</summary>
	/// <returns>表示异步释放操作的任务。</returns>
	public async ValueTask DisposeAsync()
	{
		await StopAsync(CancellationToken.None);
		_lifetimeCancellation.Dispose();
	}

	/// <summary>创建并运行 message-only window 的专用消息循环。</summary>
	private void MessageLoop()
	{
		try
		{
			EnsureWindowClass();
			_selfHandle = GCHandle.Alloc(this);
			var moduleHandle = GetModuleHandle(null);
			_windowHandle = CreateWindowEx(
				0,
				WindowClassName,
				string.Empty,
				0,
				0,
				0,
				0,
				0,
				HwndMessage,
				IntPtr.Zero,
				moduleHandle,
				GCHandle.ToIntPtr(_selfHandle));
			if (_windowHandle == IntPtr.Zero)
			{
				throw new Win32Exception(Marshal.GetLastWin32Error(), "无法创建剪贴板监听 message-only window。");
			}

			if (!AddClipboardFormatListener(_windowHandle))
			{
				throw new Win32Exception(Marshal.GetLastWin32Error(), "无法注册 WM_CLIPBOARDUPDATE 监听器。");
			}

			_started.TrySetResult();
			while (GetMessage(out var message, IntPtr.Zero, 0, 0) > 0)
			{
				TranslateMessage(ref message);
				DispatchMessage(ref message);
			}
		}
		catch (Exception exception)
		{
			_started.TrySetException(exception);
			PublishFailure(exception);
		}
		finally
		{
			if (_windowHandle != IntPtr.Zero)
			{
				RemoveClipboardFormatListener(_windowHandle);
				DestroyWindow(_windowHandle);
				_windowHandle = IntPtr.Zero;
			}

			if (_selfHandle.IsAllocated)
			{
				_selfHandle.Free();
			}

			_stopped.TrySetResult();
		}
	}

	/// <summary>将系统通知转换为串行后台读取任务。</summary>
	private void QueueCapture()
	{
		lock (_captureQueueLock)
		{
			_captureQueue = _captureQueue.ContinueWith(
				static (_, state) => ((Win32ClipboardTextMonitor)state!).CaptureTextAsync(),
				this,
				CancellationToken.None,
				TaskContinuationOptions.None,
				TaskScheduler.Default).Unwrap();
		}
	}

	/// <summary>带短暂退避重试地读取文本，并提交给应用层采集入口。</summary>
	private async Task CaptureTextAsync()
	{
		try
		{
			for (var attempt = 0; attempt < 3; attempt++)
			{
				if (TryReadUnicodeText(out var text))
				{
					await _sink!.CaptureAsync(
						new ClipboardTextCapture(text, DateTimeOffset.UtcNow),
						_lifetimeCancellation.Token);
					return;
				}

				await Task.Delay(TimeSpan.FromMilliseconds(25 * (attempt + 1)), _lifetimeCancellation.Token);
			}
		}
		catch (OperationCanceledException) when (_lifetimeCancellation.IsCancellationRequested)
		{
			// 停止过程取消待处理读取属于预期控制流，无需记录为错误。
		}
		catch (Exception exception)
		{
			PublishFailure(exception);
		}
	}

	/// <summary>尝试从当前系统剪贴板读取完整 Unicode 文本。</summary>
	private static bool TryReadUnicodeText(out string text)
	{
		text = string.Empty;
		if (!OpenClipboard(IntPtr.Zero))
		{
			return false;
		}

		try
		{
			var handle = GetClipboardData(CfUnicodeText);
			if (handle == IntPtr.Zero)
			{
				return false;
			}

			var data = GlobalLock(handle);
			if (data == IntPtr.Zero)
			{
				return false;
			}

			try
			{
				text = Marshal.PtrToStringUni(data) ?? string.Empty;
				return true;
			}
			finally
			{
				GlobalUnlock(handle);
			}
		}
		finally
		{
			CloseClipboard();
		}
	}

	/// <summary>注册供所有监听器实例共享的窗口类。</summary>
	private static void EnsureWindowClass()
	{
		lock (WindowClassLock)
		{
			if (_windowClassAtom != 0)
			{
				return;
			}

			var windowClass = new WindowClassEx
			{
				Size = (uint)Marshal.SizeOf<WindowClassEx>(),
				WindowProcedure = WindowProcedureDelegateInstance,
				Instance = GetModuleHandle(null),
				ClassName = WindowClassName,
			};
			_windowClassAtom = RegisterClassEx(ref windowClass);
			if (_windowClassAtom == 0)
			{
				throw new Win32Exception(Marshal.GetLastWin32Error(), "无法注册剪贴板监听窗口类。");
			}
		}
	}

	/// <summary>处理 message-only window 消息，并将实例数据绑定到窗口用户数据槽。</summary>
	private static IntPtr WindowProcedure(IntPtr windowHandle, uint message, IntPtr wParam, IntPtr lParam)
	{
		if (message == WmNcCreate)
		{
			var createStructure = Marshal.PtrToStructure<CreateStructure>(lParam);
			SetWindowUserData(windowHandle, createStructure.CreateParameters);
		}

		var userData = GetWindowUserData(windowHandle);
		if (userData != IntPtr.Zero && GCHandle.FromIntPtr(userData).Target is Win32ClipboardTextMonitor monitor)
		{
			if (message == WmClipboardUpdate)
			{
				monitor.QueueCapture();
				return IntPtr.Zero;
			}

			if (message == WmClose)
			{
				DestroyWindow(windowHandle);
				return IntPtr.Zero;
			}
		}

		if (message == WmDestroy)
		{
			PostQuitMessage(0);
			return IntPtr.Zero;
		}

		return DefWindowProc(windowHandle, message, wParam, lParam);
	}

	/// <summary>发布后台监听或读取异常，防止异常逸出消息循环。</summary>
	private void PublishFailure(Exception exception)
	{
		try
		{
			CaptureFailed?.Invoke(this, exception);
		}
		catch
		{
			// 诊断订阅者不得影响剪贴板监听器的可用性。
		}
	}

	/// <summary>创建支持异步延续的任务完成源。</summary>
	private static TaskCompletionSource CreateCompletionSource()
	{
		return new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
	}

	/// <summary>取得窗口用户数据，同时兼容 x86 与 x64 的 User32 导出名称。</summary>
	private static IntPtr GetWindowUserData(IntPtr windowHandle)
	{
		return IntPtr.Size == sizeof(long)
			? GetWindowLongPtr64(windowHandle, GwlpUserData)
			: new IntPtr(GetWindowLong32(windowHandle, GwlpUserData));
	}

	/// <summary>设置窗口用户数据，同时兼容 x86 与 x64 的 User32 导出名称。</summary>
	private static void SetWindowUserData(IntPtr windowHandle, IntPtr value)
	{
		if (IntPtr.Size == sizeof(long))
		{
			SetWindowLongPtr64(windowHandle, GwlpUserData, value);
			return;
		}

		SetWindowLong32(windowHandle, GwlpUserData, value.ToInt32());
	}

	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	private delegate IntPtr WindowProcedureDelegate(IntPtr windowHandle, uint message, IntPtr wParam, IntPtr lParam);

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct WindowClassEx
	{
		public uint Size;
		public uint Style;
		public WindowProcedureDelegate WindowProcedure;
		public int ClassExtraBytes;
		public int WindowExtraBytes;
		public IntPtr Instance;
		public IntPtr Icon;
		public IntPtr Cursor;
		public IntPtr BackgroundBrush;
		public string? MenuName;
		public string ClassName;
		public IntPtr SmallIcon;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct CreateStructure
	{
		public IntPtr CreateParameters;
		public IntPtr Instance;
		public IntPtr Menu;
		public IntPtr ParentWindow;
		public int Height;
		public int Width;
		public int Y;
		public int X;
		public int Style;
		public IntPtr Name;
		public IntPtr Class;
		public uint ExtendedStyle;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct Message
	{
		public IntPtr WindowHandle;
		public uint MessageId;
		public IntPtr WParam;
		public IntPtr LParam;
		public uint Time;
		public Point Point;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct Point
	{
		public int X;
		public int Y;
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern ushort RegisterClassEx(ref WindowClassEx windowClass);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern IntPtr CreateWindowEx(
		uint extendedStyle,
		string className,
		string windowName,
		uint style,
		int x,
		int y,
		int width,
		int height,
		IntPtr parentWindow,
		IntPtr menu,
		IntPtr instance,
		IntPtr parameter);

	[DllImport("user32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool AddClipboardFormatListener(IntPtr windowHandle);

	[DllImport("user32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool RemoveClipboardFormatListener(IntPtr windowHandle);

	[DllImport("user32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool DestroyWindow(IntPtr windowHandle);

	[DllImport("user32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool PostMessage(IntPtr windowHandle, uint message, IntPtr wParam, IntPtr lParam);

	[DllImport("user32.dll")]
	private static extern int GetMessage(out Message message, IntPtr windowHandle, uint minimumFilter, uint maximumFilter);

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool TranslateMessage(ref Message message);

	[DllImport("user32.dll")]
	private static extern IntPtr DispatchMessage(ref Message message);

	[DllImport("user32.dll")]
	private static extern IntPtr DefWindowProc(IntPtr windowHandle, uint message, IntPtr wParam, IntPtr lParam);

	[DllImport("user32.dll")]
	private static extern void PostQuitMessage(int exitCode);

	[DllImport("user32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool OpenClipboard(IntPtr windowHandle);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern IntPtr GetClipboardData(uint format);

	[DllImport("user32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool CloseClipboard();

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern IntPtr GlobalLock(IntPtr memoryHandle);

	[DllImport("kernel32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GlobalUnlock(IntPtr memoryHandle);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern IntPtr GetModuleHandle(string? moduleName);

	[DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
	private static extern IntPtr GetWindowLongPtr64(IntPtr windowHandle, int index);

	[DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
	private static extern IntPtr SetWindowLongPtr64(IntPtr windowHandle, int index, IntPtr value);

	[DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
	private static extern int GetWindowLong32(IntPtr windowHandle, int index);

	[DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
	private static extern int SetWindowLong32(IntPtr windowHandle, int index, int value);
}
