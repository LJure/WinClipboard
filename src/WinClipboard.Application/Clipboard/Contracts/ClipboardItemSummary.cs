using WinClipboard.Domain.Clipboard;

namespace WinClipboard.Application.Clipboard.Contracts;

/// <summary>
/// 为一条历史记录提供适合列表展示的元数据，而不暴露其完整剪贴板载荷。
/// 选择器使用此 DTO 进行虚拟化和搜索。
/// </summary>
public sealed record ClipboardItemSummary(
	ClipboardItemId Id,
	DateTimeOffset CreatedAt,
	ClipboardFormatKind PrimaryFormat,
	string PreviewText,
	bool IsPinned,
	string? SourceApplication);
