# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.0] - 2026-12-28

### Added

- `VietnameseText.RemoveDiacritics` (including đ/Đ, NFC/NFD/mixed input) and `VietnameseText.ToSlug`
  with separator, case and word-boundary length options.
- `VietnameseNormalizer.Compose` / `Decompose`, ICU-free and matching Unicode NFC/NFD for Vietnamese
  letters, and `NormalizeToneMarks` for old-style (`hòa`) and new-style (`hoà`) tone placement.
- `VietnameseComparer` (`IComparer<string?>`, `IComparer`) with Vietnamese alphabet order, dictionary
  or textbook tone order, optional case-insensitivity.
- `NumberToWords.Convert` for `long`/`ulong` and `NumberToWords.ConvertVnd`, with linh/lẻ,
  nghìn/ngàn, tư/bốn and capitalisation options.
- `VietnameseName.Parse` (family, middle and given name, compound family names) and `ToTitleCase`.
- `TaxCode` (10/13-digit MST, mod-11 check digit), `CitizenId` (12-digit structure, province, sex,
  birth year) and `VietnamesePhone` (current mobile prefixes, +84/E.164, legacy 11-digit conversion).
- Multi-targeting `net8.0` (AOT/trim analysers on) and `netstandard2.0`; NuGet package with symbols
  built in CI and attached to GitHub releases with `SHA256SUMS`.

[Unreleased]: https://github.com/thanhan92f1/vntext-dotnet/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/thanhan92f1/vntext-dotnet/releases/tag/v0.1.0
