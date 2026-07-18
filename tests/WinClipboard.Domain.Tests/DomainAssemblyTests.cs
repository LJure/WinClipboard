namespace WinClipboard.Domain.Tests;

/// <summary>
/// 验证测试项目已引用独立的 Domain 层，防止项目引用回退而悄然移除领域测试目标。
/// </summary>
public sealed class DomainAssemblyTests
{
    /// <summary>确认标记类型来自 Domain 程序集。</summary>
	[Fact]
	public void DomainAssemblyMarker_ComesFromDomainAssembly()
	{
		var assemblyName = typeof(DomainAssemblyMarker).Assembly.GetName().Name;

		Assert.Equal("WinClipboard.Domain", assemblyName);
	}
}
