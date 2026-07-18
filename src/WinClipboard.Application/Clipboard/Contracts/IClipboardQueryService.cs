using WinClipboard.Domain.Clipboard;

namespace WinClipboard.Application.Clipboard.Contracts;

/// <summary>
/// Defines the read-only history operations available to the WinUI layer. Results
/// contain DTOs rather than database entities and may complete away from the UI thread.
/// </summary>
public interface IClipboardQueryService
{
	/// <summary>
	/// Queries one page of history ordered by the application's current history policy.
	/// </summary>
	/// <param name="query">Paging, search, and pin-filter parameters.</param>
	/// <param name="cancellationToken">Cancels stale selector or search requests.</param>
	/// <returns>A page of selector-safe item summaries.</returns>
	Task<ClipboardHistoryPage> QueryHistoryAsync(
		ClipboardHistoryQuery query,
		CancellationToken cancellationToken);

	/// <summary>
	/// Retrieves one complete snapshot for a future preview or editor surface.
	/// </summary>
	/// <param name="itemId">The item to retrieve.</param>
	/// <param name="cancellationToken">Cancels the request if the selected item changes.</param>
	/// <returns>The snapshot when it exists; otherwise null.</returns>
	Task<ClipboardItem?> GetItemAsync(
		ClipboardItemId itemId,
		CancellationToken cancellationToken);
}
