using WinClipboard.Application.Clipboard;
using WinClipboard.Application.Clipboard.Contracts;
using WinClipboard.Application.Clipboard.Ports;
using WinClipboard.Domain.Clipboard;

namespace WinClipboard.Application.Tests.Clipboard;

/// <summary>
/// 验证文本采集服务在不依赖 Windows API 或 SQLite 的情况下正确创建并提交领域快照。
/// </summary>
public sealed class ClipboardCaptureServiceTests
{
	/// <summary>确认采集服务保留原始文本、时间与来源应用信息。</summary>
	[Fact]
	public async Task CaptureAsync_StoresTextSnapshot()
	{
		var store = new RecordingHistoryStore();
		var service = new ClipboardCaptureService(store);
		var capturedAt = new DateTimeOffset(2026, 7, 18, 22, 0, 0, TimeSpan.Zero);

		await service.CaptureAsync(new ClipboardTextCapture("  原始文本  ", capturedAt, "notepad.exe"), CancellationToken.None);

		var item = Assert.IsType<ClipboardItem>(store.StoredItem);
		Assert.Equal(capturedAt, item.CreatedAt);
		Assert.Equal("notepad.exe", item.SourceApplication);
		Assert.Equal("  原始文本  ", Assert.Single(item.Formats).Data);
	}

	/// <summary>记录传入条目的内存存储，用于验证应用层编排而不引入 SQLite 依赖。</summary>
	private sealed class RecordingHistoryStore : IClipboardHistoryStore
	{
		public ClipboardItem? StoredItem { get; private set; }

		public Task InitializeAsync(CancellationToken cancellationToken)
		{
			return Task.CompletedTask;
		}

		public Task StoreAsync(ClipboardItem item, CancellationToken cancellationToken)
		{
			StoredItem = item;
			return Task.CompletedTask;
		}

		public Task<ClipboardHistoryPage> QueryAsync(ClipboardHistoryQuery query, CancellationToken cancellationToken)
		{
			throw new NotSupportedException();
		}

		public Task<ClipboardItem?> GetAsync(ClipboardItemId itemId, CancellationToken cancellationToken)
		{
			throw new NotSupportedException();
		}
	}
}
