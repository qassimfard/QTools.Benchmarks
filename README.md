# QTools.Benchmarks
Public benchmark project by Qassem Thabit Ali Fard. Compares the published Qsm.QTools.SqlServer 1.0.0 package with Dapper 2.1.66. QTools source is not included.

## Run on Windows
Install .NET 8 SDK, .NET Framework 4.8 developer pack and SQL Server. Create a dedicated empty benchmark database and set the environment variable QTOOLS_BENCH_CONNECTION to its connection string. Never use a production database.

```powershell
dotnet run -c Release -- --rows 10000000 --batch 100000 --repeats 3
```

The program generates 30 integer columns on SQL Server using a deterministic SQL query (no persistent tables), checks every returned field outside the timed region, rotates method order and reports retrieval times and managed memory deltas in benchmark.csv. Connection opening, validation and forced GC are excluded from timings. Memory delta is retained managed memory, not total allocations. This is a new reproducible benchmark, not the original historical benchmark harness. No new performance claims until measured. Requires SQL Server 2016+ compatibility level 130 or higher (OPENJSON).
