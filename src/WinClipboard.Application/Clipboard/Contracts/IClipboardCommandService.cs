using WinClipboard.Domain.Clipboard;

namespace WinClipboard.Application.Clipboard.Contracts;

/// <summary>
/// 定义 WinUI 层可使用的历史状态变更命令。实现必须将系统剪贴板与持久化失败
/// 隔离在稳定结果之后。
/// </summary>
public interface IClipboardCommandService
{
	/// <summary>更改现有历史记录的置顶状态。</summary>
	/// <param name="itemId">要更新的历史记录。</param>
	/// <param name="isPinned">请求的置顶状态。</param>
	/// <param name="cancellationToken">在不可逆操作开始前取消请求。</param>
	/// <returns>提供给 UI 的稳定命令结果。</returns>
	Task<ClipboardCommandResult> SetPinnedAsync(
		ClipboardItemId itemId,
		bool isPinned,
		CancellationToken cancellationToken);

	/// <summary>删除现有历史记录及其符合条件的载荷引用。</summary>
	/// <param name="itemId">要删除的历史记录。</param>
	/// <param name="cancellationToken">在删除开始前取消请求。</param>
	/// <returns>提供给 UI 的稳定命令结果。</returns>
	Task<ClipboardCommandResult> DeleteAsync(
		ClipboardItemId itemId,
		CancellationToken cancellationToken);

	/// <summary>将条目恢复到系统剪贴板并启动其粘贴流程。</summary>
	/// <param name="itemId">要恢复并粘贴的历史记录。</param>
	/// <param name="cancellationToken">在系统粘贴序列开始前取消请求。</param>
	/// <returns>提供给 UI 的稳定命令结果。</returns>
	Task<ClipboardCommandResult> PasteAsync(
		ClipboardItemId itemId,
		CancellationToken cancellationToken);
}
