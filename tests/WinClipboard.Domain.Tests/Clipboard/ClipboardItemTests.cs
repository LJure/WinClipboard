using WinClipboard.Domain.Clipboard;

namespace WinClipboard.Domain.Tests.Clipboard;

/// <summary>
/// 在引入持久化和 Windows 采集实现前，验证纯文本剪贴板快照的不变量。
/// </summary>
public sealed class ClipboardItemTests
{
	/// <summary>确认文本采集保留原始内容并创建一个主格式。</summary>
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

	/// <summary>确认剪贴板标识符拒绝默认 GUID 哨兵值。</summary>
	[Fact]
	public void ClipboardItemId_RejectsEmptyGuid()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => new ClipboardItemId(Guid.Empty));
	}
}
