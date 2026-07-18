namespace WinClipboard.Application.Clipboard.Contracts;

/// <summary>
/// Describes a page of clipboard history requested by a UI surface. Validation is
/// explicit so every service implementation applies the same paging limits.
/// </summary>
public sealed record ClipboardHistoryQuery(
	int Offset = 0,
	int Limit = 50,
	string? SearchText = null,
	bool PinnedOnly = false)
{
	/// <summary>Gets the largest page size accepted by the initial query contract.</summary>
	public const int MaximumLimit = 200;

	/// <summary>
	/// Validates pagination before a query reaches storage or an external service.
	/// </summary>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when the offset or limit is outside the contract range.</exception>
	public void Validate()
	{
		if (Offset < 0)
		{
			throw new ArgumentOutOfRangeException(nameof(Offset), "The history offset cannot be negative.");
		}

		if (Limit is < 1 or > MaximumLimit)
		{
			throw new ArgumentOutOfRangeException(nameof(Limit), $"The history limit must be between 1 and {MaximumLimit}.");
		}
	}
}
