# Anchors, boundaries and match-start reset in partial matching

## Operation and admission

The internal Soft/Hard partial entry points now admit absolute and line anchors,
search-start assertions (`\G`), word/nonword boundaries (`\b` and `\B`) and
match-start reset (`\K`) in raw8, UTF8, raw16 and UTF16. They compose with the
previously qualified atoms, groups, alternatives and repetition. Source and
caller newline, multiline, dollar-end-only, alternate-caret and UCP settings
retain their meanings. Existing compiler and runtime limits remain in force.

The whole owned tree still determines admission. The [internal contract](PCRE-INTERNAL-CONTRACT.md)
tracks later operations and [class repeats](PCRE-EXTENDED-CLASS-PARTIAL.md).
The FirstLine and raw bounded greedy ALLANY restrictions still apply. EndAnchored remains invalid
for partial calls.
[Previous operation](PCRE-ATOMIC-CLUSTER-PARTIAL.md)

No public API or selected internal declaration changes. The 25-type snapshot,
v1 158-source/55-caller manifest and 19,808 frozen native protocols are unchanged.
The byte VM and word frame/continuation executor remain the only executors.

## EOF and reported-start rules

| Pattern / subject | Soft | Hard |
|---|---|---|
| `a$` or `a\z` / `a` | Complete `0:1`. | Partial `0:1`. |
| `a\Z` / `a`-LF | Complete `0:1`. | Partial `0:2`, including the final newline. |
| `(?m:a$)` / `a`-LF | Complete `0:1`. | Complete `0:1`; an internal line ending is established. |
| `(*CRLF)a$` / `a`-CR | Partial `0:2`. | Partial `0:2`; CR may become the final CRLF. |
| `\b` / empty, partial JIT | No match. | No match. |
| `\B` / empty, partial JIT | Complete empty. | Complete empty. |
| `(*NO_JIT)\b` / empty | Partial `0:0`. | Partial `0:0`. |
| `(*NO_JIT)\B` / empty | Complete empty. | Partial `0:0`. |
| `a\K` / `a` | Complete `1:0`. | Complete `1:0`. |
| `a\Kb` / `a` | Partial `0:1`. | Partial `0:1`. |

Absolute/final-end assertions can report a frontier without a failed consuming
atom. A successful final-newline assertion records the physical subject end,
even when the assertion is positioned before that newline. Multiline dollar
checks EOF through the existing empty-frontier rule; an established internal
newline does not itself create a frontier. A final CR under CRLF rules has a
separate frontier even when the current anchor predicate fails. NotEol and
compiled disabled anchors keep their existing suppression rules.

Boundary EOF checks happen after the bounded preceding-character inspection,
before ordinary retries. Partial JIT suppresses a boundary-only frontier on an
empty subject; the interpreter reports it. A boundary or absolute-start escape
also supplies native left-context metadata, which can permit an empty frontier
elsewhere in a non-nullable pattern. For example, `a\b` against empty input
reports `0:0` in the qualified unanchored operation.

Partial ranges always begin at the attempted candidate, independently of `\K`.
Complete results keep their reset group-zero range and every numbered/named
capture in original input coordinates. Soft may retain a frontier and later
complete through another path with different capture participation. Hard stops
at its first frontier. Existing capture journaling restores resets on failed
paths; errors discard any remembered frontier.

## Left context and interpreter start study

The pinned PCRE2 interpreter can rule out the candidate at the visible end
before evaluating a boundary. This matters because observing missing input
at a boundary can itself produce a partial result. Call-time `Anchored`
selects the interpreter. Compiled `Anchored` alone keeps native partial JIT
dispatch. With `(*NO_JIT)`, either a compiled anchor or a leading anchor on
every alternative can trigger the interpreter's check.

These controls use an empty subject at offset zero. Ranges use `start:length`.

