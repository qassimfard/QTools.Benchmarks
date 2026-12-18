using System.Data.SqlClient;
using Dapper;
using Qsm.QTools.SqlServer;
using System.Diagnostics;
using System.Globalization;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var connectionString = Environment.GetEnvironmentVariable("BENCH_SQL");
if (args.Length > 1 && args[1] == "13") connectionString = new SqlConnectionStringBuilder(connectionString) { MultipleActiveResultSets = true }.ConnectionString;
using var db = new ConnectDb(connectionString);
db.Open(); var con = db.GetConnection;
Console.Error.WriteLine(con.ServerVersion);

const int batch = 100000;
if (args.Length == 0)
{
    var failed = new HashSet<int>(); var table = "##Bench" + Guid.NewGuid().ToString("N");
    con.Execute("""
CREATE TABLE #Invoices(Id int NOT NULL,Branch int NOT NULL,Customer nvarchar(24) NOT NULL,Date datetime NOT NULL,Amount decimal(18,2) NOT NULL,Tax decimal(18,2) NOT NULL,Posted bit NOT NULL,Item int NOT NULL,Note nvarchar(24) NULL,Store int NOT NULL,Quantity int NOT NULL,Currency int NOT NULL,Unit int NOT NULL,Cost int NOT NULL,Discount int NOT NULL,UserId int NOT NULL,CostCenter int NOT NULL,Account int NOT NULL,Region int NOT NULL,Category int NOT NULL,Serial int NOT NULL,ProjectId int NOT NULL,Salesman int NOT NULL,Payment int NOT NULL,TaxCode int NOT NULL,Status int NOT NULL,IsCredit bit NOT NULL,IsReturn bit NOT NULL,IsPaid bit NOT NULL,Reference nvarchar(24) NULL,PRIMARY KEY CLUSTERED(Id));
DECLARE @b int=0;
WHILE @b<10000000 BEGIN
;WITH d(n) AS (SELECT * FROM (VALUES(0),(1),(2),(3),(4),(5),(6),(7),(8),(9))v(n)),
s(i) AS (SELECT @b+CAST(ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1 AS int) FROM d a,d b,d c,d e,d f)
INSERT #Invoices SELECT i,i%20,CONCAT(N'عميل',i%1000),DATEADD(day,i%1000,'20200101'),(i%1000)/10.0,(i%20)/100.0,1-i%2,i%500,IIF(i%4=0,NULL,N'بيع'),i%50,i%100,i%5,i%10,i%1000,i%25,i%200,i%100,i%1000,i%20,i%250,i%500,i%100,i%50,i%4,i%5,i%10,i%2,i%5,i%4,IIF(i%5=0,NULL,N'ERP') FROM s OPTION(MAXDOP 1);
SET @b+=100000;
END
""".Replace("#Invoices", table), commandTimeout: 600);
    int[] ids = { 0, 1, 3, 4, 6, 5, 7, 9, 10, 12, 15, 17, 18, 19, 20, 21, 22, 24 };
    Console.WriteLine("batch,method,ms,bytes,rows,countProperty");
    for (int pass = 0; pass < 2; pass++) foreach (int id in pass == 0 ? ids : ids.Reverse())
        {
            if (pass == 1 && failed.Contains(id)) continue;
            Console.Error.WriteLine($"Starting {id} pass {pass} {DateTime.Now:T}");
            var psi = new ProcessStartInfo("dotnet") { UseShellExecute = false };
            psi.ArgumentList.Add(typeof(Invoice).Assembly.Location);
            foreach (string a in new[] { table, id.ToString(), (pass * 50).ToString(), "50" }) psi.ArgumentList.Add(a);
            using var child = Process.Start(psi); child.WaitForExit();
            if (child.ExitCode != 0) { Console.Error.WriteLine($"Stopped {id} exit {child.ExitCode}"); failed.Add(id); }
        }
    if (failed.Count > 0) Environment.ExitCode = 1;
    return;
}
string Query(int lo, int n) => $"SELECT * FROM {args[0]} WHERE Id>={lo} AND Id<{lo + n} ORDER BY Id OPTION(MAXDOP 1)";
var expected = new object[1000][];
using (var cmd = con.CreateCommand())
{
    cmd.CommandText = Query(0, 1000);
    using var r = cmd.ExecuteReader();
    for (int i = 0; i < 1000; i++) { if (!r.Read()) throw new Exception(); r.GetValues(expected[i] = new object[30]); }
}
bool CheckTyped(Invoice x, int i, object[] a) => x.Id == i && x.Branch == (int)a[1] && x.Customer == (a[2] as string) && x.Date == (DateTime)a[3] && x.Amount == (decimal)a[4] && x.Tax == (decimal)a[5] && x.Posted == (bool)a[6] && x.Item == (int)a[7] && x.Note == (a[8] as string) && x.Store == (int)a[9] && x.Quantity == (int)a[10] && x.Currency == (int)a[11] && x.Unit == (int)a[12] && x.Cost == (int)a[13] && x.Discount == (int)a[14] && x.UserId == (int)a[15] && x.CostCenter == (int)a[16] && x.Account == (int)a[17] && x.Region == (int)a[18] && x.Category == (int)a[19] && x.Serial == (int)a[20] && x.ProjectId == (int)a[21] && x.Salesman == (int)a[22] && x.Payment == (int)a[23] && x.TaxCode == (int)a[24] && x.Status == (int)a[25] && x.IsCredit == (bool)a[26] && x.IsReturn == (bool)a[27] && x.IsPaid == (bool)a[28] && x.Reference == (a[29] as string);
string[] labels = { "Dapper.Typed", "QDataTable.GetQuery<T>", "QDataTable.GetData<T>", "ConnectDb.GetTypedListOf", "ConnectDb.GetData<T>", "Dapper.Dynamic", "ConnectDb.GetGenericList", "QDataTable.GetQuery(reader)", "QDataTable.Load", "QDataTable.LoadW", "QDataTable.LoadWX", "QDataTable.LoadWXR", "QDataTable.ExecMulti", "QDataTable.GetDataWithChild(empty)", "ConnectDb.GetData", "ConnectDb.GetDataW", "ConnectDb.GetDataAsEnumerable", "ConnectDb.GetQueryEnumerable", "ConnectDb.GetDataTable", "ConnectDb.GetDataReader", "ConnectDb.GetDataReader(behavior)", "ConnectDb.GetDataAdapter", "Dapper.Reader", "ConnectDb.GetQueryInfo", "Dapper.ReaderTable" };
int lastCount = -1;
System.Collections.ICollection Fetch(int k, string sql)
{
    switch (k)
    {
        case 0: return con.Query<Invoice>(sql).AsList();
        case 1: return QDataTable.GetQuery<Invoice>(con, sql);
        case 2: return QDataTable.GetData<Invoice>(con, sql);
        case 3: return db.GetTypedListOf<Invoice>(sql);
        case 4: return db.GetData<Invoice>(sql);
        case 5: return con.Query(sql).AsList();
        case 6: return db.GetGenericList(sql);
        case 14: return db.GetData(sql);
        case 15: return db.GetDataW(sql);
        case 16: return db.GetDataAsEnumerable<Invoice>(sql).ToList();
        case 17: return db.GetQueryEnumerable(sql).ToList();
        case 18: return db.GetDataTable(sql).Rows;
        case 19:
        case 20:
        case 22:
            {
                using System.Data.IDataReader rd = k == 19 ? db.GetDataReader(sql) : k == 20 ? db.GetDataReader(sql, System.Data.CommandBehavior.Default) : con.ExecuteReader(sql);
                var rows = new List<object[]>(); while (rd.Read()) { var data = new object[30]; rd.GetValues(data); rows.Add(data); }
                return rows;
            }
        case 21: { using var adapter = db.GetDataAdapter(sql); var dt = new System.Data.DataTable(); adapter.Fill(dt); return dt.Rows; }
        case 23: { var info = db.GetQueryInfo(sql); return info.GetType().GetProperty("Data").GetValue(info) as System.Collections.ICollection ?? throw new Exception("QueryInfo type " + info?.GetType()); }
        case 24: { using var rd = con.ExecuteReader(sql); var dt = new System.Data.DataTable(); dt.Load(rd); return dt.Rows; }
        case 12: return QDataTable.ExecMulti(con, sql)[0];
        case 13: return QDataTable.GetDataWithChild<Invoice>(con, sql, Array.Empty<Type>());
    }
    using var cmd = con.CreateCommand(); cmd.CommandText = sql;
    using var reader = cmd.ExecuteReader(); sql = "reader" + k + sql;
    System.Data.Common.DbDataReader r = reader;
    switch (k)
    {
        case 7: return QDataTable.GetQuery(reader, typeof(Invoice), sql);
        case 8: var table = new QDataTable(); table.Load(reader, sql); lastCount = table.Count; return table.Rows;
        case 9: return QDataTable.LoadW(ref r, sql);
        case 10: return QDataTable.LoadWX(reader, sql);
        case 11: return QDataTable.LoadWXR(reader, sql);
        default: throw new Exception();
    }
}
bool Eq(object x, object y) => object.Equals(x ?? DBNull.Value, y);
void Verify(System.Collections.ICollection list, int lo, int n)
{
    if (list.Count != n) throw new Exception("count " + list.Count);
    int j = 0; foreach (object row in list)
    {
        int i = lo + j++; var a = expected[i % 1000];
        if (row is Invoice inv) { if (!CheckTyped(inv, i, a)) throw new Exception("typed row " + i); }
        else if (row is System.Data.DataRow dr) { if (!Equals(dr[0], i)) throw new Exception("Id"); for (int p = 1; p < 30; p++) if (!Eq(dr[p], a[p])) throw new Exception("data " + p); }
        else if (row is object[] arr) { if (!Equals(arr[0], i)) throw new Exception("Id"); for (int p = 1; p < 30; p++) if (!Eq(arr[p], a[p])) throw new Exception("array " + p); }
        else if (row is Qsm.QTools.SqlServer.Dynamic.QObject q)
        {
            if (!Equals(q[0], i)) throw new Exception("Id " + i);
            for (int p = 1; p < 30; p++) if (!Eq(q[p], a[p])) throw new Exception($"row {i} column {p} actual {q[p]} expected {a[p]}");
        }
        else if (row is IDictionary<string, object> map)
        {
            int p = 0; foreach (var pair in map) { if (!Eq(pair.Value, p == 0 ? i : a[p])) throw new Exception("dict " + i + " " + p); p++; }
            if (p != 30) throw new Exception("fields");
        }
        else if (!CheckGenerated(row, i, a)) throw new Exception("generated row " + i);
    }
}
bool CheckGenerated(dynamic x, int i, object[] a) => (int)x.Id == i && x.Branch == (int)a[1] && x.Customer == (a[2] as string) && x.Date == (DateTime)a[3] && x.Amount == (decimal)a[4] && x.Tax == (decimal)a[5] && x.Posted == (bool)a[6] && x.Item == (int)a[7] && x.Note == (a[8] as string) && x.Store == (int)a[9] && x.Quantity == (int)a[10] && x.Currency == (int)a[11] && x.Unit == (int)a[12] && x.Cost == (int)a[13] && x.Discount == (int)a[14] && x.UserId == (int)a[15] && x.CostCenter == (int)a[16] && x.Account == (int)a[17] && x.Region == (int)a[18] && x.Category == (int)a[19] && x.Serial == (int)a[20] && x.ProjectId == (int)a[21] && x.Salesman == (int)a[22] && x.Payment == (int)a[23] && x.TaxCode == (int)a[24] && x.Status == (int)a[25] && x.IsCredit == (bool)a[26] && x.IsReturn == (bool)a[27] && x.IsPaid == (bool)a[28] && x.Reference == (a[29] as string);
int idToRun = int.Parse(args[1]);
try
{
    var sample = Fetch(idToRun, Query(0, 1000)); Verify(sample, 0, 1000);
    Console.Error.WriteLine($"Warmup {labels[idToRun]} {sample.GetType()}");
    for (int b = int.Parse(args[2]); b < int.Parse(args[2]) + int.Parse(args[3]); b++) Measure(idToRun, b);
}
catch (Exception e) { Console.Error.WriteLine($"Error {labels[idToRun]} {e.Message} {e.StackTrace?.Split('\n')[0]}"); Environment.ExitCode = 2; }
void Measure(int k, int b)
{
    var sql = Query(b * batch, batch);
    if (b % 10 == 0) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
    var mem = GC.GetAllocatedBytesForCurrentThread(); var start = Stopwatch.GetTimestamp();
    var list = Fetch(k, sql);
    var ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    var alloc = GC.GetAllocatedBytesForCurrentThread() - mem;
    Verify(list, b * batch, batch);
    Console.WriteLine($"{b},{labels[k]},{ms:F4},{alloc},{list.Count},{(k == 8 ? lastCount : -1)}");
}
