using WinClipboard.Application.Clipboard.Contracts;
using WinClipboard.Application.Clipboard.Ports;
using WinClipboard.Domain.Clipboard;

namespace WinClipboard.Application.Clipboard;

/// <summary>
/// 将系统文本采集结果转换为领域快照并写入历史存储。此服务是 Windows 监听器
/// 与持久化端口之间的唯一应用层编排点，后续去重和敏感内容规则也将在此接入。
/// </summary>
public sealed class ClipboardCaptureService : IClipboardTextCaptureSink
{
	private readonly IClipboardHistoryStore _store;

	/// <summary>使用指定历史存储端口初始化采集服务。</summary>
	/// <param name="store">负责原子保存剪贴板快照的存储端口。</param>
	/// <exception cref="ArgumentNullException">当 <paramref name="store"/> 为 null 时引发。</exception>
	public ClipboardCaptureService(IClipboardHistoryStore store)
	{
		_store = store ?? throw new ArgumentNullException(nameof(store));
	}

	/// <inheritdoc />
	public Task CaptureAsync(ClipboardTextCapture capture, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(capture);
		var item = ClipboardItem.CaptureText(capture.Text, capture.CapturedAt, capture.SourceApplication);

		return _store.StoreAsync(item, cancellationToken);
	}
}
