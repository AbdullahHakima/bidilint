# Changelog

## [0.7.35] - 2026-12-06

### Added

- Fluent `.ftl` files. `locales/en/app.ftl`, `en.ftl`, and `main.ar.ftl` are
  recognized. Messages and terms are keys. An attribute `.tooltip` becomes
  `id.tooltip`.
- Select variants become `id[one]`, `id[other]`, and the other variant names.
  A select with no variants is `MalformedFile`.
- `{ $name }` is rewritten to `{name}` before placeholder comparison. A `#`
  comment at column 0 is ignored.

### Changed

- No bidi rule behavior changed.

### Tests

- Full suite: **607 tests pass**.

## [0.7.34] - 2026-12-06

### Added

- Qt Linguist `.ts` files. `sourcelanguage` and `language` are the two cultures
  in one resource set. The key is `context/source`, or `context/id` when a
  message id is set.
- `numerusform` entries become `key[0]`, `key[1]`, and so on. `obsolete` and
  `vanished` messages are skipped.
- A `.ts` file that does not start with a `<TS` document is ignored, so
  TypeScript sources are not reported as malformed locale files.

### Changed

- No bidi rule behavior changed.

### Tests

- Full suite: **604 tests pass**.

## [0.7.33] - 2026-12-06

### Added

- Java `.properties` resource bundles. `messages.properties` belongs to the
  base culture. `messages_ar.properties` and `messages_ar_EG.properties` are
  the same resource set in another culture.