| Pattern | Policy | Soft | Hard |
|---|---|---|---|
| `(*NO_JIT)\Aa` | Default | No match | No match |
| `(*NO_JIT)(*NO_START_OPT)\Aa` | Default | Partial `0:0` | Partial `0:0` |
| `(*NO_JIT)\A[aeiou]` | Default | Partial `0:0` | Partial `0:0` |
| `\b[aeiou]` | Call-time anchor | No match | No match |
| `\Ba` | Compiled anchor, JIT available | Partial `0:0` | Partial `0:0` |
| `\Ba` | Call-time anchor | No match | No match |
| `\b` | Call-time anchor | Partial `0:0` | Partial `0:0` |
| `\B` | Call-time anchor | Complete `0:0` | Partial `0:0` |
| `\A(?:a\|)` | Call-time anchor | Complete `0:0` | Partial `0:0` |

The [compiler](../src/Pcre/PcrePartialStartStudy.cs) tracks two independent
facts about non-nullable patterns. All branches can require the same initial
unit, or the interpreter can build a bitmap of possible starts. `\A` lets
the literal check pass through but stops bitmap construction. `\b` and `\B`
let both checks pass through. This explains why a vowel class after `\A`
behaves differently from the same class after `\b`. An optional consuming
prefix can remove a required literal. A group containing only a boundary
leaves that literal available. Nullable roots retain their empty paths.

When either check requires a unit, both executors reject a candidate at
the visible end after validating the start and subject and charging candidate
work. With input remaining, ordinary matching still checks the actual units.
For example, with a call-time anchor on `\b(a)X|(a)` at the `a` in `😀a`,
Soft completes through group 2 and Hard reports a partial. Both ranges are
`4:1` in UTF-8 and `2:1` in UTF-16. The preceding scalar is available only
inside the supplied memory view. Invalid UTF and split-scalar starts retain
their diagnostics even when the candidate would be rejected.

If neither check can be decided, the optimized anchored interpreter returns
`UnsupportedMatchMode` before accessing the subject. For example, use
`NoStartOptimize` or `(*NO_START_OPT)` for `\b[\p{L}a]` under call-time
anchoring. Other uncertain prefixes include some wide classes, leading
multiline carets and zero-count repetitions. Disabling start optimization
can change the result, as the first two controls illustrate.

Consumption after an end assertion, including a later group or repeat
iteration, still requires both disabled start optimization and interpreter
dispatch. This applies to `\zX`, `(*CRLF)(?m:$)a` and `(*CRLF)\b$X`.
Terminal forms such as `a$` retain their existing behavior.

## Qualification and reproduction

The [original suite](../tests/Pcre/PcreAnchorBoundaryPartialTests.cs) covers
anchor and newline settings, eight compiled policy combinations, all 64 call
masks, UCP, reset captures, resource limits, cancellation, reuse and
concurrent calls. Its independent supplement contains 928 protocols.

The [anchored cases](../tests/Pcre/PcreAnchorBoundaryPartialTests.AnchoredStart.cs)
add [1,608 native calls](../tests/Pcre/Native/anchored-start-partial.queries),
536 each for complete, Soft and Hard matching. They cover all four profiles,
source and caller controls, empty subjects, nonzero starts and multibyte
neighbors. The native bridge reproduces the [C results](../tests/Pcre/Native/anchored-start-partial.txt).
The managed comparison checks status, original-unit ranges and completed
capture participation. Additional tests cover class folding, validation,
slices and cancellation at the last charged step.

Build the [pinned C oracle](../tests/Pcre/Native/partial-contract.md) and
run these comparisons from the repository root with `partial-oracle` on `PATH`.

```sh
for name in anchor-boundary-partial anchored-start-partial
do
  partial-oracle < "tests/Pcre/Native/$name.queries" > actual.txt || exit 1
  cmp "tests/Pcre/Native/$name.txt" actual.txt || exit 1
done
```

The [smoke consumer](../samples/PackageSmoke/PcreAnchorBoundaryPartialSmoke.cs)
checks the optimized `(*NO_JIT)\Aa` result in both partial modes and all
four profiles. The [roadmap](PCRE-ROADMAP-STATUS.md#next-pull-request) tracks
the remaining search restrictions.
