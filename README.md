# Icod.Expressions.Pcre

This repository is being prepared for the managed Perl-compatible regular
expression engine from [Icod.Expressions](https://github.com/uniblab/Icod.Expressions).
The engine and its conformance tests still live in the original repository.

## Build and test

Both projects target .NET 8.0 and use C# 13. Install the .NET 10 SDK for the
compiler and the .NET 8 SDK for the target framework and test runtime.

- On Windows 10 x64, install the x64 SDKs and run `build.cmd` from Command Prompt
  or `.\build.cmd` from PowerShell.
- On Linux with PowerShell 7, run `./build.sh`.

The local scripts clean, restore, build and test in Debug. Library sources
belong in `src/` and tests in `tests/`.

GitHub Actions builds and tests on `ubuntu-latest` x64 only. Pushes to `main`
use the Release build configuration. Other branch pushes and pull requests
into `main` use Staging. Both projects have packaging disabled. This development
phase produces no NuGet packages or GitHub releases.

## License

[GNU Lesser General Public License, version 3 or later](LICENSE)
(`LGPL-3.0-or-later`).