- `#` and `!` comments are ignored. A trailing `\` continues a line. `\u`
  escapes are decoded. A bad `\u` escape is `MalformedFile`. The first value
  wins when a key is repeated.
- Files are read as UTF-8.

### Changed

- No bidi rule behavior changed.

### Tests

- Full suite: **601 tests pass**.

## [0.7.32] - 2026-12-06

### Added

- `bidilint explain` lists every rule code, its default severity, and its
  title. `bidilint explain <rule>` prints the catalog entry: severity,
  category, since version, whether it is fixable, whether a baseline can
  accept it, and the description.
- An unknown code exits 1 and suggests the nearest rule.

### Changed

- No rule behavior changed. Flutter ARB, i18next plural suffixes, and ICU
  select/plural comparison were already supported.

### Tests

- Full suite: **598 tests pass**.

## [0.7.31] - 2026-12-06

### Added

- `docs/ci/github-sarif.yml` is a sample workflow that writes a SARIF report,
  uploads it with `github/codeql-action/upload-sarif`, and then exits with
  the lint status. Copy it to `.github/workflows/` in the repository you want
  to scan. It is not a workflow of this repository.

### Changed

- No rule behavior changed.

### Tests

- Full suite: **595 tests pass**.

## [0.7.30] - 2026-12-06

### Added

- Text output prints the source line under each spanned finding and a caret
  under the span. Lines longer than 72 characters are clipped around the
  span, with an ellipsis when either side is cut. Findings without a span,
  including some `MissingKey` results, stay as they were.

### Changed

- No rule behavior changed. JSON, SARIF, and the other machine formats are
  unchanged.

### Tests

- Full suite: **594 tests pass**.

## [0.7.29] - 2026-12-06

### Fixed

- Closing stdout, as in `bidilint . | head`, exits 0. The message is a broken
  pipe, not an internal error. Other IO failures still exit 5.

### Changed

- No rule behavior changed.

### Tests

- Full suite: **594 tests pass**.

## [0.7.28] - 2026-12-06

### Fixed

- `ArabicPunctuation` and `StrayDiacritic` run only for right-to-left cultures.
  An English file can quote `مرحبا,` or show a fatha without a finding.
- The watcher's debounce timer no longer throws if the watcher is disposed
  while the timer is in flight.

### Added

- A test renders one error, one warning, and one info through JSON, GitHub,
  SARIF, MSBuild, LSP, and JUnit and checks that the rule id and severity
  stay aligned. SARIF info is `note`, GitHub info is `notice`, LSP uses 1/2/3,
  and JUnit records info as skipped.

### Changed

- No other rule behavior changed.

### Tests

- Full suite: **592 tests pass**.

## [0.7.27] - 2026-12-03

### Added

- `--format lsp` prints one JSON-RPC `textDocument/publishDiagnostics`
  notification per locale file. Lines and characters are zero-based and the
  end position is exclusive. A file with no findings is included so an editor
  can clear stale markers. This is the editor groundwork; it is not a stdio
  language server.

### Changed

- `output.format` accepts `lsp`.
- No rule behavior changed.

### Tests

- Full suite: **589 tests pass**.

## [0.7.26] - 2026-12-03

### Added

- `--watch` lints once, then again when a file under a target path changes.
  Runs are separated by `---`. Ctrl+C stops the process. Changes are debounced,
  and writes to the `--output` file do not retrigger a run.

### Changed

- No rule behavior changed.

### Tests

- Full suite: **587 tests pass**.

## [0.7.25] - 2026-12-03

### Added

- `StrayDiacritic` warns when an Arabic diacritic (U+064B–U+065F or the
  superscript alef U+0670) does not follow an Arabic letter. A haraka stacked
  on shadda is quiet. Tatweel remains `Tatweel`.
- The rule can be set to `off`.

### Changed

- No other rule behavior changed.

### Tests

- Full suite: **584 tests pass**.

## [0.7.24] - 2026-12-03

### Added

- `ArabicPunctuation` warns when an ASCII comma, question mark, or semicolon
  sits next to Arabic letters. The Arabic marks are U+060C, U+061F, and
  U+061B.
- A comma between digits is not a finding. Punctuation inside a URL token or
  a placeholder is not a finding. The rule can be set to `off`.

### Changed

- No other rule behavior changed. Eastern and Western digit consistency stays
  on `MixedNumerals` and `numeralPolicy`. Tatweel stays on `Tatweel`.

### Tests

- Full suite: **581 tests pass**.

## [0.7.23] - 2026-12-03

### Added

- The README indexes every release from 0.7.3 through 0.7.23. Baseline files,
  gettext `.po`, and Android `strings.xml` stay documented where they already
  lived, because they shipped before 0.7.3.
- The config sample includes `glossary` and `placeholderDialectOverrides`.
- JSON output documents the `fix` object. The development section shows how
  to run the benchmarks project. Parallel parsing is described with the other
  limitations.

### Changed

- The roadmap blurb no longer lists per-path dialects, ordinal categories,
  SARIF, and `--fix` as future work. Those shipped in 0.7.4, 0.7.5, 0.7.7,
  and 0.7.18.
- No rule behavior changed.

### Tests

- Full suite: **578 tests pass**.

## [0.7.22] - 2026-12-03

### Added

- `docs/ci/gitlab-ci.yml` installs BidiLint and publishes a JUnit report with
  `--format junit --output bidilint-junit.xml`.
- `docs/ci/azure-pipelines.yml` installs BidiLint and prints MSBuild
  diagnostics with `--format msbuild`.
- Copy either recipe into the repository you want to lint. They install the
  published tool, unlike the GitHub Action, which packs this source tree when
  it is present.

### Changed

- No rule behavior changed.

### Tests

- Full suite: **577 tests pass**.

## [0.7.21] - 2026-12-03

### Added

- `--output <path>` writes the text, JSON, SARIF, GitHub, JUnit, or MSBuild
  report to a file. `--output -` keeps standard output. `--diff` without
  `--fix` writes the diff to that file. The parent directory must already
  exist, and the file is replaced atomically.
- A report file does not include terminal color.

### Changed

- No rule behavior changed.

### Tests

- Full suite: **575 tests pass**.

## [0.7.20] - 2026-12-03

### Added

- `benchmarks/BidiLint.Benchmarks` generates the 100,000-entry fixture in a
  temporary directory and times discovery, parsing, and linting. `--sets`,
  `--entries`, and `--budget-ms` change the shape and the time limit.
- The five-second CI gate in the test suite is unchanged.

### Changed

- No rule behavior changed.

### Tests

- Full suite: **572 tests pass**.

## [0.7.19] - 2026-12-03

### Added

- Locale files are parsed in parallel, at most eight at a time. Results are
  merged in path order, so diagnostics stay in the same order as a sequential
  load. Discovery itself stays single-threaded.
- The 100,000-entry benchmark still covers discovery, parsing, comparison, and
  linting, and it still has to finish within five seconds.

### Changed

- No rule behavior changed.

### Tests

- Full suite: **571 tests pass**.

## [0.7.18] - 2026-12-03

### Added

- `--fix` wraps a plain-text `UnisolatedLatin` run in LRI (U+2066) and PDI
  (U+2069) when the source span sits inside the value. The file is written
  atomically and linted again.
- `--diff` prints a unified diff and does not write. `--check` exits 4 when a
  fix would change a file.
- JSON and SARIF include the replacement even when `--fix` is not passed.
- Edits keep key order, indentation, line endings, a leading BOM, and existing
  escape sequences. Runs inside markup, placeholders, or an existing isolate
  are not edited. Formats without a decoded-to-source map are not edited.

### Changed

- `UnisolatedLatin` is marked fixable. Other rules are unchanged.

### Tests

- Full suite: **570 tests pass**.

## [0.7.17] - 2026-12-03

### Added

- YAML locale files (`.yml` and `.yaml`) use the same discovery as JSON:
  culture-named files (`en.yml`) and culture directories (`locales/ar/app.yaml`).
- Nested maps flatten to dotted keys. Plain, single-quoted, and double-quoted
  scalars are read. `#` comments are ignored.
- Multiline scalars, lists, flow collections, anchors, tags, and tabs produce
  `MalformedFile` instead of a guessed value.
- Added regressions for a nested dropped `{0}`, a culture directory, a
  multiline scalar, and a duplicate key.

### Changed

- No bidi or security rule behavior changed.

### Tests

- Full suite: **563 tests pass**.

## [0.7.16] - 2026-12-03

### Added

- Apple String Catalogs (`.xcstrings`) are locale files. Each `localizations`
  entry is a culture in one resource set, so a catalog is compared without a
  second path.
- `stringUnit.value` is the string. Plural `variations` become `key[one]`,
  `key[other]`, and the other category names, and they use the existing
  plural-group comparison. An extra Arabic category is not `ExtraKey`.
- Added regressions for a dropped `{0}`, plural variations, a source-only
  key, and a malformed catalog.

### Changed

- gettext `.po`, Android `strings.xml`, and Apple `.strings` were already
  supported. YAML locale files are still not.

### Tests

- Full suite: **559 tests pass**.

## [0.7.15] - 2026-12-03

