namespace WinClipboard.Application.Clipboard.Contracts;

/// <summary>
/// 表示基础设施从系统剪贴板读出的文本采集结果。此 DTO 不包含 Win32 句柄，
/// 因而应用层可以在不依赖 Windows API 的情况下完成持久化编排和测试。
/// </summary>
public sealed record ClipboardTextCapture(
	string Text,
	DateTimeOffset CapturedAt,
	string? SourceApplication = null);
