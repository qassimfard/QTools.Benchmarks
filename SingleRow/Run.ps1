param([string]$Server='.\SQL20')
Set-Location $PSScriptRoot
$env:BENCH_SQL="Server=$Server;Database=tempdb;Integrated Security=True;TrustServerCertificate=True;Encrypt=True"
dotnet build -c Release
if ($LASTEXITCODE) { throw 'Build failed' }
dotnet .\bin\Release\net9.0\Single.dll 2>single.log | Tee-Object -FilePath single.csv
if ($LASTEXITCODE) { throw 'Benchmark failed' }
