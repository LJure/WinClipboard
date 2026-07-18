using WinClipboard.Application.Clipboard.Contracts;
using WinClipboard.Application.Clipboard.Ports;
using WinClipboard.Domain.Clipboard;

namespace WinClipboard.Application.Clipboard;

/// <summary>
/// 将 UI 查询契约编排到历史存储端口。此类负责在访问基础设施前统一执行
/// 参数校验，使 SQLite 实现和未来测试 double 具有一致行为。
/// </summary>
public sealed class ClipboardQueryService : IClipboardQueryService
{
	private readonly IClipboardHistoryStore _store;

	/// <summary>使用指定的历史存储端口初始化查询服务。</summary>
	/// <param name="store">提供历史读写能力的基础设施端口。</param>
	/// <exception cref="ArgumentNullException">当 <paramref name="store"/> 为 null 时引发。</exception>
	public ClipboardQueryService(IClipboardHistoryStore store)
	{
		_store = store ?? throw new ArgumentNullException(nameof(store));
	}

	/// <inheritdoc />
	public async Task<ClipboardHistoryPage> QueryHistoryAsync(
		ClipboardHistoryQuery query,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(query);
		query.Validate();

		return await _store.QueryAsync(query, cancellationToken);
	}

	/// <inheritdoc />
	public Task<ClipboardItem?> GetItemAsync(ClipboardItemId itemId, CancellationToken cancellationToken)
	{
		return _store.GetAsync(itemId, cancellationToken);
	}
}
