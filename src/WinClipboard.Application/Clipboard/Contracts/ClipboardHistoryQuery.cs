namespace WinClipboard.Application.Clipboard.Contracts;

/// <summary>
/// 描述 UI 请求的一页剪贴板历史。校验显式执行，确保每个服务实现采用相同分页限制。
/// </summary>
public sealed record ClipboardHistoryQuery(
	int Offset = 0,
	int Limit = 50,
	string? SearchText = null,
	bool PinnedOnly = false)
{
	/// <summary>获取初版查询契约允许的最大页面大小。</summary>
	public const int MaximumLimit = 200;

	/// <summary>
	/// 在查询到达存储或外部服务前校验分页参数。
	/// </summary>
	/// <exception cref="ArgumentOutOfRangeException">当偏移量或页面大小超出契约范围时引发。</exception>
	public void Validate()
	{
		if (Offset < 0)
		{
			throw new ArgumentOutOfRangeException(nameof(Offset), "历史记录偏移量不能为负数。");
		}

		if (Limit is < 1 or > MaximumLimit)
		{
			throw new ArgumentOutOfRangeException(nameof(Limit), $"历史记录页面大小必须介于 1 和 {MaximumLimit} 之间。");
		}
	}
}
