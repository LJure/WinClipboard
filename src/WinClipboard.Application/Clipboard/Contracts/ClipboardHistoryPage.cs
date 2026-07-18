namespace WinClipboard.Application.Clipboard.Contracts;

/// <summary>
/// Contains one requested page of selector-safe history data and the total number
/// of matching entries at the time of the query.
/// </summary>
public sealed record ClipboardHistoryPage(
	IReadOnlyList<ClipboardItemSummary> Items,
	int TotalCount);
