namespace WinClipboard.Domain.Clipboard;

/// <summary>
/// 为一条剪贴板历史快照提供非空的稳定标识符。标识符在持久化前生成，
/// 因此领域层和应用层不依赖数据库生成的身份值。
/// </summary>
public readonly record struct ClipboardItemId
{
	/// <summary>获取持久化和跨层契约使用的 GUID 值。</summary>
	public Guid Value { get; }

	/// <summary>
	/// 初始化稳定的剪贴板条目标识符。
	/// </summary>
	/// <param name="value">标识条目的非空 GUID。</param>
	/// <exception cref="ArgumentOutOfRangeException">当 <paramref name="value"/> 为空时引发。</exception>
	public ClipboardItemId(Guid value)
	{
		if (value == Guid.Empty)
		{
			throw new ArgumentOutOfRangeException(nameof(value), "剪贴板条目标识符不能为空。");
		}

		Value = value;
	}

	/// <summary>为尚未持久化的剪贴板快照创建新标识符。</summary>
	/// <returns>新生成的非空标识符。</returns>
	public static ClipboardItemId New()
	{
		return new ClipboardItemId(Guid.NewGuid());
	}
}
