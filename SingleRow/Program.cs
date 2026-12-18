using System.Data.SqlClient;
using Dapper;
using Qsm.QTools.SqlServer;
using System.Diagnostics;
using System.Globalization;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var connectionString = Environment.GetEnvironmentVariable("BENCH_SQL");
if (args.Length > 1 && args[1] == "13") connectionString = new SqlConnectionStringBuilder(connectionString) { MultipleActiveResultSets = true }.ConnectionString;
using var owner = new SqlConnection(connectionString);
owner.Open(); var table = "##Point" + Guid.NewGuid().ToString("N");
Console.Error.WriteLine(owner.ServerVersion);

const int batch = 100000;
owner.Execute("""
CREATE TABLE #Invoices(Id int NOT NULL,Branch int NOT NULL,Customer nvarchar(24) NOT NULL,Date datetime NOT NULL,Amount decimal(18,2) NOT NULL,Tax decimal(18,2) NOT NULL,Posted bit NOT NULL,Item int NOT NULL,Note nvarchar(24) NULL,Store int NOT NULL,Quantity int NOT NULL,Currency int NOT NULL,Unit int NOT NULL,Cost int NOT NULL,Discount int NOT NULL,UserId int NOT NULL,CostCenter int NOT NULL,Account int NOT NULL,Region int NOT NULL,Category int NOT NULL,Serial int NOT NULL,ProjectId int NOT NULL,Salesman int NOT NULL,Payment int NOT NULL,TaxCode int NOT NULL,Status int NOT NULL,IsCredit bit NOT NULL,IsReturn bit NOT NULL,IsPaid bit NOT NULL,Reference nvarchar(24) NULL,PRIMARY KEY CLUSTERED(Id));
DECLARE @b int=0;
WHILE @b<100000 BEGIN
;WITH d(n) AS (SELECT * FROM (VALUES(0),(1),(2),(3),(4),(5),(6),(7),(8),(9))v(n)),
s(i) AS (SELECT @b+CAST(ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1 AS int) FROM d a,d b,d c,d e,d f)
INSERT #Invoices SELECT i,i%20,CONCAT(N'عميل',i%1000),DATEADD(day,i%1000,'20200101'),(i%1000)/10.0,(i%20)/100.0,1-i%2,i%500,IIF(i%4=0,NULL,N'بيع'),i%50,i%100,i%5,i%10,i%1000,i%25,i%200,i%100,i%1000,i%20,i%250,i%500,i%100,i%50,i%4,i%5,i%10,i%2,i%5,i%4,IIF(i%5=0,NULL,N'ERP') FROM s OPTION(MAXDOP 1);
SET @b+=100000;
END
""".Replace("#Invoices", table), commandTimeout: 120);
string Query(int lo, int n) => $"SELECT * FROM {table} WHERE Id>={lo} AND Id<{lo + n} ORDER BY Id OPTION(MAXDOP 1)";
var expected = new object[1000][];
using (var cmd = owner.CreateCommand())
{
    cmd.CommandText = Query(0, 1000);
    using var r = cmd.ExecuteReader();
    for (int i = 0; i < 1000; i++) { if (!r.Read()) throw new Exception(); r.GetValues(expected[i] = new object[30]); }
}
bool CheckTyped(Invoice x, int i, object[] a) => x.Id == i && x.Branch == (int)a[1] && x.Customer == (a[2] as string) && x.Date == (DateTime)a[3] && x.Amount == (decimal)a[4] && x.Tax == (decimal)a[5] && x.Posted == (bool)a[6] && x.Item == (int)a[7] && x.Note == (a[8] as string) && x.Store == (int)a[9] && x.Quantity == (int)a[10] && x.Currency == (int)a[11] && x.Unit == (int)a[12] && x.Cost == (int)a[13] && x.Discount == (int)a[14] && x.UserId == (int)a[15] && x.CostCenter == (int)a[16] && x.Account == (int)a[17] && x.Region == (int)a[18] && x.Category == (int)a[19] && x.Serial == (int)a[20] && x.ProjectId == (int)a[21] && x.Salesman == (int)a[22] && x.Payment == (int)a[23] && x.TaxCode == (int)a[24] && x.Status == (int)a[25] && x.IsCredit == (bool)a[26] && x.IsReturn == (bool)a[27] && x.IsPaid == (bool)a[28] && x.Reference == (a[29] as string);

string[] labels = { "Dapper.QuerySingle<T>", "ConnectDb.GetSingleRow<T>", "Dapper.QuerySingle", "ConnectDb.GetSingleResult", "QDataTable.GetSingleResult", "Dapper.ExecuteScalar", "ConnectDb.GetFieldValue", "Dapper.Exists", "ConnectDb.IsFound" };
Console.WriteLine("round,method,calls,ms");
var ok = new bool[] { true, true, true, false, false, true, false, true, false };
for (int round = 0; round <= 4; round++) foreach (int k in (round % 2 == 1 ? Enumerable.Range(0, 9) : Enumerable.Range(0, 9).Reverse()))
    {
        if (!ok[k]) continue;
        try
        {
            using var db = new ConnectDb(connectionString); db.Open(); var con = db.GetConnection;
            int count = round == 0 ? 10 : 250;
            double ms = 0;
            for (int j = 0; j < count; j++)
            {
                int i = Math.Max(0, round - 1) * 250 + j;
                bool present = i % 2 == 0;
                string sql = k < 5 ? Query(i, 1) : $"SELECT Id FROM {table} WHERE Id={((k >= 7 && !present) ? i + 100000 : i)}";
                var start = Stopwatch.GetTimestamp();
                object x = k switch
                {
                    0 => con.QuerySingle<Invoice>(sql),
                    1 => db.GetSingleRow<Invoice>(sql),
                    2 => (object)con.QuerySingle(sql),
                    3 => db.GetSingleResult(sql),
                    4 => QDataTable.GetSingleResult(con, sql),
                    5 => con.ExecuteScalar<int>(sql),
                    6 => db.GetFieldValue(sql, "Id"),
                    7 => con.Query<int>(sql).Any(),
                    8 => db.IsFound(sql),
                    _ => throw new Exception()
                };
                ms += Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                if (k < 2) { if (!CheckTyped((Invoice)x, i, expected[i])) throw new Exception("wrong row"); }
                else if (k < 5)
                {
                    var fields = x is IDictionary<string, object> dict ? dict.Values.ToArray() : Enumerable.Range(0, 30).Select(p => ((Qsm.QTools.SqlServer.Dynamic.QObject)x)[p]).ToArray();
                    if (!fields.Select(v => v ?? DBNull.Value).SequenceEqual(expected[i])) throw new Exception("wrong values");
                }
                else if (k < 7 ? !Equals(i, x) : !Equals(present, x)) throw new Exception("wrong scalar");
            }
            Console.WriteLine($"{round},{labels[k]},{count},{ms:F4}");
        }
        catch (Exception e) { ok[k] = false; Console.Error.WriteLine(labels[k] + " " + e.Message); }
    }