### Added

- A composite GitHub Action at `.github/actions/bidilint`. In this repository
  it packs the local project. In any other checkout it installs the published
  `BidiLint` tool. It runs `bidilint --format github`.
- A pre-commit hook in `.pre-commit-hooks.yaml`. The `bidilint` executable
  must already be on `PATH`.
- Added a test that both recipes name the tool and the GitHub annotation format.

### Changed

- No lint rule behavior changed.

### Tests

- Full suite: **555 tests pass**.

## [0.7.14] - 2026-12-03

### Added

- XLIFF 1.2 and 2.0 files (`.xlf` and `.xliff`) are locale files. `source-language`
  / `srcLang` and `target-language` / `trgLang` become two cultures in one
  resource set, so a bilingual file is compared without a second path.
- `trans-unit` and `unit` ids are keys. Group ids are dotted prefixes. A unit
  with more than one XLIFF 2 segment uses `id#2` for the later segments.
- A missing `<target>` is `MissingKey`. Inline `<x id="count"/>` (and `ph`,
  `bx`, `ex`) becomes `{count}` so placeholder comparison can see it.
- A culture suffix on the file name (`app.ar.xlf`) supplies the target
  language when the file does not.
- Added regressions for a dropped `{0}`, an inline `<x>`, XLIFF 2, a missing
  target, and a non-xliff root.

### Changed

- `.resx`, Android `strings.xml`, Apple `.strings`, and gettext `.po` were
  already supported. YAML and `.xcstrings` are still not.

### Tests

- Full suite: **553 tests pass**.

## [0.7.13] - 2026-12-03

### Added

- `--format junit` and `output.format: "junit"` write a JUnit XML report.
  Errors and warnings are failures. Infos are skipped. A clean run is one
  passing `lint` testcase. Text in the XML is escaped.
- `--format msbuild` and `output.format: "msbuild"` write
  `file(line,col): warning CODE: message [key]`, the line format MSBuild and
  Visual Studio use to jump to a diagnostic.
- `--quiet` omits warnings in both formats.
- Added regressions for a clean JUnit run, escaped failure text, an MSBuild
  warning line, and quiet mode.

### Changed

- No rule behavior changed.

### Tests

- Full suite: **548 tests pass**.

## [0.7.12] - 2026-12-03

### Added

- SARIF results for baselined findings carry an external suppression whose
  justification says the finding was accepted in the baseline. Ignored
  findings use the ignore reason.
- A diagnostic that carries a fix is emitted as a SARIF `fixes` replacement:
  the deleted region is the edit span and `insertedContent.text` is the
  replacement.
- Added a baseline round-trip and a constructed fix regression.

### Changed

- Visible findings are unchanged. No rule behavior changed.

### Tests

- Full suite: **544 tests pass**.

## [0.7.11] - 2026-12-03

### Added

- `glossary` is an opt-in list of terms. A string is an exact term. An object
  `{ "term", "match" }` can set `match` to `exact` or `case-insensitive`.
- `GlossaryMismatch` warns when the base value contains a glossary term and
  the translation does not contain that spelling. A term that is absent from
  the base is not required. An empty glossary reports nothing.
- Isolation of Latin terms stays on `UnisolatedLatin`.
- Added regressions for no glossary, a dropped exact term, a matching
  spelling, a case-insensitive term, and a term the base does not use.

### Changed

- No bidi or security rule behavior changed when `glossary` is empty.

### Tests

- Full suite: **542 tests pass**.

## [0.7.10] - 2026-12-03

### Added

- `WhitespaceDrift` warns when a translation's leading whitespace, trailing
  whitespace, newline count, or a run of repeated spaces differs from the
  base. A translation with the same whitespace shape is quiet. Empty or
  whitespace-only values stay on `EmptyValue`.
- One finding lists every difference for that value.
- Added regressions for a leading space, a trailing newline, repeated spaces,
  a matching shape, an empty value, and turning the rule off.

### Changed

- No bidi or security rule behavior changed.

### Tests

- Full suite: **537 tests pass**.

## [0.7.9] - 2026-12-03

### Added

- `UntranslatedValue` warns when a translated value is identical to the base
  value and still contains letters outside placeholders. `{0}`, `%s`,
  `{{name}}`, and other placeholder-only values are ignored.
  `rules.UntranslatedValue.allow` lists whole values that may stay in the
  source language.
- Added regressions for a copied sentence, a real translation, a
  placeholder-only value, an allowed value, and turning the rule off.

### Changed

- Whitespace drift is still not a separate rule. No bidi or security rule
  behavior changed. The checked-in RTL corpus gains one warning: the Arabic
  NFC fixture `normalization.benign` is identical to its English source.

### Tests

- Full suite: **531 tests pass**.

## [0.7.8] - 2026-12-03

### Added

- `MarkupMismatch` compares the HTML/XML tag sequence in a translation with
  the base value. Tag names and whether each tag opens, closes, or is empty
  are compared. Translated text inside the tags is not.
- `HtmlUnbalanced` reports a closing tag with no match, a closing tag that
  does not match the innermost open tag, and a tag that is never closed.
- `<br>` and `<br/>` are the same empty tag, as are the other HTML void tags
  (`img`, `hr`, `input`, and the rest of that set). A less-than sign that is
  not a complete tag, such as `a < b`, is not markup.
