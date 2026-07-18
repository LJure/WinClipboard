namespace WinClipboard.Domain.Clipboard;

/// <summary>
/// 标识剪贴板格式所代表的语义载荷。新增格式必须保持追加式演进，
/// 以确保已持久化的历史记录可跨应用版本读取。
/// </summary>
public enum ClipboardFormatKind
{
	/// <summary>从 Windows 剪贴板采集的 Unicode 文本。</summary>
	UnicodeText = 1,
}
