namespace WinClipboard.Application.Clipboard.Ports;

/// <summary>
/// 定义系统剪贴板文本监听器的生命周期。实现必须将消息循环与耗时读取、
/// 持久化操作隔离，且停止后不再向采集入口提交新事件。
/// </summary>
public interface IClipboardTextMonitor : IAsyncDisposable
{
	/// <summary>启动系统剪贴板监听，并将读取结果提交至指定入口。</summary>
	/// <param name="sink">接收文本采集结果的应用层入口。</param>
	/// <param name="cancellationToken">取消监听器启动等待。</param>
	/// <returns>表示异步启动操作的任务。</returns>
	Task StartAsync(IClipboardTextCaptureSink sink, CancellationToken cancellationToken);

	/// <summary>停止监听器并等待消息窗口退出。</summary>
	/// <param name="cancellationToken">取消停止等待。</param>
	/// <returns>表示异步停止操作的任务。</returns>
	Task StopAsync(CancellationToken cancellationToken);
}
