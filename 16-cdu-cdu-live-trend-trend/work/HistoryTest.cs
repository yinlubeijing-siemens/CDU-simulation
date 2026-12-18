using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Globalization;
using System.Text;
class HistoryTest{
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
 public static int Main(string[] args){
 try{
 var sw=Stopwatch.StartNew();
 using(var h=new History()){
 int end=History.Week*2+49031;string[] names={"counter","constant","missing","peak","BAC","temp"};
 for(int t=0;t<end;t++){
 h.Put(names[0],t);h.Put(names[1],123.25);
 h.Put(names[2],double.NaN);h.Put(names[3],t==end-12345?99:0);
 if(t==end-10)h.Remove(names[4]);h.Put(names[4],t%2);
 h.Put(names[5],30+5*Math.Sin(t*.0001));h.Next(true);
 if(h.Blocks>336||h.First!=Math.Max(0,t+1-History.Week))throw new Exception("capacity");
 }
 Check(h.Warning==null,"storage error "+h.Warning);
 Console.WriteLine("Ring after {0} samples: {1} to {2}, {3} sealed blocks",end,h.First,h.End-1,h.Blocks);
 using(var s=h.Take(names,0,h.End)){
 Check(s.End-s.Start==History.Week,"window");
 using(var w=new StreamWriter("week-test.csv",false,new UTF8Encoding(true),65536))s.Csv(w,names,new[]{1d,1,1,1,1,1},new double[6]);
 }
 int count=0,peaks=0;string last="";
 foreach(var line in File.ReadLines("week-test.csv").Skip(1)){
 var parts=line.Split(',');int t=int.Parse(parts[0]);
 Check(t==end-History.Week+count&&parts[1]==t+".000"&&parts[2]=="123.250"&&parts[3]=="","data mismatch "+line);
 if(parts[4]=="99.000")peaks++;
 Check((t>=end-10)==(parts[5]!=""),"remapping");
 last=line;count++;
 }
 Check(count==History.Week&&peaks==1,"csv");Console.WriteLine("CSV {0} rows, 1 peak, last row {1}",count,last);
 using(var old=h.Take(names,0,h.End)){
 h.Clear();Check(old.Parts[0].Read("constant")[0]==123.25,"snapshot during reset");}
 var keys=Enumerable.Range(0,2316).Select(i=>"ch"+i).ToArray();
 for(int i=0;i<History.Size*2;i++){foreach(string key in keys)h.Put(key,i);h.Next();}
 using(var s=h.Take(keys,0,h.End)){Check(s.Parts.Count==2&&s.Parts[1].Read(keys.Last()).Last()==3599,"full load");}
 Console.WriteLine("Full load: 2316 channels x 3600 samples, private MB {0}",Process.GetCurrentProcess().PrivateMemorySize64/1048576);
 h.Clear();
 if(args.Contains("--full")){
 long peak=0;
 int limit=History.Week+2*History.Size+17;
 for(int i=0;i<limit;i++){
 for(int j=0;j<keys.Length;j++)h.Put(keys[j],j%20==0?i:j);
 h.Next();
 if((i+1)%86400==0){
 var proc=Process.GetCurrentProcess();long mb=proc.PrivateMemorySize64/1048576;peak=Math.Max(peak,mb);
 Console.WriteLine("Day {0} | {1} blocks | {2} MB private | {3} handles",(i+1)/86400,h.Blocks,mb,proc.HandleCount);
 }
 }
 if(h.Warning!=null)throw new Exception(h.Warning);
 Check(h.Blocks==336,"bounded cache");
 using(var s=h.Take(new[]{keys[0],keys.Last()},0,h.End)){
 Check(s.Start==limit-History.Week&&s.End==limit,"retention");foreach(var b in s.Parts){Check(b.Read(keys[0])[0]==b.Start&&b.Read(keys.Last())[0]==2315,"channel integrity");}
 }
 Console.WriteLine("Full week + 1 hour PASS, "+(long)keys.Length*limit+" values, max day-end private MB "+peak);h.Clear();
 }
 string original=Environment.GetEnvironmentVariable("TMP"),temp=Environment.GetEnvironmentVariable("TEMP");
 try{string invalid=Path.Combine(Environment.CurrentDirectory,"week-test.csv","invalid");
 Environment.SetEnvironmentVariable("TEMP",invalid);Environment.SetEnvironmentVariable("TMP",invalid);
 for(int i=0;i<History.Size;i++){h.Put("test",i);h.Next(true);}
 Check(h.Warning!=null,"missing storage warning");}
 finally{Environment.SetEnvironmentVariable("TMP",original);Environment.SetEnvironmentVariable("TEMP",temp);}
 h.Put("test",42);h.Next();
 using(var snapshot=h.Take(new[]{"test"},0,h.End))Check(snapshot.Parts.Last().Read("test")[0]==42,"recovery");
 Console.WriteLine("Unavailable storage: warning and continued sampling PASS");
 }
 Console.WriteLine("PASS after "+sw.Elapsed);return 0;
 }catch(Exception ex){Console.WriteLine(ex);return 1;}
 }
}
