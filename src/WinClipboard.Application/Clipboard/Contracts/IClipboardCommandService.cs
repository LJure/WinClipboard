using WinClipboard.Domain.Clipboard;

namespace WinClipboard.Application.Clipboard.Contracts;

/// <summary>
/// Defines the state-changing history commands available to the WinUI layer.
/// Implementations isolate system clipboard and persistence failures behind stable results.
/// </summary>
public interface IClipboardCommandService
{
	/// <summary>Changes the pinned state of an existing history item.</summary>
	/// <param name="itemId">The history item to update.</param>
	/// <param name="isPinned">The requested pin state.</param>
	/// <param name="cancellationToken">Cancels the request before an irreversible operation begins.</param>
	/// <returns>A stable command outcome for the UI.</returns>
	Task<ClipboardCommandResult> SetPinnedAsync(
		ClipboardItemId itemId,
		bool isPinned,
		CancellationToken cancellationToken);

	/// <summary>Deletes an existing history item and its eligible payload references.</summary>
	/// <param name="itemId">The history item to delete.</param>
	/// <param name="cancellationToken">Cancels the request before deletion begins.</param>
	/// <returns>A stable command outcome for the UI.</returns>
	Task<ClipboardCommandResult> DeleteAsync(
		ClipboardItemId itemId,
		CancellationToken cancellationToken);

	/// <summary>Restores an item to the system clipboard and initiates its paste flow.</summary>
	/// <param name="itemId">The history item to restore and paste.</param>
	/// <param name="cancellationToken">Cancels the request before the system paste sequence begins.</param>
	/// <returns>A stable command outcome for the UI.</returns>
	Task<ClipboardCommandResult> PasteAsync(
		ClipboardItemId itemId,
		CancellationToken cancellationToken);
}
