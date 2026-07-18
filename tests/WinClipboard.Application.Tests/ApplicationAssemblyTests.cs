namespace WinClipboard.Application.Tests;

/// <summary>
/// 验证测试项目已引用 Application 层，为后续用例及其契约测试提供基线。
/// </summary>
public sealed class ApplicationAssemblyTests
{
    /// <summary>确认标记类型来自 Application 程序集。</summary>
	[Fact]
	public void ApplicationAssemblyMarker_ComesFromApplicationAssembly()
	{
		var assemblyName = typeof(ApplicationAssemblyMarker).Assembly.GetName().Name;

		Assert.Equal("WinClipboard.Application", assemblyName);
	}
}
