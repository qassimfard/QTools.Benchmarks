using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using QTools;
using Dapper;

public sealed class Row {
    public int C0 { get; set; }
    public int C1 { get; set; }
    public int C2 { get; set; }
    public int C3 { get; set; }
    public int C4 { get; set; }
    public int C5 { get; set; }
    public int C6 { get; set; }
    public int C7 { get; set; }
    public int C8 { get; set; }
    public int C9 { get; set; }
    public int C10 { get; set; }
    public int C11 { get; set; }
    public int C12 { get; set; }
    public int C13 { get; set; }
    public int C14 { get; set; }
    public int C15 { get; set; }
    public int C16 { get; set; }
    public int C17 { get; set; }
    public int C18 { get; set; }
    public int C19 { get; set; }
    public int C20 { get; set; }
    public int C21 { get; set; }
    public int C22 { get; set; }
    public int C23 { get; set; }
    public int C24 { get; set; }
    public int C25 { get; set; }
    public int C26 { get; set; }
    public int C27 { get; set; }
    public int C28 { get; set; }
    public int C29 { get; set; }
}
public static class Program {
    static int Arg(string[] args,string name,int fallback) {
        int i=Array.IndexOf(args,name); return i<0?fallback:int.Parse(args[i+1],CultureInfo.InvariantCulture);
    }
    static string Sql(int start,int count) {
        return "WITH d AS (SELECT CONVERT(int,[key]) n FROM OPENJSON('[0,1,2,3,4,5,6,7,8,9]')), nums AS (SELECT TOP ("+count+") ROW_NUMBER() OVER (ORDER BY a.n,b.n,c.n,d.n,e.n,f.n,g.n)-1 AS n FROM d a CROSS JOIN d b CROSS JOIN d c CROSS JOIN d d CROSS JOIN d e CROSS JOIN d f CROSS JOIN d g) SELECT "+
            string.Join(",",Enumerable.Range(0,30).Select(i=>"CONVERT(int,n+"+start+"+"+i+") AS C"+i))+" FROM nums ORDER BY n";
    }
    static void Validate(IEnumerable rows,int start,int count) {
        int n=0;
        foreach(object row in rows) {
            for(int c=0;c<30;c++) {
                string key="C"+c;
                object value;
                if(row is IDictionary<string,object> dict) value=dict[key];
                else { var p=row.GetType().GetProperty(key); if(p!=null) value=p.GetValue(row); else {var f=row.GetType().GetField(key); if(f==null) throw new InvalidOperationException("Missing "+key); value=f.GetValue(row); } }
                if(Convert.ToInt32(value)!=start+n+c) throw new InvalidOperationException("Value mismatch "+key);
            }
            n++;
        }
        if(n!=count) throw new InvalidOperationException("Row count mismatch");
    }
    public static void Main(string[] args) {
        var cs=Environment.GetEnvironmentVariable("QTOOLS_BENCH_CONNECTION");
        if(string.IsNullOrWhiteSpace(cs)) throw new InvalidOperationException("Set QTOOLS_BENCH_CONNECTION");
        int total=Arg(args,"--rows",10000000), batch=Arg(args,"--batch",100000), repeats=Arg(args,"--repeats",3);
        if(total<1 || batch<1 || batch>10000000 || repeats<1 || total>int.MaxValue-30) throw new ArgumentOutOfRangeException();
        using(var con=new SqlConnection(cs)) {
            con.Open(); var q=new ConnectDb(cs); q.Open();
            try {
                var methods=new (string Name,Func<string,IEnumerable> Run)[] {
                    ("Dapper.Typed",s=>con.Query<Row>(s,buffered:true,commandTimeout:300).AsList()),
                    ("Dapper.Dynamic",s=>con.Query(s,buffered:true,commandTimeout:300).AsList()),
                    ("QTools.GetTypedListOf",s=>q.GetTypedListOf<Row>(s)),
                    ("QTools.GetData",s=>q.GetData<Row>(s)),
                    ("QTools.GetGenericList",s=>q.GetGenericList(s))
                };
                using(var writer=new StreamWriter("benchmark.csv")) {
                    writer.WriteLine("method,repeat,rows,seconds,rows_per_second,managed_delta_bytes,status");
                    var active=new List<(string Name,Func<string,IEnumerable> Run)>();
                    foreach(var m in methods) {
                        try { Validate(m.Run(Sql(0,100)),0,100); active.Add(m); }
                        catch(Exception ex) { Console.Error.WriteLine(m.Name+": "+ex.Message); writer.WriteLine(m.Name+",0,0,0,0,0,FAILED_WARMUP"); }
                    }
                    for(int r=0;r<repeats;r++) for(int j=0;j<active.Count;j++) {
                        var m=active[(j+r)%active.Count]; double seconds=0; long mem=0; int done=0; string status="PASS";
                        try {
                            while(done<total) {
                                int count=Math.Min(batch,total-done); string sql=Sql(done,count);
                                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                                long before=GC.GetTotalMemory(false); var sw=Stopwatch.StartNew();
                                var rows=m.Run(sql); sw.Stop(); seconds+=sw.Elapsed.TotalSeconds;
                                mem+=GC.GetTotalMemory(false)-before; Validate(rows,done,count); done+=count;
                            }
                        } catch(Exception ex) {status="FAIL"; Console.Error.WriteLine(m.Name+": "+ex.Message);}
                        string line=FormattableString.Invariant($"{m.Name},{r+1},{done},{seconds:F6},{(seconds>0?done/seconds:0):F2},{mem},{status}");
                        writer.WriteLine(line); writer.Flush(); Console.WriteLine(line);
                    }
                }
            } finally {q.Close();q.Dispose();}
        }
    }
}
