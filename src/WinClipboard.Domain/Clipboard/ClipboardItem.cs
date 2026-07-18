namespace WinClipboard.Domain.Clipboard;

/// <summary>
/// 建模一条原子剪贴板历史快照。一次用户复制可能包含多个格式；本类型将它们
/// 保持在同一快照中，确保恢复时保留原始关联而不是生成互不相关的历史记录。
/// </summary>
public sealed record ClipboardItem
{
	/// <summary>获取条目在持久化前生成的稳定标识符。</summary>
	public ClipboardItemId Id { get; }

	/// <summary>获取源剪贴板被采集的时间。</summary>
	public DateTimeOffset CreatedAt { get; }

	/// <summary>获取采集时记录的可选源应用或可执行文件名称。</summary>
	public string? SourceApplication { get; }

	/// <summary>获取属于同一次原始复制操作的格式集合。</summary>
	public IReadOnlyList<ClipboardFormat> Formats { get; }

	/// <summary>获取用户是否已在历史记录中置顶该条目。</summary>
	public bool IsPinned { get; }

	/// <summary>
	/// 在全部采集校验完成后初始化不可变快照。
	/// </summary>
	/// <param name="id">条目的非空稳定标识符。</param>
	/// <param name="createdAt">源剪贴板采集时间。</param>
	/// <param name="sourceApplication">可选的源应用元数据。</param>
	/// <param name="formats">属于此快照的非空格式集合。</param>
	/// <param name="isPinned">条目是否已置顶。</param>
	private ClipboardItem(
		ClipboardItemId id,
		DateTimeOffset createdAt,
		string? sourceApplication,
		IReadOnlyList<ClipboardFormat> formats,
		bool isPinned)
	{
		Id = id;
		CreatedAt = createdAt;
		SourceApplication = sourceApplication;
		Formats = formats;
		IsPinned = isPinned;
	}

	/// <summary>
	/// 从一个 Unicode 文本载荷创建首个受支持的历史快照。
	/// </summary>
	/// <param name="text">用户复制的原始文本。</param>
	/// <param name="capturedAt">由采集边界提供的时间戳。</param>
	/// <param name="sourceApplication">可选的源应用元数据。</param>
	/// <returns>包含一个 Unicode 文本格式且未置顶的条目。</returns>
	/// <exception cref="ArgumentNullException">当 <paramref name="text"/> 为 null 时引发。</exception>
	public static ClipboardItem CaptureText(
		string text,
		DateTimeOffset capturedAt,
		string? sourceApplication = null)
	{
		var formats = new[] { ClipboardFormat.CreateUnicodeText(text) };

		return new ClipboardItem(
			ClipboardItemId.New(),
			capturedAt,
			string.IsNullOrWhiteSpace(sourceApplication) ? null : sourceApplication.Trim(),
			formats,
			isPinned: false);
	}
}
