# Standalone PCRE implementation audit

The audited commit [`e008a1f`](https://github.com/uniblab/Icod.Expressions.Pcre/commit/e008a1f4fbe098dcef7c8997fb4233af775f5acc)
is the merge of [the engine migration](https://github.com/uniblab/Icod.Expressions.Pcre/pull/2).
This audit describes that revision. The [development roadmap](PCRE-ROADMAP-STATUS.md)
sets the order of subsequent work. The [class repeat update](PCRE-EXTENDED-CLASS-PARTIAL.md)
resolves the two repeated-class examples below.

The engine can compile and search in four modes. A caller can request one
complete search or, for a subset of patterns and options, a soft or hard
partial search. The implementation is internal. There is no public PCRE
package, match iterator or substitution operation at this revision.

## What moved and what runs

The `src/Pcre` and `tests/Pcre` Git trees match the
[extraction source](https://github.com/uniblab/Icod.Expressions/tree/63c417e5ccd4fe93b8563253d304b9df770b8a85)
exactly. They contain 72 engine files and 576 test and fixture files.
The [library project](../Icod.Expressions.Pcre.csproj) compiles the managed
source with no package dependencies. The [test project](../tests/Icod.Expressions.Pcre.Tests.csproj)
and [workload comparison](../tools/PcreWorkloadComparison/PcreWorkloadComparison.csproj)
use PCRE.NET 1.6.0 as a reference. The [reference pins](../tests/Pcre/Native/README.md)
identify PCRE2 10.48. The [profile manifest](PCRE-SUPPORTED-PROFILES.json)
records Unicode 17.0.0.

| Evidence | What it establishes |
|---|---|
| [Standalone main job](https://github.com/uniblab/Icod.Expressions.Pcre/actions/runs/51695857652/job/159805226798) | Linux x64, .NET 8, Release. 378,680 tests passed, zero failed or skipped. |
| [Build settings](../Directory.Build.props) and [workflow](../.github/workflows/main.yaml) | C# 13, `net8.0` and one Ubuntu x64 job. The .NET 10 SDK supplies the compiler. Branch and PR runs use Staging, pushes to `main` use Release. |
| [Compiled API](PCRE-INTERNAL-API.txt) | The Staging snapshot matched all 25 selected internal types. The assembly exports no PCRE types. |
| [Smoke verification](../samples/PackageSmoke/Verify-Smoke.ps1) | All 49 result records passed in Staging. This program uses a project reference and [internal access](../src/Properties/AssemblyInfo.cs). Package installation remains untested in this repository. |

The API comparison and smoke verification above were run separately on Linux
x64. The workflow builds the solution and runs xUnit. Older six-host results,
package probes and compatibility jobs in the design notes describe the
combined repository.

## Complete searches

The [byte compiler](../src/Pcre/PcreByteCompiler.cs) and
[word sequence compiler](../src/Pcre/PcreWordSequenceCompiler.cs) share the
parser. The [byte matcher](../src/Pcre/PcreByteMatcher.cs) and
[word matcher](../src/Pcre/PcreCompiledWordPattern.cs) preserve the original
input units. They search alternatives in order. Captures distinguish unset
from participating empty groups. The [coordinate tests](../tests/Pcre/PcreDualWidthCoordinateTests.cs)
compare equivalent scalar boundaries across widths.

The audit checked the two catalog fingerprints and replayed all **632 managed
compiler decisions**, including the expected diagnostic code and original
offset on rejection. Each row below uses the same 158 representative sources.
The last two columns distinguish patterns accepted and rejected by the pinned
native reference. These counts describe the selected examples only.

| Initial mode | Offset unit | Supported | Native-valid, deferred | Native-invalid, rejected |
|---|---|---:|---:|---:|
| `raw8` | Byte | 144 | 5 | 9 |
| `utf8` | Byte | 146 | 6 | 6 |
| `raw16` | 16-bit code unit | 138 | 12 | 8 |
| `utf16` | 16-bit code unit | 138 | 14 | 6 |

The [admission tests](../tests/Pcre/PcreFourModeAdmissionTests.cs) compare
each source against its native width, including captures and successful marks.
The [profile tests](../tests/Pcre/PcreSupportedProfileTests.cs) also cover
the 55 caller bindings. The [four-mode inventory](PCRE-FOUR-MODE-ADMISSION.md)
explains individual decisions. The manifest freezes **complete single search**
only.

| Area | Implemented | Current limits |
|---|---|---|
| Matching and control flow | Ordered alternatives, captures, named and numbered references, lookarounds, recursion, conditions, control verbs and script runs. | Source shape and limits matter. Word compilation rejects selected-capture returns combined with `ACCEPT` and certain assertion-only `COMMIT` proofs. [Decisions](PCRE-SUPPORTED-PROFILES.md#retained-decisions) |
| Unicode and classes | Raw units, UTF decoding, UCP properties, casing, graphemes and extended class algebra. | Strict byte validation covers the visible input. Strict word validation uses the requested start and required left context. Tolerant UTF-8 is width-specific. UTF-mode `\C` remains deferred. [Malformed inputs](../tests/Pcre/PcreDualWidthMalformedSubjectTests.cs) |
| Work and ownership | Cancellable execution, work accounting, original offsets, owned metadata and reusable compiled patterns. | Default work limit 1,000,000 and a 1,024-frame ceiling. Word compilation also bounds pattern length and expansion. Native limit directives and executable callouts remain deferred. [Resource tests](../tests/Pcre/PcreResourceContractTests.cs) |

## Partial searches

[`MatchPartial`](../src/Pcre/PcreCompiledPartial.cs) distinguishes complete,
partial, no match and diagnostic outcomes. Soft can continue after a possible
partial to find a complete match. Hard stops at the first qualifying partial.
A partial result carries a range in the original units, without completed
captures. Neither mode provides a resumable stream.

| Pattern or option | Current behavior |
|---|---|
| [Literals](PCRE-LITERAL-PARTIAL.md), [ordered alternatives](PCRE-REGEX-PARTIAL.md), [ordinary repeats](PCRE-ATOM-REPEAT-PARTIAL.md), [atomic groups and clusters](PCRE-ATOMIC-CLUSTER-PARTIAL.md), [anchors and resets](PCRE-ANCHOR-BOUNDARY-PARTIAL.md) | Supported in the qualified cases. Bounds, newline and end-of-input rules still apply. A standalone extended class can participate. A repeat around the class expression or its enclosing group prevents partial execution. |
| [Assertions](PCRE-WIDER-ASSERTION-PARTIAL.md), [references and calls](PCRE-REFERENCE-CALL-PARTIAL.md), [conditions](PCRE-CONDITION-PARTIAL.md), [cuts and marks](PCRE-CUT-MARK-PARTIAL.md), [terminals and script runs](PCRE-TERMINAL-SCRIPT-PARTIAL.md) | Require `NoStartOptimize` and interpreter behavior selected by `(*NO_JIT)` or call-time anchoring. Compiled anchoring alone does not suffice. Byte partials also exclude `ACCEPT` combined with selected returns. |
| Search policy | An end-anchored request on an admitted pattern gives `InvalidMatchOptions`. Restrictions remain on optimized unanchored `FirstLine`, anchored left context, consumption after an end assertion and raw bounded greedy repeats that can match any unit. |
| Byte options | [Compilation](../src/Pcre/PcreByteCompiler.cs) excludes word/line wrappers, tolerant UTF and Turkish casing from partial execution. Regex partials also exclude surrogate escapes. |

The [native baseline](../tests/Pcre/Native/partial-contract.json) contains
19,808 queries. The audit verified the input, result and C source fingerprints.
Eight supplementary [query and result file pairs](../tests/Pcre/Native)
contain another 13,960 rows with matching keys. These checks establish fixture
integrity. The [native contract tests](../tests/Pcre/PcreNativePartialContractTests.cs)
exercise reference behavior separately.

## First reproducible limitation

In all four modes, `Match` returned the entire subject in the second column.
A local probe then removed the final `X` and retried each pattern in both
partial modes. These 32 managed partial calls are separate from the CI count.

| Pattern | Complete subject | Short subject | Soft and Hard at `e008a1f` |
|---|---|---|---|
| `(?[ [a-z] & [aeiou] ])X` | `aX` | `a` | Partial range `[0,1)` |
| `[aeiou]+X` | `aeX` | `ae` | Partial range `[0,2)` |
| `(?[ [a-z] & [aeiou] ])+X` | `aeX` | `ae` | `UnsupportedMatchMode` |
| `(?:(?[ [a-z] & [aeiou] ]))+X` | `aeX` | `ae` | `UnsupportedMatchMode` |

At the audited revision, both compilers declined a repeat whenever a child
plan contained an extended class. The [subsequent qualification](PCRE-EXTENDED-CLASS-PARTIAL.md)
covers both repeated examples. They now return a partial range of `[0,2)`
in Soft and Hard mode on the short subject in all four profiles.

## Repeat the checks

From the repository root, use the SDKs listed in the [build guide](../README.md#build-and-test).
Run the full suite, verify the smoke records and compare the declaration
snapshot on Linux.

```sh
dotnet build Icod.Expressions.Pcre.sln -c Staging
dotnet test Icod.Expressions.Pcre.sln -c Staging --no-build
pwsh -NoProfile -File samples/PackageSmoke/Verify-Smoke.ps1 -Configuration Staging
dotnet build tools/RegularExpressionApiSnapshot -c Staging
dotnet run --project tools/RegularExpressionApiSnapshot -c Staging --no-build |
  diff -u doc/PCRE-INTERNAL-API.txt -
```

For a focused rerun, add the following argument to `dotnet test`.

```sh
--filter 'FullyQualifiedName~PcreFourModeAdmissionTests|FullyQualifiedName~PcreSupportedProfileTests|FullyQualifiedName~PcreAtomRepeatPartialTests|FullyQualifiedName~PcreNativePartialContractTests'
```

Check out the audited revision to reproduce the original restriction. To check
all four examples above, compile the patterns with the byte and word sequence
compilers, with UTF off and on. For each, call `Match` with the complete
subject and `MatchPartial` with the short subject under both modes, using
default policies at offset zero.

The [reference instructions](../tests/Pcre/Native/partial-contract.md) explain
how to regenerate the native protocol stream independently for comparison.
