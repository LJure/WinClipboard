using Microsoft.Data.Sqlite;
using WinClipboard.Application.Clipboard.Contracts;
using WinClipboard.Application.Clipboard.Ports;
using WinClipboard.Domain.Clipboard;

namespace WinClipboard.Infrastructure.Storage.Sqlite;

/// <summary>
/// 使用 SQLite 保存文本剪贴板历史。每次写入在单一事务中同时保存条目与格式，
/// 防止崩溃后出现没有格式的历史条目或没有宿主条目的孤儿格式。
/// </summary>
public sealed class SqliteClipboardHistoryStore : IClipboardHistoryStore, IAsyncDisposable
{
	private const int PreviewMaximumLength = 160;
	private readonly string _connectionString;
	private readonly SemaphoreSlim _initializationLock = new(1, 1);
	private bool _isInitialized;

	/// <summary>使用指定数据库文件创建存储；构造函数不执行 I/O。</summary>
	/// <param name="options">数据库文件位置及 profile 隔离配置。</param>
	/// <exception cref="ArgumentNullException">当 <paramref name="options"/> 为 null 时引发。</exception>
	/// <exception cref="ArgumentException">当数据库路径为空白时引发。</exception>
	public SqliteClipboardHistoryStore(SqliteClipboardHistoryStoreOptions options)
	{
		ArgumentNullException.ThrowIfNull(options);
		if (string.IsNullOrWhiteSpace(options.DatabasePath))
		{
			throw new ArgumentException("SQLite 数据库路径不能为空。", nameof(options));
		}

		_connectionString = new SqliteConnectionStringBuilder
		{
			DataSource = Path.GetFullPath(options.DatabasePath),
			Mode = SqliteOpenMode.ReadWriteCreate,
			Pooling = true,
		}.ToString();
	}

	/// <inheritdoc />
	public async Task InitializeAsync(CancellationToken cancellationToken)
	{
		if (_isInitialized)
		{
			return;
		}

		await _initializationLock.WaitAsync(cancellationToken);
		try
		{
			if (_isInitialized)
			{
				return;
			}

			var databasePath = new SqliteConnectionStringBuilder(_connectionString).DataSource;
			Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
			await using var connection = await OpenConnectionAsync(cancellationToken);
			await ExecuteNonQueryAsync(connection, "PRAGMA journal_mode = WAL;", cancellationToken);
			await ExecuteNonQueryAsync(connection, SchemaSql, cancellationToken);
			_isInitialized = true;
		}
		finally
		{
			_initializationLock.Release();
		}
	}

	/// <inheritdoc />
	public async Task StoreAsync(ClipboardItem item, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(item);
		await InitializeAsync(cancellationToken);
		await using var connection = await OpenConnectionAsync(cancellationToken);
		using var transaction = connection.BeginTransaction();

		try
		{
			await InsertItemAsync(connection, transaction, item, cancellationToken);
			for (var ordinal = 0; ordinal < item.Formats.Count; ordinal++)
			{
				await InsertFormatAsync(connection, transaction, item.Id, ordinal, item.Formats[ordinal], cancellationToken);
			}

			transaction.Commit();
		}
		catch
		{
			transaction.Rollback();
			throw;
		}
	}

	/// <inheritdoc />
	public async Task<ClipboardHistoryPage> QueryAsync(ClipboardHistoryQuery query, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(query);
		query.Validate();
		await InitializeAsync(cancellationToken);
		await using var connection = await OpenConnectionAsync(cancellationToken);

		var totalCount = await QueryTotalCountAsync(connection, query, cancellationToken);
		var items = await QuerySummariesAsync(connection, query, cancellationToken);
		return new ClipboardHistoryPage(items, totalCount);
	}

