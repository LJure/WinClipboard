namespace WinClipboard.Domain.Clipboard;

/// <summary>
/// Represents one captured clipboard representation. The first slice stores only
/// Unicode text inline; later formats can move large payloads behind object-store keys.
/// </summary>
public sealed record ClipboardFormat(ClipboardFormatKind Kind, string Data)
{
	/// <summary>
	/// Creates a Unicode text representation without altering its content, including
	/// whitespace, because a clipboard history entry must preserve paste fidelity.
	/// </summary>
	/// <param name="text">The exact text read from the source clipboard.</param>
	/// <returns>A format that represents the captured Unicode text.</returns>
	/// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is null.</exception>
	public static ClipboardFormat CreateUnicodeText(string text)
	{
		ArgumentNullException.ThrowIfNull(text);

		return new ClipboardFormat(ClipboardFormatKind.UnicodeText, text);
	}
}