- Added regressions for a dropped tag, reordered tags, void tags, an unclosed
  tag, a stray close, a mismatched close, prose less-than signs, and turning
  `MarkupMismatch` off.

### Changed

- When either value is unbalanced, `HtmlUnbalanced` is the finding and
  `MarkupMismatch` is not also reported for that pair. No bidi or security
  rule behavior changed.

### Tests

- Full suite: **526 tests pass**.

## [0.7.7] - 2026-12-03

### Added

- `--format sarif` and `output.format: "sarif"` write a SARIF 2.1.0 log for
  GitHub code scanning. The driver lists every catalog rule with its default
  level, help URI, and description. Each visible finding is a result with
  `ruleId`, `ruleIndex`, level (`error`, `warning`, or `note`), a relative
  artifact URI, a region when the finding has a span, and related locations
  for the base string.
- Artifact URIs escape spaces and other reserved characters per path segment.
- Added regressions for a spanned `PluralMismatch`, a `MissingKey` related
  location, a warning level, an escaped URI, and config `output.format`.

### Changed

- Suppressed findings stay in the JSON report. They are not repeated in the
  SARIF log. No rule behavior changed.

### Tests

- Full suite: **517 tests pass**.

## [0.7.6] - 2026-12-03

### Added

- `--format github` and `output.format: "github"` print GitHub Actions
  workflow commands. Errors, warnings, and infos become `::error`,
  `::warning`, and `::notice`, with `file`, `line`, `col`, `endLine`,
  `endColumn`, and `title`. The message includes the key when there is one.
- Command properties escape `%`, CR, LF, `:`, and `,`. The message escapes
  `%`, CR, and LF. `--quiet` omits warning and notice annotations.
- Added regressions for a spanned `PluralMismatch`, quiet mode, config
  `output.format`, and a comma in a file name.

### Changed

- No rule behavior changed.

### Tests

- Full suite: **513 tests pass**.

## [0.7.5] - 2026-12-03

### Added

- `PluralMismatch` checks ICU `selectordinal` keywords against CLDR 47
  ordinal categories. Ordinal sets are not the cardinal sets: English
  ordinals are `one`, `two`, `few`, and `other`, while Arabic ordinals are
  only `other`.
- An explicit ordinal value such as `=1` is still not a category. Cardinal
  checks for ICU `plural`, Android quantities, and i18next suffixes are
  unchanged.
- Added regressions for English `many`, Arabic `one`, an explicit `=1`, and
  a cardinal `few` that stays a cardinal finding.

### Changed

- No bidi or security rule behavior changed. Gettext `msgstr[n]` indexes
  remain unchecked.

### Tests

- Full suite: **508 tests pass**.

## [0.7.4] - 2026-12-03

### Added

- `placeholderDialectOverrides` sets the placeholder dialect for a glob
  relative to the config file. Each entry is `{ "path", "dialect" }`. The
  first matching path wins. Files that match nothing keep
  `placeholderDialects`.
- Each file is parsed with its own dialect, so a legacy tree can use `icu`
  while the rest of the repository stays on `auto`. A placeholder comparison
  is skipped when either file resolves to `none`.
- Added regressions for a printf override under a global ICU dialect, a
  `none` override that leaves another tree checked, first-match order, and an
  unknown dialect name.

### Changed

- No bidi, plural-category, or security rule behavior changed when no
  overrides are configured.

### Tests

- Full suite: **490 tests pass**.

## [0.7.3] - 2026-12-03

### Added

- `PluralMismatch` reports a named cardinal plural category that CLDR 47 does
  not assign to that culture. ICU plural keywords and Android `quantity`
  values are checked against the culture of the file that contains them.
  Explicit ICU values such as `=0` are exact matches and are not categories.
- i18next suffix groups use the same table. `_few` in English, `_one` in
  Japanese, and `_two` in French are reported. `_zero` stays legal on JSON
  suffix keys because i18next selects it when the count is 0, including for
  languages whose CLDR set has no zero category. Android `quantity="zero"`
  and the ICU keyword `zero` do not get that exception.
- One-form i18next grouping now follows the CLDR 47 "other"-only set.
  Vietnamese (`vi`) is one-form, so a lone `_other` is a complete group.
  A language that is not in the CLDR table stays multi-form.
- Added regressions for English, French, Hebrew, Arabic, Japanese,
  Vietnamese, and an unknown language (`tg`); ICU `=0`, nested plurals, and
  `selectordinal`; i18next `_zero`; Android quantities; gettext numeric
  forms; and turning the rule down or off.

### Changed

- `selectordinal` keywords are not checked. English ordinals use `two` and
  `few`, which are not English cardinal categories, so applying the cardinal
  table there would be a false positive. Gettext `msgstr[n]` indexes are not
  categories and stay unchecked.
- A keyword that is not a CLDR category, such as `others`, is reported even
  when the language is missing from the table. A real keyword such as `few`
  is not reported for an unknown language.
