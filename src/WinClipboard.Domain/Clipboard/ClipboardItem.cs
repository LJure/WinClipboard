namespace WinClipboard.Domain.Clipboard;

/// <summary>
/// Models one atomic clipboard-history snapshot. A single user copy operation may
/// contain multiple formats; this type keeps them together so restoration can retain
/// the original relationship rather than producing unrelated history records.
/// </summary>
public sealed record ClipboardItem
{
	/// <summary>Gets the stable item identifier created before the item is persisted.</summary>
	public ClipboardItemId Id { get; }

	/// <summary>Gets the time at which the source clipboard was captured.</summary>
	public DateTimeOffset CreatedAt { get; }

	/// <summary>Gets the optional executable or application name recorded at capture time.</summary>
	public string? SourceApplication { get; }

	/// <summary>Gets the formats that belonged to the same original copy operation.</summary>
	public IReadOnlyList<ClipboardFormat> Formats { get; }

	/// <summary>Gets whether the user has pinned this item in history.</summary>
	public bool IsPinned { get; }

	/// <summary>
	/// Initializes an immutable snapshot after all capture validation has completed.
	/// </summary>
	/// <param name="id">The item's non-empty stable identifier.</param>
	/// <param name="createdAt">The source capture timestamp.</param>
	/// <param name="sourceApplication">The optional source application metadata.</param>
	/// <param name="formats">The non-empty formats belonging to this snapshot.</param>
	/// <param name="isPinned">Whether this item is pinned.</param>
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
	/// Creates the first supported history snapshot from one Unicode text payload.
	/// </summary>
	/// <param name="text">The exact text copied by the user.</param>
	/// <param name="capturedAt">The timestamp supplied by the capture boundary.</param>
	/// <param name="sourceApplication">Optional source-application metadata.</param>
	/// <returns>An unpinned item containing one Unicode text format.</returns>
	/// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is null.</exception>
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
