namespace WinClipboard.Application.Clipboard.Contracts;

/// <summary>
/// 描述历史命令稳定且可供用户处理的结果，不跨应用边界暴露实现专属异常。
/// </summary>
public sealed record ClipboardCommandResult(
	ClipboardCommandStatus Status,
	string? ErrorCode = null)
{
	/// <summary>获取命令是否已完成请求的状态变更。</summary>
	public bool IsSuccess => Status == ClipboardCommandStatus.Succeeded;

	/// <summary>创建成功的命令结果。</summary>
	/// <returns>表示命令已完成的结果。</returns>
	public static ClipboardCommandResult Succeeded()
	{
		return new ClipboardCommandResult(ClipboardCommandStatus.Succeeded);
	}
}

/// <summary>
/// 为 UI 与诊断分类预期内的剪贴板命令结果。
/// </summary>
public enum ClipboardCommandStatus
{
	/// <summary>请求的状态变更已完成。</summary>
	Succeeded = 0,

	/// <summary>请求的历史记录已不存在。</summary>
	NotFound = 1,

	/// <summary>命令被应用规则或不可用的系统状态拒绝。</summary>
	Rejected = 2,

	/// <summary>意外失败已被隔离并记录供诊断使用。</summary>
	Failed = 3,
}
