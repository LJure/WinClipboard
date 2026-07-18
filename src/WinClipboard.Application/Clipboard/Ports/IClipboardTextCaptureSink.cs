using WinClipboard.Application.Clipboard.Contracts;

namespace WinClipboard.Application.Clipboard.Ports;

/// <summary>
/// 定义系统剪贴板监听器向应用层提交文本采集结果的入口。监听器不直接访问
/// SQLite，从而保证 Windows 集成、去重策略和持久化实现可以独立演进。
/// </summary>
public interface IClipboardTextCaptureSink
{
	/// <summary>处理一条从系统剪贴板读取的文本采集结果。</summary>
	/// <param name="capture">包含原始文本与采集元数据的结果。</param>
	/// <param name="cancellationToken">在持久化开始前取消采集处理。</param>
	/// <returns>表示异步处理操作的任务。</returns>
	Task CaptureAsync(ClipboardTextCapture capture, CancellationToken cancellationToken);
}
