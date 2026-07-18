namespace WinClipboard.Application.Clipboard.Contracts;

/// <summary>
/// 包含一页适合选择器展示的历史数据，以及查询时匹配条目的总数。
/// </summary>
public sealed record ClipboardHistoryPage(
	IReadOnlyList<ClipboardItemSummary> Items,
	int TotalCount);
