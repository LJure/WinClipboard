namespace WinClipboard.Application.Tests;

/// <summary>
/// Verifies that the test project references the Application layer before use
/// cases and their contract tests are added in the first functional slice.
/// </summary>
public sealed class ApplicationAssemblyTests
{
	/// <summary>Confirms that the marker is loaded from the Application assembly.</summary>
	[Fact]
	public void ApplicationAssemblyMarker_ComesFromApplicationAssembly()
	{
		var assemblyName = typeof(ApplicationAssemblyMarker).Assembly.GetName().Name;

		Assert.Equal("WinClipboard.Application", assemblyName);
	}
}
