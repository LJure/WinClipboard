# WinClipboard

WinClipboard is a native Windows clipboard-history and quick-paste application built with WinUI 3 and C#/.NET.

## Architecture

```text
WinClipboard.App -> WinClipboard.Application -> WinClipboard.Domain
                     WinClipboard.Infrastructure implements application/domain ports
WinClipboard.PluginSdk is the only contract surface available to external plugins.
```

The solution intentionally starts as a layered monolith. UI, application use cases, domain rules, Windows integration, and storage are independently testable but ship together in one desktop app.

## Local development

Use the SDK pinned in `global.json`:

```powershell
& C:\Users\26856\.dotnet\dotnet.exe restore
& C:\Users\26856\.dotnet\dotnet.exe build --configuration Debug
& C:\Users\26856\.dotnet\dotnet.exe test --configuration Debug --no-build
```

The app currently provides only a startup baseline. Clipboard capture, persistence, and the selector UI begin in the next vertical slice.

## Repository conventions

- `src/` contains production projects; `tests/` contains their test projects.
- Code follows `.editorconfig`; hand-written code documents its responsibility and non-obvious constraints.
- Never commit signing certificates, local profiles, clipboard data, or diagnostic logs.
- Build and test changes through pull requests; the CI workflow is the minimum required validation.
