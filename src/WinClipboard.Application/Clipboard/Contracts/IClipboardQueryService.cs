using WinClipboard.Domain.Clipboard;

namespace WinClipboard.Application.Clipboard.Contracts;

/// <summary>
/// 定义 WinUI 层可使用的只读历史操作。结果使用 DTO 而非数据库实体，
/// 且可能在 UI 线程外完成。
/// </summary>
public interface IClipboardQueryService
{
	/// <summary>
	/// 按应用当前历史策略查询一页记录。
	/// </summary>
	/// <param name="query">分页、搜索和置顶筛选参数。</param>
	/// <param name="cancellationToken">用于取消过期的选择器或搜索请求。</param>
	/// <returns>一页适合选择器展示的条目摘要。</returns>
	Task<ClipboardHistoryPage> QueryHistoryAsync(
		ClipboardHistoryQuery query,
		CancellationToken cancellationToken);

	/// <summary>
	/// 为后续预览或编辑器界面获取一条完整快照。
	/// </summary>
	/// <param name="itemId">要获取的条目。</param>
	/// <param name="cancellationToken">当选中条目变化时取消请求。</param>
	/// <returns>条目存在时返回快照；否则返回 null。</returns>
	Task<ClipboardItem?> GetItemAsync(
		ClipboardItemId itemId,
		CancellationToken cancellationToken);
}
