# Icod.Expressions.Pcre

This repository will house the managed Perl-compatible regular expression engine
from [Icod.Expressions](https://github.com/uniblab/Icod.Expressions). The project
currently builds and packages the assembly. The engine and its tests still live
in the original repository.

## Build and test

The library and tests target .NET 8.0 and use C# 13. Install the .NET 8 and
.NET 10 SDKs to match CI. The .NET 10 SDK compiles the code and the .NET 8
runtime runs the tests.

Run `./build.sh` with PowerShell 7 on Linux or macOS, or `build.cmd` on Windows.
The default build cleans, restores, builds, tests, packs and verifies the Debug
package in `artifacts/Debug/`. Library source files go under `src/` and tests
under `tests/`.

## Continuous integration

- Pushes to branches other than `main` and pull requests into `main` run
  Staging validation on Linux x64.
- Pushes to `main` validate Release packages on Windows, Linux and macOS, each
  on x64 and ARM64.
- A `v<version>` tag on a commit in `main` must match the project package
  version. The release workflow publishes the verified package to NuGet.org
  and GitHub Packages, then attaches it and its SHA-256 checksum to a GitHub
  release. NuGet trusted publishing uses `release.yaml` and the `Release`
  environment.

## License

[GNU Lesser General Public License, version 3 or later](LICENSE)
(`LGPL-3.0-or-later`).
