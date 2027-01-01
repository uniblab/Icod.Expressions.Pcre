# Icod.Expressions.Pcre

A managed, internal PCRE engine for .NET 8.0, extracted from
[Icod.Expressions](https://github.com/uniblab/Icod.Expressions/tree/63c417e5ccd4fe93b8563253d304b9df770b8a85).
The GNU/POSIX engines remain in that repository.

The engine matches raw bytes, UTF-8, raw 16-bit units and UTF-16. See the
[supported profiles](doc/PCRE-SUPPORTED-PROFILES.md) and
[partial matching notes](doc/PCRE-TERMINAL-SCRIPT-PARTIAL.md) for the covered
cases and limitations. The [compiled API](doc/PCRE-INTERNAL-API.txt) remains
internal. This development phase produces no packages or releases.

The [standalone audit](doc/PCRE-STANDALONE-AUDIT.md) lists verified behavior,
current limits and reproducible checks. The [development roadmap](doc/PCRE-ROADMAP-STATUS.md)
tracks the next partial-matching work and the steps toward a public API.

## Build and test

Install the .NET 10 SDK for the C# 13 compiler and the .NET 8 SDK for the target
framework and test runtime. Both projects target `net8.0`.

- On Windows 10 x64, use the x64 SDKs and run `build.cmd` from Command Prompt
  or `.\build.cmd` from PowerShell.
- On Linux with PowerShell 7, run `./build.sh`.

The local scripts clean, restore, build and test in Debug. GitHub Actions builds
and tests on `ubuntu-latest` x64 only. Pushes to `main` use the Release build
configuration. Other branch pushes and pull requests into `main` use Staging.

The engine in `src/Pcre/` has no external dependencies. The suite in
`tests/Pcre/` uses PCRE.NET 1.6.0 as a reference implementation. It retains the
original test names and embedded resource identifiers so the native fixtures
and profile manifest remain usable.

## Additional checks

- Run the [smoke tests](samples/PackageSmoke/README.md) against the project
  reference to verify the original consumer scenarios.
- Use the [workload comparison](tools/PcreWorkloadComparison/README.md) to
  compare the engine with the reference implementation on Grep inputs.
- Run `dotnet run --project tools/RegularExpressionApiSnapshot` to inspect
  the compiled declarations.
- Run `bash tools/verify-unicode-data.sh` to fetch the pinned reference tables
  and verify the generated Unicode data.

The [workflow](.github/workflows/main.yaml) builds and runs the solution tests.
Run the checks above separately. Design notes from the original repository
retain their historical package checks, CI matrices and pull request numbers.

## License

[GNU Lesser General Public License, version 3 or later](LICENSE)
(`LGPL-3.0-or-later`). The [third-party notices](THIRD-PARTY-NOTICES.txt)
cover the Unicode data.
