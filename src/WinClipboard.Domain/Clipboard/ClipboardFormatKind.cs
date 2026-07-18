namespace WinClipboard.Domain.Clipboard;

/// <summary>
/// Identifies the semantic payload represented by a clipboard format. New kinds
/// are additive so persisted history can remain readable across application versions.
/// </summary>
public enum ClipboardFormatKind
{
	/// <summary>Unicode text captured from the Windows clipboard.</summary>
	UnicodeText = 1,
}
