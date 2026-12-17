using System;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
class Test {
 static void Main(){
 using(var s=new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))
 using(var b=new Bac()){
 s.Client.ReceiveTimeout=6000;
 var worker=Task.Run(()=>{
 for(int j=0;j<5;j++){
 IPEndPoint e=null;var q=s.Receive(ref e);
 var r=new List<byte>{129,10,0,0,1,0};
 if(j==0){if(q[6]!=16||q[7]!=8)throw new Exception();r.AddRange(new byte[]{16,0,196,2,0,0,7,34,5,196,145,3,33,1});}
 else{
 if(q[9]!=12||q[16]!=new byte[]{0,76,76,77,85}[j])throw new Exception();
 r.AddRange(new byte[]{48,q[8],12});r.AddRange(q.Skip(10));r.Add(62);
 if(j==1)r.AddRange(new byte[]{33,1});
 if(j==2)r.AddRange(new byte[]{196,0,0,0,9});
 if(j==3)r.AddRange(new byte[]{115,0,84,49});
 if(j==4)r.AddRange(new byte[]{68,65,204,0,0});
 r.Add(63);}
 r[3]=(byte)r.Count;s.Send(r.ToArray(),r.Count,e);
 }
 });
 var d=b.Search("127.0.0.1",((IPEndPoint)s.Client.LocalEndPoint).Port).Single();
 var a=b.Points(d,Console.WriteLine).Single();var val=b.Read(a,85);worker.Wait();
 Console.WriteLine(a+" = "+val);if(d.dev!=7||a.id!=9||a.name!="T1"||(double)val!=25.5)throw new Exception();
 }
 }
}