	/// <inheritdoc />
	public async Task<ClipboardItem?> GetAsync(ClipboardItemId itemId, CancellationToken cancellationToken)
	{
		await InitializeAsync(cancellationToken);
		await using var connection = await OpenConnectionAsync(cancellationToken);
		await using var command = connection.CreateCommand();
		command.CommandText = "SELECT CreatedAtUnixMilliseconds, SourceApplication, IsPinned FROM ClipboardItems WHERE Id = $id;";
		command.Parameters.AddWithValue("$id", itemId.Value.ToString("D"));

		await using var reader = await command.ExecuteReaderAsync(cancellationToken);
		if (!await reader.ReadAsync(cancellationToken))
		{
			return null;
		}

		var createdAt = DateTimeOffset.FromUnixTimeMilliseconds(reader.GetInt64(0));
		var sourceApplication = reader.IsDBNull(1) ? null : reader.GetString(1);
		var isPinned = reader.GetBoolean(2);
		await reader.DisposeAsync();

		var formats = await QueryFormatsAsync(connection, itemId, cancellationToken);
		return ClipboardItem.Rehydrate(itemId, createdAt, sourceApplication, formats, isPinned);
	}

	/// <summary>异步打开连接，并在每条连接上启用外键约束。</summary>
	private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
	{
		var connection = new SqliteConnection(_connectionString);
		await connection.OpenAsync(cancellationToken);
		await ExecuteNonQueryAsync(connection, "PRAGMA foreign_keys = ON;", cancellationToken);
		return connection;
	}

