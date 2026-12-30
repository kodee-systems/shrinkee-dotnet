# Contributing

Issues and pull requests are welcome.

```bash
dotnet format --verify-no-changes
dotnet test --configuration Release
```

`dotnet format` is the formatter, and `.editorconfig` holds its rules. Warnings are errors, lines are at most
120 characters, and every public member has an XML doc comment. The package targets .NET 8. The tests run on .NET 8 and .NET 10, so both runtimes are needed.
