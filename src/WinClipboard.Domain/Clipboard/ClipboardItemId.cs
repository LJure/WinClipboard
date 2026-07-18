namespace WinClipboard.Domain.Clipboard;

/// <summary>
/// Provides a non-empty stable identifier for one clipboard-history snapshot.
/// The value is generated before persistence so domain and application layers do
/// not depend on a database-generated identity.
/// </summary>
public readonly record struct ClipboardItemId
{
	/// <summary>Gets the GUID value used by persistence and cross-layer contracts.</summary>
	public Guid Value { get; }

	/// <summary>
	/// Initializes a stable clipboard-item identifier.
	/// </summary>
	/// <param name="value">The non-empty GUID that identifies the item.</param>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="value"/> is empty.</exception>
	public ClipboardItemId(Guid value)
	{
		if (value == Guid.Empty)
		{
			throw new ArgumentOutOfRangeException(nameof(value), "A clipboard item identifier cannot be empty.");
		}

		Value = value;
	}

	/// <summary>Creates a new identifier for a clipboard snapshot that is not yet persisted.</summary>
	/// <returns>A newly generated non-empty identifier.</returns>
	public static ClipboardItemId New()
	{
		return new ClipboardItemId(Guid.NewGuid());
	}
}
