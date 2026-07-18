using WinClipboard.Domain.Clipboard;

namespace WinClipboard.Application.Clipboard.Contracts;

/// <summary>
/// Supplies list-safe metadata for one history item without exposing its full
/// clipboard payload. The selector uses this DTO for virtualization and search.
/// </summary>
public sealed record ClipboardItemSummary(
	ClipboardItemId Id,
	DateTimeOffset CreatedAt,
	ClipboardFormatKind PrimaryFormat,
	string PreviewText,
	bool IsPinned,
	string? SourceApplication);
