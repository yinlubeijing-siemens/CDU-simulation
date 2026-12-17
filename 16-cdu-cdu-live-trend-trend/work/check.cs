using System;
using System.Net;
using System.Linq;
using System.Net.Sockets;
using System.Threading.Tasks;
class Check {
 static void Main(string[] args){
 var cards=Adapter.All();foreach(var c in cards)Console.WriteLine(c+" => "+c.cast);
 if(args.Length>0){
 var nic=cards.Single(a=>a.ip.ToString()=="10.0.0.206"&&a.cast.ToString()=="10.0.0.255");
 using(var b=new Bac()){var l=b.Search(nic.cast.ToString(),47808,nic);Console.WriteLine(b.log);}
 return;}
 using(var s=new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))
 using(var b=new Bac()){
 var port=((IPEndPoint)s.Client.LocalEndPoint).Port;s.Client.ReceiveTimeout=6500;
 var job=Task.Run(()=>{
 IPEndPoint e=null;var q=s.Receive(ref e);
 if(q[6]!=16||q[7]!=8)throw new Exception();
 byte[] ack={129,10,0,24,1,8,0,19,1,7,16,0,196,2,0,0,12,34,5,196,145,3,33,1};
 s.Send(ack,ack.Length,e);s.Send(ack,ack.Length,e);
 q=s.Receive(ref e);if(q[5]!=36||q[7]!=19||q[9]!=7||q[10]!=255||q[21]!=85)throw new Exception("route");
 byte[] rp={129,10,0,27,1,8,0,19,1,7,48,q[13],12,12,0,0,0,1,25,85,62,68,65,204,0,0,63};
 s.Send(rp,rp.Length,e);
 });
 var l=b.Search("127.0.0.1",port,new Adapter{ip=IPAddress.Loopback,cast=IPAddress.Broadcast});
 Console.WriteLine(b.log);var a=l.Single();a.id=1;var v=b.Read(a,85);job.Wait();Console.WriteLine(v);if(!object.Equals(v,25.5))throw new Exception();
 }}
}
