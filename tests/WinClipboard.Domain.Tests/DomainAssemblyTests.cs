namespace WinClipboard.Domain.Tests;

/// <summary>
/// Verifies that the test project references the standalone Domain layer.
/// This prevents an accidental project-reference regression from silently
/// removing the domain test target during the initial solution setup.
/// </summary>
public sealed class DomainAssemblyTests
{
	/// <summary>Confirms that the marker is loaded from the Domain assembly.</summary>
	[Fact]
	public void DomainAssemblyMarker_ComesFromDomainAssembly()
	{
		var assemblyName = typeof(DomainAssemblyMarker).Assembly.GetName().Name;

		Assert.Equal("WinClipboard.Domain", assemblyName);
	}
}
