using WinClipboard.Application.Clipboard.Contracts;

namespace WinClipboard.Application.Tests.Clipboard;

/// <summary>
/// Verifies paging rules shared by future SQLite-backed and fake query-service implementations.
/// </summary>
public sealed class ClipboardHistoryQueryTests
{
	/// <summary>Confirms that the default selector query is valid.</summary>
	[Fact]
	public void Validate_DefaultQuery_DoesNotThrow()
	{
		var query = new ClipboardHistoryQuery();

		var exception = Record.Exception(query.Validate);

		Assert.Null(exception);
	}

	/// <summary>Confirms that an oversized virtualized-list page is rejected consistently.</summary>
	[Fact]
	public void Validate_LimitAboveMaximum_Throws()
	{
		var query = new ClipboardHistoryQuery(Limit: ClipboardHistoryQuery.MaximumLimit + 1);

		Assert.Throws<ArgumentOutOfRangeException>(query.Validate);
	}

	/// <summary>Confirms that successful results expose the stable success status and no error code.</summary>
	[Fact]
	public void Succeeded_CreatesSuccessfulCommandResult()
	{
		var result = ClipboardCommandResult.Succeeded();

		Assert.True(result.IsSuccess);
		Assert.Null(result.ErrorCode);
	}
}
