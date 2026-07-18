namespace WinClipboard.Infrastructure.Storage.Sqlite;

/// <summary>
/// 指定 SQLite 历史库的位置。数据库文件与未来对象库均由调用方按 profile
/// 隔离，避免多个开发实例读取或写入同一份剪贴板历史。
/// </summary>
public sealed record SqliteClipboardHistoryStoreOptions(string DatabasePath);
