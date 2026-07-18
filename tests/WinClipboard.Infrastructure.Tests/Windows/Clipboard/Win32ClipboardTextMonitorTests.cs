using System.Collections.Concurrent;
using WinClipboard.Application.Clipboard.Contracts;
using WinClipboard.Application.Clipboard.Ports;
using WinClipboard.Infrastructure.Windows.Clipboard;

namespace WinClipboard.Infrastructure.Tests.Windows.Clipboard;

/// <summary>
/// 验证 Win32 message-only window 能在真实 Windows 进程中注册、运行并干净停止。
/// 测试不写入系统剪贴板，只在收到外部通知时忽略其内容。
/// </summary>
public sealed class Win32ClipboardTextMonitorTests
{
	/// <summary>确认原生监听器启动后可被取消并停止，且不产生后台异常。</summary>
	[Fact]
	public async Task StartThenStopAsync_RegistersAndStopsMessageWindow()
	{
		await using var monitor = new Win32ClipboardTextMonitor();
		var failures = new ConcurrentQueue<Exception>();
		monitor.CaptureFailed += (_, exception) => failures.Enqueue(exception);
		using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(5));

		await monitor.StartAsync(new IgnoringCaptureSink(), cancellation.Token);
		await monitor.StopAsync(cancellation.Token);

		Assert.Empty(failures);
	}

	/// <summary>测试用应用层接收器：不持久化外部剪贴板内容。</summary>
	private sealed class IgnoringCaptureSink : IClipboardTextCaptureSink
	{
		public Task CaptureAsync(ClipboardTextCapture capture, CancellationToken cancellationToken)
		{
			return Task.CompletedTask;
		}
	}
}