- Tests use Microsoft.NET.Test.Sdk 18.12.0 (Dependabot PR #32). The
  18.12.0 notes describe CVE-2026-105544 in `Microsoft.TestPlatform.CLI`.
  That package is not a dependency of Microsoft.NET.Test.Sdk, so the patched
  CLI still comes from the .NET SDK rather than from this package reference.
  The bump builds, and the suite passes on SDK 8.0.428.
- No bidi or security rule behavior changed. The checked-in RTL corpus and
  storefront samples do not gain findings. The Nextcloud field trees were not
  re-measured for this release.

### Tests

- Full suite: **485 tests pass**.

## [0.7.2] - 2026-10-27

### Added

- i18next v4 plural suffix keys (`_zero`, `_one`, `_two`, `_few`, `_many`,
  `_other`) are grouped by the full parent key when the same JSON object
  contains `_other`. A lone `_other` is a valid one-form group only for
  recognized one-form cultures; in a multi-form culture it remains an
  incomplete group. Nested objects use the parent path, for example
  `cart.item` for `cart.item_one` and `cart.item_other`.
- Grouped i18next keys reuse the plural-group comparison: additional target
  categories no longer produce `ExtraKey`, individual base forms are not
  reported missing when the target group exists, and placeholder parity is
  checked over the union of branches. A target group missing `_other` still
  reports `MissingKey` for the base `_other` entry.
- Added 15 i18next regressions covering flat and nested groups, additional
  target categories, one-form `_other` targets and bases, a multi-form target
  with only `_other`, missing `other`, a missing group that still checks
  surviving branches, branch-specific count omission, count dropped from every
  branch, an extra category with a wrong placeholder, lone `_one` keys, an
  ordinary base `_other`, non-string `_other` values, and ARB exclusion. Added a
  `CultureTag` theory for recognized one-form and multi-form cultures.

### Changed

- A lone `_one` key remains an ordinary key. A lone `_other` is a group only
  for recognized one-form cultures; in a multi-form culture it stays
  incomplete, so missing base categories are still reported.
- One-form detection uses a narrow CLDR cardinal language set. Full per-culture
  plural-category validation remains planned.
- ARB, generic JSON arrays, Android `<string-array>`, and Nextcloud `_::_`
  arrays keep their existing behavior.
- No bidi or security rule behavior changed.

### Tests

- Full suite: **447 tests pass**.
- The Nextcloud field corpus does not use i18next suffix keys; the 0.7.2 run
  keeps the 0.7.1 counts.

## [0.7.1] - 2026-10-26

### Added

- Flattened plural groups are now paired by key and culture for Nextcloud-style
  JSON arrays (`_singular_::_plural_`), Android `<plurals>` items, and gettext
  `msgstr[n]` forms. The metadata is internal; the JSON report schema and
  flattened public keys are unchanged.
- Group-aware placeholder comparison checks the union of non-empty branches,
  preserving the maximum multiplicity seen in any one branch. Additional target
  plural categories no longer produce `ExtraKey`, and a singular-like branch may
  omit the count without producing a false `PlaceholderMismatch`.
- Named Android plural groups still require the CLDR-mandated `other` category;
  a group missing `other` reports `MissingKey` for that branch.
- Added 30 regressions covering Nextcloud Persian/Hebrew/Arabic plural
  shapes, nested ICU categories, cross-variant swaps, multi-variant pairing,
  repeated placeholders, Android and PO groups, generic arrays, bidi analysis,
  empty branches, placeholder syntax, POT templates, and PO per-form spans.

### Fixed

- Fixed false `ExtraKey` findings for additional plural forms in JSON,
  Android, and PO resources.
- Fixed false `PlaceholderMismatch` findings when a plural branch legitimately
  omits the count placeholder, including the Nextcloud
  `_%n app has an update available_::_%n apps have an update available_` and
  `_%n folder_::_%n folders_` arrays.
- Nested ICU placeholders now use the maximum multiplicity per branch, so an
  extra target plural category may repeat `{name}` without a false mismatch.
  Exact selector variants are paired globally and compared in full; unmatched
  extra categories are checked against the base union, so a target-only nested
  name is still reported. Swaps between two variants that both add categories
  remain outside this check.
- POT plural templates now use `msgid_plural` for non-zero forms instead of
  repeating the singular `msgid`.
- An Android group missing `other` now reports only `MissingKey`; the
  remaining branches are not compared as a union.
- PO plural diagnostics use the span of the form that contains the offending
  placeholder, not always `msgstr[0]`.

### Changed

- JSON arrays are paired as plural groups only when the key has the Nextcloud
  `_::_` shape (a leading or `._` singular segment and a trailing `_`). Generic
  `colors::palette`, `colors_::_palette`, and arrays under a `namespace::thing`
  parent remain indexed lists.
- Generic JSON string arrays and Android `<string-array>` remain indexed lists
  and still report extra and missing items.
- A placeholder missing from every branch of a plural group is still reported;
  branch-specific placeholder drops inside a group are not reported
  individually yet. Same-selector swaps and swaps between two variants that
  both add categories remain invisible because those variants are merged or
  handled by the union check.
- No bidi or security rule behavior changed.

### Tests

- The full suite is now 422 tests. The Nextcloud field corpus was re-run:
  core 422 findings (262 errors / 160 warnings), settings 1,777 (983 / 794),
  and the five-app set 1,963 (1,122 / 841). The only removed findings were the
  known flattened-plural `ExtraKey` and `PlaceholderMismatch` false positives;
  no new findings were introduced.

## [0.7.0] - 2026-10-26

### Added

- Added a placeholder AST with dialect adapters for .NET composite
  (`{0}`, `{0:N2}`, escaped `{{`/`}}`, named arguments), ICU MessageFormat 1
  (`plural`, `select`, `selectordinal`, `#`, `=0`, `offset:`, apostrophe
  escaping, nested placeholders), printf (`%s`, `%1$s`, `%d`, `%%`,
  `%(name)s`, `%@`), i18next/Angular/Mustache (`{{name}}`), Rails
  (`%{name}`), and JavaScript templates (`${name}`).
- Added `PlaceholderSyntax` for malformed or unclosed placeholders and
  `PlaceholderType` for format-specifier or argument-type differences. Both
  are configurable, baselinable, and documented in the generated rule catalog.
- Placeholder comparison now compares names as a multiset instead of raw
  source strings, reports missing and extra arguments with target and related
  base spans, and checks ICU select branch parity, the required `other` branch,
  and nested placeholders inside branches. Plural categories may differ by
  language, so Arabic `zero`/`two`/`few`/`many` branches are accepted.
- ICU branch message text remains visible to bidi, numeral, normalization, and
  security analysis. Only ICU argument syntax, selectors, braces, `#`, and
  nested placeholders are masked.

### Changed

- `placeholderDialects` now accepts `auto`, `dotnet` (alias `braced`), `icu`,
  `printf`, `i18next`, `angular`, `rails`, `javascript`, `mustache` (alias
  `handlebars`), and `none`. `auto` uses the format default (.resx -> .NET,
  ARB -> ICU, Android/Apple/PO -> printf, JSON -> detection). Selecting more
  than one specific dialect is a config error because a message is never
  parsed as two dialects at once.
- `PlaceholderMismatch` no longer treats escaped .NET braces or ICU syntax as
  raw placeholder names. Existing JSON/text report fields are unchanged.

### Deferred

- Flattened JSON/Android/PO plural groups still compare branch by branch, so
  additional plural forms can still produce `ExtraKey` and a singular branch
  that omits the count can still produce `PlaceholderMismatch` until the
  0.7.x plural-group slice.
- Per-path dialect overrides, CLDR plural-category validation per culture,
  markup parity, value/glossary rules, and auto-fix remain later milestones.

### Tests

- Added 24 placeholder tests covering escaped braces, .NET format differences,
  missing `{1}`, printf positional/type/missing cases, ICU plural/select/
  apostrophe/nested cases, ICU branch bidi masking, i18next spacing, Rails,
  JavaScript, Nextcloud brace tags, syntax errors, config disabling, and every
  explicit dialect. The full suite is now 392 tests.

## [0.6.1] - 2026-10-26

### Fixed

- Fixed false `KeyCollision` findings when culture-named JSON files live in
  different directories. `JsonFileAdapter` now uses the containing directory
  as the logical resource set instead of the global name `json`, so
  `apps/files/l10n/ar.json` and `apps/settings/l10n/ar.json` are compared
  separately. Root-level `en.json` / `ar.json` use the resource set `.`.

### Tests

- Added regression coverage for separate culture-named JSON directories and
  for the root-level layout.

### Changed

- The JSON report's `resourceSet` value for culture-named files is now the
  relative containing directory rather than `json`. Explicit `files` mappings
  are unchanged. Consumers that matched on the old constant should switch to
  the directory or an explicit mapping.
- Added a [field-validation record](docs/field-validation.md) for the
  Nextcloud RTL corpus. The run found no crashes or malformed files; the
  plural-branch placeholder comparison and other 0.7 placeholder work remain
  explicitly out of scope.

## [0.6.0] - 2026-10-26

### Added

- Added a pinned Unicode 17.0.0 data foundation: a reproducible generator for
  bidi classes, scripts, bracket pairs, and mirroring; scalar-aware UTF-16
  iteration and escaping helpers; and Unicode version reporting in `--version`
  and the JSON `unicodeVersion` field.
- Added the UAX #9 bidi resolver: paragraph direction, explicit
  embeddings/isolates, weak and neutral resolution, paired brackets, implicit
  levels, whitespace/separator resets, and L2 visual ordering. The full Unicode
  17.0.0 `BidiTest` and `BidiCharacterTest` suites are checked in as compressed
  conformance fixtures and run on every test invocation.
- Replaced character-range RTL detection with Unicode 17 script, bidi-class,
  and letter-category detection. Arabic, Hebrew, Syriac, Thaana, N'Ko,
  Samaritan, Mandaic, Adlam, Hanifi Rohingya, and other RTL scripts are covered,
  including supplementary-plane characters. Explicit script subtags now
  override language defaults, so `az-Arab` is RTL while `ar-Latn` and
  `ku-Latn` are not.
- Rewrote isolation and control-character analysis with resolved UAX #9 levels
  and exact value spans. `UnisolatedLatin` now covers brands, URLs, emails,
  paths, code identifiers, versions, and file names; it recognizes LRI/FSI..PDI,
  `<bdi>`, `<code>`, `dir="ltr"`, and configured wrappers, and reports wrong
  isolate direction or a run split by an isolate boundary.
- Added `BidiControl`, `IsolateDepth`, and `NumberAdjacency` as configurable
  rules. Legacy embeddings/overrides are checked for balance, PDFs ignored
  inside isolates, and the Unicode depth limit; isolate nesting and empty
  isolates are reported; neutral-separated numbers are checked against the
  resolved visual order.
- Added the `isolationWrappers` config key and schema support for custom
  HTML/XML isolation elements. Rule metadata, generated rule docs, the JSON
  schema, and baselines are synchronized with the new rules.
- Added separate Western, Arabic-Indic (`0660–0669`), and Extended Arabic-Indic
  (`06F0–06F9`) numeral-system detection. `numeralPolicy` now accepts
  `extended-arabic-indic`, reports every system found, applies the configured
  policy, ignores digits in markup and placeholders, and points at the visible
  digit span.
- Added `PresentationForm`, `Normalization`, and `Tatweel` as configurable
  warning rules. Presentation Forms-A/B (`FB50–FDFF`, `FE70–FEFE`), non-NFC and
  mixed composed/decomposed text, and U+0640 tatweel are checked on visible
  values regardless of direction; markup and placeholders are masked.
- Added run-level bidi explanations to text and JSON reports: the escaped
  logical string, paragraph level, resolved level runs, and the visual token
  order for `NumberAdjacency`. Findings now carry an optional `bidi` object in
  JSON, and `Diagnostic.Bidi` exposes the same evidence to API consumers.
- Added `BidiOverride` and `InvisibleControl` as error-level security rules.
  `BidiOverride` reports every visible LRO/RLO, including balanced Trojan Source
  sequences. `InvisibleControl` reports mid-string BOMs, disallowed C0/C1
  controls, ZWJ/ZWNJ without a legitimate joining-script or emoji context, and
  LRM/RLM/ALM marks that do not change the paragraph level or any visible
  resolved level. Joiners remain accepted in Arabic/Persian/Urdu and other
  joining-script text, after Indic viramas, and in emoji ZWJ sequences.
- Added security-rule metadata and reasoned waivers. Security rules cannot be
  set under `rules`; a targeted `ignore` entry that names the rule and includes
  a reason can suppress a specific finding. Path-, culture-, and key-only
  ignores do not match security findings.
- Excluded security rules from baseline creation and rejected baseline entries
  that name them. `--update-baseline` leaves security findings visible and still
  affects the exit code.
- Added tests for security positives, benign contexts, reasoned waivers,
  config rejection, baseline exclusion/rejection, markup masking, and exact
  spans.
- Added a checked-in RTL fixture corpus with independent Arabic, Hebrew,
  Persian, and Urdu resource sets. It covers all eleven 0.6 rules with a
  positive and a benign counterpart, plus golden text and JSON reports with
  deterministic elapsed time and version.
- Added a deterministic 100,000-entry, 500-file benchmark fixture. The test
  suite enforces a five-second CI budget for discovery, parsing, comparison,
  and linting.
- Documented the full Unicode 17.0.0 UAX #9 conformance suite, the tested
  counts, and the exclusions for paragraph splitting, line layout, rendering,
  and higher-level protocols in `docs/conformance.md`.
- The full suite now has 366 tests.

### Changed

- `StringScan.HasArabicIndicDigits` now covers only Arabic-Indic digits
  (`0660–0669`). Use `HasExtendedArabicIndicDigits` or `NumeralSystems` for
  Extended Arabic-Indic digits.
- `MixedNumerals` now points at the first-to-last visible digit instead of the
  whole value, and its message reports every recognized numeral system.
- `Tatweel` defaults to `warning` (configurable to `info` or `off`) rather than
  the `info` default previously sketched in the roadmap.
- Security rules are non-suppressible through `rules` and baselines; only a
  targeted, reasoned `ignore` entry can waive one.
- `PresentationForm` no longer treats U+FEFF as an Arabic presentation form;
  U+FEFF is handled only as a BOM by `InvisibleControl`.

### Fixed

- Corrected the Presentation Forms-B range to `FE70–FEFE`, so a visible BOM is
  reported once by `InvisibleControl` instead of also as a presentation form.

## [0.5.0] - 2026-10-23

- Added `bidilint.json` (JSONC) with upward discovery, explicit `--config`,
  `--no-config`, and `--init`. Precedence is CLI > config > defaults.
- Added the published config schema (`schema/bidilint.schema.json`) with strict
  unknown-key validation, nested-key validation, and nearest-key suggestions.
- Added config controls for base culture, include/exclude globs, custom layout
  names, explicit file mappings, per-rule severity and options, allowed Latin
  terms, RTL cultures, numeral policy, placeholder dialect, isolation style,
  baseline path, `failOn`, and output settings.
- Added a rule metadata catalog that is the source of truth for default
  severity, help links, baseline eligibility, configurable rules, and
  generated rule documentation.
- Added reasoned ignore rules by rule, path glob, culture, and key glob, with
  optional expiry. Unused or expired ignore entries produce `StaleSuppression`
  warnings.
- Added baselines with SHA-256 fingerprints over rule, culture, key, and
  occurrence. Create/update/apply, stale-entry reporting, tamper checks, and
  deterministic ordering are covered by tests. Update runs do not write a
  partial baseline after an input path error or a missing base culture, and
  diagnostics that cannot be baselined still affect the exit code.
- Load, format, and configuration diagnostics cannot be reconfigured, ignored,
  or baselined; they always remain visible.
- Added `--baseline`, `--update-baseline`, `--no-baseline`, `--fail-on`,
  `--max-warnings`, `--quiet`, `--color`, `--no-color`, and `--debug`.
  `--strict` remains an alias for `--fail-on warning`, and `NO_COLOR` is
  honored.
- JSON reports now include resolved config, suppression and baseline details,
  suppressed findings, and info counts. Text output includes suppression
  counts and baseline-update status.
- Rule documentation is checked against the catalog in CI, and the package
  includes the schema and rule catalog.

### Known limitations in 0.5.0

- Path-scoped rule severity overrides are not implemented yet; path-aware
  `ignore` entries cover adoption exceptions. They are planned for 0.8.
- PO plural forms and ARB ICU placeholders still use the simple comparison
  behavior described in 0.4 and are scheduled for 0.7.
- Security-rule baseline restrictions and the full bidi engine are scheduled
  for 0.6.

## [0.4.0] - 2026-10-23

- Format adapters: JSON culture files and culture directories, `.resx`,
  Android resources, Apple `.strings`, gettext PO/POT, and Flutter ARB all
  produce the same `LocaleDocument` model. Rules stay format-agnostic.
- Layout-aware resource sets: `locales/en/translation.json` pairs with
  `locales/ar/translation.json`; Android `res/values` pairs with
  `res/values-ar`; PO `locale/en/LC_MESSAGES/messages.po` pairs with
  `locale/ar/LC_MESSAGES/messages.po`; Apple `en.lproj` pairs with
  `ar.lproj`. Unrelated sets are never merged.
- Android support for `<string>`, `<plurals>` (`key[one]`), and
  `<string-array>` (`key[0]`), BCP-47 `values-b+ar+EG`, legacy
  `values-ar-rEG`, and `translatable="false"`.
- Apple `.strings` parser with comments, quoted/bare tokens, escapes, source
  positions, duplicate detection, and UTF-16 BOM support.
- gettext parser for `msgid`, `msgctxt`, `msgstr`, and plural forms, plus POT
  templates that use `msgid` as the base value.
- Flutter ARB support with `@@locale` metadata, `@key` metadata skipping, and
  filename conventions such as `app_en.arb`.
- JSON culture-directory discovery is explicit: only directories under known
  layout roots are treated as locales, so unrelated `app.json` files remain
  ignored.
- `NoLocaleFiles` now lists candidate files when discovery finds no usable
  locale, making empty runs actionable.
- Format names appear in the JSON report (`android`, `apple-strings`, `arb`,
  `po`), and the README documents every supported layout and its limitations.
- UTF-8/UTF-16 decoding is shared by text and XML formats; malformed encodings
  and malformed format syntax produce positioned `MalformedFile` diagnostics.

### Known limitations in 0.4.0

- PO plural forms are flattened; plural-aware comparison is planned for 0.7.
- ARB ICU placeholders are not yet parsed by the placeholder rule (0.7).
- Config files, baselines, SARIF, and auto-fix are later roadmap phases.

## [0.3.0] - 2026-10-23

- Trustworthy foundation: every parsed entry keeps its file and source span.
  Diagnostics now include a code, severity, culture, key, file, line/column
  range, related base location, help URL, and an optional fix model.
- File discovery is safe and explicit: generated folders and symlink loops are
  skipped; unreadable paths are errors instead of silent omissions.
- JSON and `.resx` parsing report `MalformedFile` with parser positions,
  `DuplicateKey`, flattening `KeyCollision`, and non-string JSON values.
- Culture detection now validates known BCP-47 tags. Arbitrary files such as
  `app.json` are ignored, while explicit non-culture files are input errors.
- Logical resource sets are kept separate: `Strings.resx` and `Errors.resx`
  compare independently, and JSON and `.resx` no longer merge implicitly.
- The CLI is testable end to end (`Cli.Run`), supports multiple paths,
  `--base`, `--format text|json`, `--strict`, `--help`, and `--version`.
- Exit codes are documented and stable: `0` clean, `1` usage, `2` input/path,
  `3` no locale files or missing base, `4` findings, `5` internal error.
  Errors fail by default; `--strict` also fails on warnings.
- Bidi checks now recognize Hebrew and other RTL scripts, not only Arabic.
- Build hardening: `.editorconfig`, `Directory.Build.props`, pinned SDK,
  warnings-as-errors, recommended analyzers, deterministic builds, CI matrix,
  package install smoke tests, Dependabot, and a README golden-output test.
- Version is read from assembly informational version; the source of truth is
  now `src/BidiLint/BidiLint.csproj`.

### Breaking changes in 0.3.0

- Findings exit with code `4` without `--strict`; previously errors only failed
  under `--strict`. Use `--strict` to also fail on warnings.
- JSON and `.resx` are separate resource sets. If you relied on JSON winning
  over `.resx` for a duplicate key, compare and consolidate those resources
  explicitly.
- Unknown culture file names are ignored during directory discovery and are an
  input error when passed as an explicit file.

## [0.2.0] - 2026-10-21

- `.resx` support: satellite files by name (`Strings.ar.resx`), a neutral
  `Strings.resx` counts as the base culture, non-string resources skipped.
  JSON and .resx merge per culture (JSON wins on duplicate keys).
- `--format json`: machine-readable report (files, counts, findings) for
  tooling. Sample .resx pair under `samples/resx-storefront`.

## [0.1.0] - 2026-10-21

- First release: JSON locale loading, structural checks against a base culture,
  and bidi checks (unisolated Latin runs, mixed numerals, unbalanced isolates)
  for RTL strings. `--strict` exit code for CI. Sample locale pair under
  `samples/storefront`.
