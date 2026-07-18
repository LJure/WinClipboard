using WinClipboard.Application.Clipboard.Contracts;

namespace WinClipboard.Application.Tests.Clipboard;

/// <summary>
/// 验证未来 SQLite 实现与 fake 查询服务实现共享的分页规则。
/// </summary>
public sealed class ClipboardHistoryQueryTests
{
	/// <summary>确认选择器默认查询有效。</summary>
	[Fact]
	public void Validate_DefaultQuery_DoesNotThrow()
	{
		var query = new ClipboardHistoryQuery();

		var exception = Record.Exception(query.Validate);

		Assert.Null(exception);
	}

	/// <summary>确认超出大小限制的虚拟列表页面会被一致地拒绝。</summary>
	[Fact]
	public void Validate_LimitAboveMaximum_Throws()
	{
		var query = new ClipboardHistoryQuery(Limit: ClipboardHistoryQuery.MaximumLimit + 1);

		Assert.Throws<ArgumentOutOfRangeException>(query.Validate);
	}

	/// <summary>确认成功结果暴露稳定的成功状态且不包含错误码。</summary>
	[Fact]
	public void Succeeded_CreatesSuccessfulCommandResult()
	{
		var result = ClipboardCommandResult.Succeeded();

		Assert.True(result.IsSuccess);
		Assert.Null(result.ErrorCode);
	}
}