	/// <summary>执行不返回结果集的 SQLite 语句。</summary>
	private static async Task ExecuteNonQueryAsync(SqliteConnection connection, string commandText, CancellationToken cancellationToken)
	{
		await using var command = connection.CreateCommand();
		command.CommandText = commandText;
		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	/// <summary>在当前事务中写入条目元数据。</summary>
	private static async Task InsertItemAsync(SqliteConnection connection, SqliteTransaction transaction, ClipboardItem item, CancellationToken cancellationToken)
	{
		await using var command = connection.CreateCommand();
		command.Transaction = transaction;
		command.CommandText = "INSERT INTO ClipboardItems (Id, CreatedAtUnixMilliseconds, SourceApplication, IsPinned) VALUES ($id, $createdAt, $sourceApplication, $isPinned);";
		command.Parameters.AddWithValue("$id", item.Id.Value.ToString("D"));
		command.Parameters.AddWithValue("$createdAt", item.CreatedAt.ToUnixTimeMilliseconds());
		command.Parameters.AddWithValue("$sourceApplication", (object?)item.SourceApplication ?? DBNull.Value);
		command.Parameters.AddWithValue("$isPinned", item.IsPinned);
		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	/// <summary>在当前事务中写入一个属于条目的格式载荷。</summary>
	private static async Task InsertFormatAsync(SqliteConnection connection, SqliteTransaction transaction, ClipboardItemId itemId, int ordinal, ClipboardFormat format, CancellationToken cancellationToken)
	{
		await using var command = connection.CreateCommand();
		command.Transaction = transaction;
		command.CommandText = "INSERT INTO ClipboardFormats (ItemId, Ordinal, Kind, Data) VALUES ($itemId, $ordinal, $kind, $data);";
		command.Parameters.AddWithValue("$itemId", itemId.Value.ToString("D"));
		command.Parameters.AddWithValue("$ordinal", ordinal);
		command.Parameters.AddWithValue("$kind", (int)format.Kind);
		command.Parameters.AddWithValue("$data", format.Data);
		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	/// <summary>查询匹配条件的总条目数。</summary>
	private static async Task<int> QueryTotalCountAsync(SqliteConnection connection, ClipboardHistoryQuery query, CancellationToken cancellationToken)
	{
		await using var command = CreateHistoryFilterCommand(connection, query, "COUNT(*)");
		return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
	}

	/// <summary>查询按最新采集时间排序的一页条目摘要。</summary>
	private static async Task<IReadOnlyList<ClipboardItemSummary>> QuerySummariesAsync(SqliteConnection connection, ClipboardHistoryQuery query, CancellationToken cancellationToken)
	{
		await using var command = CreateHistoryFilterCommand(connection, query, "i.Id, i.CreatedAtUnixMilliseconds, i.SourceApplication, i.IsPinned, f.Kind, f.Data");
		command.CommandText += " ORDER BY i.CreatedAtUnixMilliseconds DESC, i.Id DESC LIMIT $limit OFFSET $offset;";
		command.Parameters.AddWithValue("$limit", query.Limit);
		command.Parameters.AddWithValue("$offset", query.Offset);

		var items = new List<ClipboardItemSummary>();
		await using var reader = await command.ExecuteReaderAsync(cancellationToken);
		while (await reader.ReadAsync(cancellationToken))
		{
			items.Add(new ClipboardItemSummary(
				new ClipboardItemId(Guid.Parse(reader.GetString(0))),
				DateTimeOffset.FromUnixTimeMilliseconds(reader.GetInt64(1)),
				(ClipboardFormatKind)reader.GetInt32(4),
				CreatePreview(reader.GetString(5)),
				reader.GetBoolean(3),
				reader.IsDBNull(2) ? null : reader.GetString(2)));
		}

		return items;
	}

	/// <summary>创建查询首个格式与历史元数据的筛选命令。</summary>
	private static SqliteCommand CreateHistoryFilterCommand(SqliteConnection connection, ClipboardHistoryQuery query, string selectColumns)
	{
		var command = connection.CreateCommand();
		command.CommandText = $"SELECT {selectColumns} FROM ClipboardItems AS i INNER JOIN ClipboardFormats AS f ON f.ItemId = i.Id AND f.Ordinal = 0 WHERE ($pinnedOnly = 0 OR i.IsPinned = 1) AND ($searchText IS NULL OR instr(f.Data, $searchText) > 0)";
		command.Parameters.AddWithValue("$pinnedOnly", query.PinnedOnly);
		command.Parameters.AddWithValue("$searchText", string.IsNullOrWhiteSpace(query.SearchText) ? DBNull.Value : query.SearchText.Trim());
		return command;
	}

	/// <summary>按顺序读取一个历史条目的全部格式。</summary>
	private static async Task<IReadOnlyList<ClipboardFormat>> QueryFormatsAsync(SqliteConnection connection, ClipboardItemId itemId, CancellationToken cancellationToken)
	{
		await using var command = connection.CreateCommand();
		command.CommandText = "SELECT Kind, Data FROM ClipboardFormats WHERE ItemId = $itemId ORDER BY Ordinal;";
		command.Parameters.AddWithValue("$itemId", itemId.Value.ToString("D"));
		var formats = new List<ClipboardFormat>();
		await using var reader = await command.ExecuteReaderAsync(cancellationToken);
		while (await reader.ReadAsync(cancellationToken))
		{
			formats.Add(new ClipboardFormat((ClipboardFormatKind)reader.GetInt32(0), reader.GetString(1)));
		}

		return formats;
	}

	/// <summary>将原始文本转换为稳定且适合单行列表显示的摘要。</summary>
	private static string CreatePreview(string text)
	{
		var preview = string.Join(' ', text.Split(["\r\n", "\n", "\r"], StringSplitOptions.None)).Trim();
		return preview.Length <= PreviewMaximumLength ? preview : $"{preview[..PreviewMaximumLength]}…";
	}

	/// <summary>释放初始化锁，供短生命周期开发 profile 与测试实例使用。</summary>
	public ValueTask DisposeAsync()
	{
		_initializationLock.Dispose();
		return ValueTask.CompletedTask;
	}

	private const string SchemaSql = """
		CREATE TABLE IF NOT EXISTS ClipboardItems (
			Id TEXT NOT NULL PRIMARY KEY,
			CreatedAtUnixMilliseconds INTEGER NOT NULL,
			SourceApplication TEXT NULL,
			IsPinned INTEGER NOT NULL CHECK (IsPinned IN (0, 1))
		);
		CREATE TABLE IF NOT EXISTS ClipboardFormats (
			ItemId TEXT NOT NULL,
			Ordinal INTEGER NOT NULL CHECK (Ordinal >= 0),
			Kind INTEGER NOT NULL,
			Data TEXT NOT NULL,
			PRIMARY KEY (ItemId, Ordinal),
			FOREIGN KEY (ItemId) REFERENCES ClipboardItems(Id) ON DELETE CASCADE
		);
		CREATE INDEX IF NOT EXISTS IX_ClipboardItems_CreatedAt ON ClipboardItems (CreatedAtUnixMilliseconds DESC);
		""";
}
