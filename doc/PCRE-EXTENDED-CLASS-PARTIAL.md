# Repeated extended classes in partial matching

The internal `MatchPartial` operation accepts repeats of Perl-style `(?[...])`
expressions and alternate bracket syntax in raw8, UTF8, raw16 and UTF16.
Enable `AltExtendedClass` for the alternate syntax. The repeat can apply
to the atom or to a group containing it. The [ordinary repeat rules](PCRE-ATOM-REPEAT-PARTIAL.md)
apply to exact, bounded, greedy, lazy and possessive forms.

## Results

Ranges below are half-open intervals in the input's original units. The
first two rows resolve the restriction found in the [standalone audit](PCRE-STANDALONE-AUDIT.md#first-reproducible-limitation).

| Pattern | Input | Soft | Hard |
|---|---|---|---|
| `(?[ [a-z] & [aeiou] ])+X` | `ae` | Partial `[0,2)` | Partial `[0,2)` |
| `(?:(?[ [a-z] & [aeiou] ]))+X` | `ae` | Partial `[0,2)` | Partial `[0,2)` |
| `[a-z&&[aeiou]]+X` with `AltExtendedClass` | `ae` | Partial `[0,2)` | Partial `[0,2)` |
| `((?[ [a-z] & [aeiou] ]))+X\|(ae)` | `zae`, start 1 | Complete `[1,3)` via group 2 | Partial `[1,3)` |
| Same pattern | `zaeX`, start 1 | Complete `[1,4)`, group 1 captures `e` | Same as Soft |

Partial results carry no completed captures or marks. Successful alternatives
retain their own captures and marks. A consumed `😀` counts as four bytes in
UTF8 and two code units in UTF16.

## Why the quantifier position matters

PCRE2 10.48 can simplify a class to its match-any instruction, `ALLANY`.
On empty input, Soft completes the following patterns at `[0,0)`. Hard
distinguishes the first attempt to consume a unit from an immediate success.

| Pattern | Hard with native JIT | Hard with the interpreter |
|---|---|---|
| `(?[ [a] \| ![a] ])*` | Complete | Partial |
| `(?:(?[ [a] \| ![a] ]))*` | Partial | Partial |
| `(?[ [a] & [b] ])*` | Partial | Partial |
| `[a\|\|[^a]]*` with `AltExtendedClass` | Complete | Partial |

[Admission](../src/Pcre/PcrePartialAdmission.cs) records the exact atom that
owns a direct greedy repeat. The [byte compiler](../src/Pcre/PcreByteProgram.cs)
and [word matcher](../src/Pcre/PcreCompiledWordPattern.cs) share that decision.
The shortcut only suppresses the empty attempt on a greedy unbounded iterator.
A repeated group still enters its body. Ordinary membership, backtracking,
captures and complete search use the existing executors.

## Remaining limits

When a direct greedy star or a variable bounded greedy raw repeat needs
classification, the compiler checks the raw byte projection or evaluates
the expression over a bounded set of units. One excluded unit rules out
`ALLANY`. For pure ASCII ranges without case folds across the ASCII boundary,
128 represents all higher units. The scalar checks share a budget of
1,048,576 visits per compilation and observe cancellation.

A class can cover every unit and still retain native property or wide-range
instructions. For example, `(?[ \p{L} | \P{L} ])*` gives a Hard partial on
empty input with JIT. In UTF modes, case-insensitive `k` and `s` can also
include the Kelvin sign and long s. When the compiler cannot prove the
classification within the budget, these repeats require interpreter dispatch.
Use `(*NO_JIT)` or call-time `Anchored`. Compiled anchoring alone is insufficient.
Other calls return `UnsupportedMatchMode` before reading the subject.

The [raw bounded greedy wildcard restriction](PCRE-ATOM-REPEAT-PARTIAL.md)
still applies to proven `ALLANY` repeats. [Assertions, calls, conditions,
control verbs and script runs](PCRE-INTERNAL-CONTRACT.md) retain their
own dispatch requirements, including in inactive branches. The supported
complete-match profiles and internal API snapshot are unchanged.

## Verification

The [queries](../tests/Pcre/Native/extended-class-partial.queries) contain
816 calls across four profiles, split equally among complete, Soft and Hard.
The [recorded results](../tests/Pcre/Native/extended-class-partial.txt) come
from the [pinned C oracle](../tests/Pcre/Native/partial-contract.md).
The [tests](../tests/Pcre/PcreAtomRepeatPartialTests.ExtendedClasses.cs)
compare the native bridge with those records and the managed results with
the bridge. The suite also checks invalid input, split scalars, policy
precedence, work exhaustion, cancellation and reuse.

From the repository root, set `ORACLE` to the built executable and run

```sh
"$ORACLE" < tests/Pcre/Native/extended-class-partial.queries > extended-class.actual
cmp tests/Pcre/Native/extended-class-partial.txt extended-class.actual
dotnet test Icod.Expressions.Pcre.sln -c Staging --filter 'FullyQualifiedName~PcreAtomRepeatPartialTests'
```
