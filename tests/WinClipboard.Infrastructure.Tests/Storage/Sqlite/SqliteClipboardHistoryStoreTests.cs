using Microsoft.Data.Sqlite;
using WinClipboard.Application.Clipboard.Contracts;
using WinClipboard.Domain.Clipboard;
using WinClipboard.Infrastructure.Storage.Sqlite;

namespace WinClipboard.Infrastructure.Tests.Storage.Sqlite;

/// <summary>
/// 通过真实临时 SQLite 文件验证历史存储的写入、排序、搜索与重建行为。
/// 每个测试拥有独立目录，防止测试之间共享 WAL 文件或连接池状态。
/// </summary>
public sealed class SqliteClipboardHistoryStoreTests
{
	/// <summary>确认写入后可按采集时间倒序查询，并可保留原始文本快照。</summary>
	[Fact]
	public async Task StoreAndQueryAsync_ReturnsNewestSummaryAndRehydratesOriginalText()
	{
		await using var fixture = await SqliteHistoryStoreFixture.CreateAsync();
		var older = ClipboardItem.CaptureText("第一条文本", new DateTimeOffset(2026, 7, 18, 10, 0, 0, TimeSpan.Zero), "notepad.exe");
		var newer = ClipboardItem.CaptureText("  第二条\r\n文本  ", new DateTimeOffset(2026, 7, 18, 11, 0, 0, TimeSpan.Zero), "browser.exe");

		await fixture.Store.StoreAsync(older, CancellationToken.None);
		await fixture.Store.StoreAsync(newer, CancellationToken.None);
		var page = await fixture.Store.QueryAsync(new ClipboardHistoryQuery(), CancellationToken.None);
		var restored = await fixture.Store.GetAsync(newer.Id, CancellationToken.None);

		Assert.Equal(2, page.TotalCount);
		Assert.Equal([newer.Id, older.Id], page.Items.Select(static item => item.Id));
		Assert.Equal("第二条 文本", page.Items[0].PreviewText);
		Assert.NotNull(restored);
		Assert.Equal("  第二条\r\n文本  ", Assert.Single(restored.Formats).Data);
		Assert.Equal("browser.exe", restored.SourceApplication);
	}

	/// <summary>确认搜索仅返回包含请求文本的首格式条目。</summary>
	[Fact]
	public async Task QueryAsync_SearchText_ReturnsMatchingItemsOnly()
	{
		await using var fixture = await SqliteHistoryStoreFixture.CreateAsync();
		var matched = ClipboardItem.CaptureText("项目剪贴板设计", DateTimeOffset.UtcNow);
		var unmatched = ClipboardItem.CaptureText("独立的另一条记录", DateTimeOffset.UtcNow.AddSeconds(1));

		await fixture.Store.StoreAsync(matched, CancellationToken.None);
		await fixture.Store.StoreAsync(unmatched, CancellationToken.None);
		var page = await fixture.Store.QueryAsync(new ClipboardHistoryQuery(SearchText: "剪贴板"), CancellationToken.None);

		var item = Assert.Single(page.Items);
		Assert.Equal(matched.Id, item.Id);
		Assert.Equal(1, page.TotalCount);
	}

	/// <summary>为每项集成测试管理独立数据库目录与 SQLite 存储生命周期。</summary>
	private sealed class SqliteHistoryStoreFixture : IAsyncDisposable
	{
		private SqliteHistoryStoreFixture(string directoryPath, SqliteClipboardHistoryStore store)
		{
			DirectoryPath = directoryPath;
			Store = store;
		}

		private string DirectoryPath { get; }

		public SqliteClipboardHistoryStore Store { get; }

		/// <summary>创建并初始化指向独立临时目录的 SQLite 历史存储。</summary>
		public static async Task<SqliteHistoryStoreFixture> CreateAsync()
		{
			var directoryPath = Path.Combine(Path.GetTempPath(), "WinClipboard.Tests", Guid.NewGuid().ToString("N"));
			var store = new SqliteClipboardHistoryStore(new SqliteClipboardHistoryStoreOptions(Path.Combine(directoryPath, "history.sqlite3")));
			await store.InitializeAsync(CancellationToken.None);
			return new SqliteHistoryStoreFixture(directoryPath, store);
		}

		/// <summary>释放连接相关资源并删除仅属于本测试的临时目录。</summary>
		public async ValueTask DisposeAsync()
		{
			await Store.DisposeAsync();
			// 测试进程的连接池可能仍保留已关闭连接；清空后才能在 Windows 上删除临时数据库文件。
			SqliteConnection.ClearAllPools();
			if (Directory.Exists(DirectoryPath))
			{
				Directory.Delete(DirectoryPath, recursive: true);
			}
		}
	}
}
