using WinClipboard.Domain.Clipboard;

namespace WinClipboard.Domain.Tests.Clipboard;

/// <summary>
/// Verifies the invariants of a text-only clipboard snapshot before persistence
/// and Windows capture implementations are introduced.
/// </summary>
public sealed class ClipboardItemTests
{
	/// <summary>Confirms that text capture preserves content and creates one primary format.</summary>
	[Fact]
	public void CaptureText_PreservesTextAndCreatesUnicodeTextFormat()
	{
		const string text = "  First line\r\nSecond line  ";
		var capturedAt = new DateTimeOffset(2026, 7, 18, 21, 0, 0, TimeSpan.Zero);

		var item = ClipboardItem.CaptureText(text, capturedAt, "  notepad.exe  ");

		Assert.NotEqual(Guid.Empty, item.Id.Value);
		Assert.Equal(capturedAt, item.CreatedAt);
		Assert.Equal("notepad.exe", item.SourceApplication);
		Assert.False(item.IsPinned);
		var format = Assert.Single(item.Formats);
		Assert.Equal(ClipboardFormatKind.UnicodeText, format.Kind);
		Assert.Equal(text, format.Data);
	}

	/// <summary>Confirms that a clipboard identifier rejects the default GUID sentinel.</summary>
	[Fact]
	public void ClipboardItemId_RejectsEmptyGuid()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => new ClipboardItemId(Guid.Empty));
	}
}
