namespace WinClipboard.Application.Clipboard.Contracts;

/// <summary>
/// Describes the stable, user-actionable outcome of a history command without
/// exposing implementation-specific exceptions across the application boundary.
/// </summary>
public sealed record ClipboardCommandResult(
	ClipboardCommandStatus Status,
	string? ErrorCode = null)
{
	/// <summary>Gets whether the command completed its requested state change.</summary>
	public bool IsSuccess => Status == ClipboardCommandStatus.Succeeded;

	/// <summary>Creates a successful command outcome.</summary>
	/// <returns>A result that represents a completed command.</returns>
	public static ClipboardCommandResult Succeeded()
	{
		return new ClipboardCommandResult(ClipboardCommandStatus.Succeeded);
	}
}

/// <summary>
/// Categorizes expected clipboard-command outcomes for the UI and diagnostics.
/// </summary>
public enum ClipboardCommandStatus
{
	/// <summary>The requested state change completed.</summary>
	Succeeded = 0,

	/// <summary>The requested history item no longer exists.</summary>
	NotFound = 1,

	/// <summary>The command was rejected by an application rule or unavailable system state.</summary>
	Rejected = 2,

	/// <summary>An unexpected failure was isolated and recorded for diagnostics.</summary>
	Failed = 3,
}
