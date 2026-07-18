namespace WinClipboard.Domain.Clipboard;

/// <summary>
/// 表示一次采集中的一种剪贴板格式。首个切片只内联保存 Unicode 文本；
/// 后续格式可将大载荷迁移至由对象库键引用的存储。
/// </summary>
public sealed record ClipboardFormat(ClipboardFormatKind Kind, string Data)
{
	/// <summary>
	/// 创建 Unicode 文本格式，不修改其中的任何内容（包括空白字符），
	/// 因为剪贴板历史必须保留粘贴保真度。
	/// </summary>
	/// <param name="text">从源剪贴板读取的原始文本。</param>
	/// <returns>表示所采集 Unicode 文本的格式。</returns>
	/// <exception cref="ArgumentNullException">当 <paramref name="text"/> 为 null 时引发。</exception>
	public static ClipboardFormat CreateUnicodeText(string text)
	{
		ArgumentNullException.ThrowIfNull(text);

		return new ClipboardFormat(ClipboardFormatKind.UnicodeText, text);
	}
}
