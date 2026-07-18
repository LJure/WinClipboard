using Microsoft.UI.Xaml;
using WinClipboard.Application.Clipboard;
using WinClipboard.Infrastructure.Storage.Sqlite;
using WinClipboard.Infrastructure.Windows.Clipboard;

namespace WinClipboard.Desktop;

/// <summary>
/// 应用程序入口，以及进程范围 WinUI 窗口引用的所有者。
/// 此 UI 层类型负责创建应用外壳，并在启动后接入剪贴板文本采集服务。
/// </summary>
public partial class App : Microsoft.UI.Xaml.Application
{
	private Win32ClipboardTextMonitor? _clipboardTextMonitor;
    /// <summary>
    /// 获取主应用窗口。需要窗口引用的对话框、选择器和互操作代码可使用 <c>App.Window</c>。
    /// </summary>
    public static Window Window { get; private set; } = null!;

    /// <summary>
    /// 获取 UI 线程调度队列。后台回调必须通过 <c>App.DispatcherQueue</c> 切回 UI 线程。
    /// 使用完整类型名以避免与 <see cref="Windows.System.DispatcherQueue"/> 发生 CS0104 歧义。
    /// </summary>
    public static Microsoft.UI.Dispatching.DispatcherQueue DispatcherQueue { get; private set; } = null!;

    /// <summary>
    /// 获取原生窗口句柄（HWND），供文件选择器、<c>DataTransferManager</c> 和需要
    /// <c>InitializeWithWindow</c> 的 WinRT 互操作使用。
    /// </summary>
    public static nint WindowHandle =>
        WinRT.Interop.WindowNative.GetWindowHandle(Window);

    /// <summary>在创建首个窗口前初始化应用资源。</summary>
    public App()
    {
        InitializeComponent();
    }

    /// <summary>为本次启动请求创建并激活主应用窗口。</summary>
    /// <param name="args">启动请求及进程的上下文信息。</param>
	protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
	{
		Window = new MainWindow();
		DispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
		Window.Closed += (_, _) => _ = StopClipboardCaptureAsync();
		Window.Activate();
		_ = StartClipboardCaptureAsync();
	}

	/// <summary>
	/// 启动开发配置的文本采集链路。UI 不直接访问 Win32 或 SQLite，而是只负责将
	/// 基础设施实现组合到应用层端口中。
	/// </summary>
	private async Task StartClipboardCaptureAsync()
	{
		var monitor = new Win32ClipboardTextMonitor();
		monitor.CaptureFailed += OnClipboardCaptureFailed;

		try
		{
			var dataDirectory = Path.Combine(
				Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
				"WinClipboard",
				"dev-codex");
			var store = new SqliteClipboardHistoryStore(
				new SqliteClipboardHistoryStoreOptions(Path.Combine(dataDirectory, "history.sqlite3")));
			var captureService = new ClipboardCaptureService(store);

			await store.InitializeAsync(CancellationToken.None);
			await monitor.StartAsync(captureService, CancellationToken.None);
			_clipboardTextMonitor = monitor;
		}
		catch (Exception exception)
		{
			System.Diagnostics.Debug.WriteLine($"启动剪贴板文本采集失败：{exception}");
			monitor.CaptureFailed -= OnClipboardCaptureFailed;
			await monitor.DisposeAsync();
		}
	}

	/// <summary>在主窗口关闭时停止后台消息窗口和仍在排队的读取操作。</summary>
	private async Task StopClipboardCaptureAsync()
	{
		var monitor = Interlocked.Exchange(ref _clipboardTextMonitor, null);
		if (monitor is null)
		{
			return;
		}

		monitor.CaptureFailed -= OnClipboardCaptureFailed;
		await monitor.DisposeAsync();
	}

	/// <summary>将后台采集异常输出到调试窗口，避免异常进入 Win32 消息循环。</summary>
	private static void OnClipboardCaptureFailed(object? sender, Exception exception)
	{
		System.Diagnostics.Debug.WriteLine($"剪贴板文本采集失败：{exception}");
	}
}
