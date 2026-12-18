using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Globalization;
using System.Text;

// Only the UI thread changes the ring. Workers use leased, immutable blocks.
sealed class History : IDisposable {
 public const int Week=604800, Size=1800;
 public long End {get;private set;} // exclusive
 public long First {get{return Math.Max(0,End-Week);}}
 public volatile string Warning;
 readonly Dictionary<string,long> birth=new Dictionary<string,long>();
 readonly Queue<Block> ring=new Queue<Block>();
 Block active=new Block(0);
 int workers;
 public int Blocks{get{return ring.Count;}}
 public void Remove(string key){birth.Remove(key);active.Data.Remove(key);}
 public void Clear(){while(ring.Count>0)ring.Dequeue().Release();active=new Block(0);birth.Clear();End=0;Warning=null;}
 public void Dispose(){Clear();}
 public void Put(string k,double value){
 float[] a;
 if(!active.Data.TryGetValue(k,out a)){
 if(!birth.ContainsKey(k))birth[k]=End;
 a=new float[Size];active.Data[k]=a;
 for(int j=0;j<End-active.Start;j++)a[j]=float.NaN;
 }
 a[(int)(End-active.Start)]=(float)value;
 }
 public void Next(bool synchronous=false){
 End++;
 while(ring.Count>0&&ring.Peek().Start+Size<=First)ring.Dequeue().Release();
 if(End-active.Start<Size)return;
 var b=active;active=new Block(End);
 if(!synchronous&&Interlocked.CompareExchange(ref workers,0,0)>=2){Warning="History backlog";return;}
 ring.Enqueue(b);b.Retain();
 Interlocked.Increment(ref workers);
 Action save=()=>{try{b.Save();}catch(Exception ex){Warning=ex.Message;b.Failed();}
 finally{b.Release();Interlocked.Decrement(ref workers);}};
 if(synchronous)save();else Task.Run(save);
 }
 public sealed class Block {
 public readonly long Start;
 public Dictionary<string,float[]> Data=new Dictionary<string,float[]>();
 readonly object gate=new object();
 Dictionary<string,int> offsets;
 FileStream file;
 int leases=1;
 public Block(long start){Start=start;}
 public void Retain(){Interlocked.Increment(ref leases);}
 public void Release(){if(Interlocked.Decrement(ref leases)==0&&file!=null){try{file.Dispose();}catch(IOException){}}}
 public void Failed(){lock(gate){Data=null;}}
 public void Save(){
 // Single file per sealed time block. Encode constant channels as one value.
 string path=Path.Combine(Path.GetTempPath(),"FlowLab-"+Guid.NewGuid().ToString("N")+".tmp");
 var root=Path.GetPathRoot(path);
 if(root.Length>=2&&root[1]==':'&&new DriveInfo(root).AvailableFreeSpace<268435456L+Data.Count*Size*4L)throw new IOException("Low temporary disk space");
 var index=new Dictionary<string,int>(Data.Count);
 var temp=new FileStream(path,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,65536,FileOptions.DeleteOnClose);
 try{
 byte[] bytes=new byte[Size*4];
 foreach(var item in Data){
 var a=item.Value;int j=1;
 while(j<Size&&a[j].Equals(a[0]))j++;
 int length=j==Size?4:bytes.Length;
 int pos=(int)temp.Position;
 index.Add(item.Key,j==Size?~pos:pos);
 Buffer.BlockCopy(a,0,bytes,0,length);temp.Write(bytes,0,length);
 }
 temp.Flush();
 lock(gate){offsets=index;file=temp;Data=null;temp=null;}
 }finally{if(temp!=null)temp.Dispose();}
 }
 public float[] Read(string key){
 lock(gate){
 float[] data;
 if(Data!=null)return Data.TryGetValue(key,out data)?data:null;
 int off;if(file==null||!offsets.TryGetValue(key,out off))return null;
 int length=off<0?4:Size*4;byte[] raw=new byte[length];
 file.Position=off<0?~off:off;
 for(int n=0;n<length;){int got=file.Read(raw,n,length-n);if(got==0)throw new EndOfStreamException();n+=got;}
 data=new float[Size];Buffer.BlockCopy(raw,0,data,0,length);
 if(off<0)for(int j=1;j<Size;j++)data[j]=data[0];
 return data;
 }}
 }
 public sealed class Snapshot:IDisposable{
 public long Start,End;public string[] Keys;public long[] Birth;
 public List<Block> Parts=new List<Block>();
 public void Dispose(){foreach(var b in Parts)b.Release();Parts.Clear();}
 public void Csv(TextWriter w,string[] names,double[] factor,double[] shift){
 w.WriteLine("sec,"+string.Join(",",names));
 int n=Keys.Length;
 var sb=new StringBuilder(240);
 long cursor=Start;
 foreach(var b in Parts){
 var sets=Keys.Select(b.Read).ToArray();long until=Math.Min(b.Start+Size,End);
 for(;cursor<until;cursor++){
 sb.Clear();sb.Append(cursor);
 for(int j=0;j<n;j++){
 sb.Append(',');var a=sets[j];
 if(a==null||cursor<b.Start||cursor<Birth[j])continue;
 float x=a[(int)(cursor-b.Start)];
 if(!float.IsNaN(x))sb.Append((x*factor[j]+shift[j]).ToString("0.000",CultureInfo.InvariantCulture));
 }
 w.WriteLine(sb.ToString());
 }
 }
 for(;cursor<End;cursor++)w.WriteLine(cursor+new string(',',n));
 }
 }
 public Snapshot Take(string[] keys,long start,long end){
 var s=new Snapshot{Start=Math.Max(First,start),End=Math.Min(End,end),Keys=keys,Birth=keys.Select(k=>birth.ContainsKey(k)?birth[k]:long.MaxValue).ToArray()};
 foreach(var b in ring)if(b.Start<s.End&&b.Start+Size>s.Start){b.Retain();s.Parts.Add(b);}
 if(active.Start<s.End&&s.End>s.Start){
 var clone=new Block(active.Start);
 foreach(var k in keys){float[] a;if(active.Data.TryGetValue(k,out a))clone.Data[k]=(float[])a.Clone();}
 s.Parts.Add(clone);}
 return s;
 }
}
