# Contributing

Thanks for helping improve VnText.

## Development

You need the .NET 8 SDK (`global.json` rolls forward to the newest 8.0 feature band).

```sh
dotnet build VnText.sln -c Release      # warnings are errors
dotnet test VnText.sln -c Release
dotnet format VnText.sln --verify-no-changes
```

CI runs the same commands on Ubuntu and Windows, packs the NuGet package and scans the history
with gitleaks. A pull request is merged only when every check is green.

## Guidelines

1. Keep the library dependency-free and compatible with both `net8.0` and `netstandard2.0`.
   Avoid APIs that only exist on newer frameworks unless they are behind `#if`.
2. Do not rely on ICU or the current culture for Vietnamese behaviour; use the tables in
   `VnLetters` so results stay identical in invariant-globalization and AOT builds.
3. Every public member needs XML documentation (the build fails otherwise).
4. Add test vectors for every rule you change, especially the edge cases (zero groups in numbers,
   `qu`/`gi` syllables, upper case, NFD input).
5. Use synthetic identifiers in tests and examples: never real tax codes, ID numbers or phone
   numbers of real people or companies.
6. Phone prefix or province updates should cite a public source in the pull request.
7. Add a line to `CHANGELOG.md` under `[Unreleased]`.
