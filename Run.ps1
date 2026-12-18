param([string]$Server='.\SQL20')
Set-Location $PSScriptRoot
$env:BENCH_SQL="Server=$Server;Database=tempdb;Integrated Security=True;TrustServerCertificate=True;Encrypt=True"
dotnet build .\SqlBench.csproj -c Release
if ($LASTEXITCODE) { throw 'Build failed' }
dotnet .\bin\Release\net9.0\SqlBench.dll 2>local.log | Tee-Object -FilePath local.csv
if ($LASTEXITCODE) { throw 'Benchmark failed' }
