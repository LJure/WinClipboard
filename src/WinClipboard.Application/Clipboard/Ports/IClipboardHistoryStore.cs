using WinClipboard.Application.Clipboard.Contracts;
using WinClipboard.Domain.Clipboard;

namespace WinClipboard.Application.Clipboard.Ports;

/// <summary>
/// 定义应用层需要的剪贴板历史持久化能力。SQLite 等具体存储实现位于
/// Infrastructure 层，Application 只能依赖此端口。
/// </summary>
public interface IClipboardHistoryStore
{
	/// <summary>初始化存储架构，使后续读写可以安全执行。</summary>
	/// <param name="cancellationToken">取消初始化等待或 I/O 操作。</param>
	/// <returns>表示异步初始化操作的任务。</returns>
	Task InitializeAsync(CancellationToken cancellationToken);

	/// <summary>将一个完整的剪贴板快照原子写入历史记录。</summary>
	/// <param name="item">要持久化的快照。</param>
	/// <param name="cancellationToken">在事务提交前取消写入操作。</param>
	/// <returns>表示异步写入操作的任务。</returns>
	Task StoreAsync(ClipboardItem item, CancellationToken cancellationToken);

	/// <summary>根据分页和搜索条件查询适合选择器展示的历史记录。</summary>
	/// <param name="query">经应用层校验的查询参数。</param>
	/// <param name="cancellationToken">取消过期的选择器查询。</param>
	/// <returns>一页历史条目摘要及其匹配总数。</returns>
	Task<ClipboardHistoryPage> QueryAsync(ClipboardHistoryQuery query, CancellationToken cancellationToken);

	/// <summary>按稳定标识符读取一条完整剪贴板快照。</summary>
	/// <param name="itemId">要读取的条目标识符。</param>
	/// <param name="cancellationToken">取消详情读取操作。</param>
	/// <returns>条目存在时返回快照；否则返回 null。</returns>
	Task<ClipboardItem?> GetAsync(ClipboardItemId itemId, CancellationToken cancellationToken);
}
