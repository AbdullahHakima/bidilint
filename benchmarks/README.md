# BidiLint benchmarks

`BidiLint.Benchmarks` times discovery, JSON parsing, comparison, and linting.
It generates the fixture in a temporary directory and deletes it afterward.
The default shape matches the CI gate: 250 resource sets, 200 keys per culture,
100,000 entries across 500 files.

```bash
dotnet run -c Release --project benchmarks/BidiLint.Benchmarks
dotnet run -c Release --project benchmarks/BidiLint.Benchmarks -- --sets 2 --entries 2
dotnet run -c Release --project benchmarks/BidiLint.Benchmarks -- --budget-ms 5000
```

The process exits 1 when the fixture produces a finding or when `--budget-ms`
is exceeded. Fixture generation is not included in `elapsedMs`.

The CI gate stays in `tests/BidiLint.Tests/BenchmarkTests.cs`: 100,000 entries
must finish within five seconds. This project is the local measurement tool.
