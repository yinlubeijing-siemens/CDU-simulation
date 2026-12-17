using System;
using System.Net;
using System.Net.Sockets;
using System.Linq;
using System.Threading.Tasks;
class WriteTest{
 static int Main(){
 try{
 using(var s=new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))
 using(var b=new Bac()){
 s.Client.ReceiveTimeout=3000;
 var a=new PointRef{ep=(IPEndPoint)s.Client.LocalEndPoint,id=(2u<<22)+1};
 var test=Task.Run(()=>{
 for(int n=0;n<5;n++){
 IPEndPoint from=null;var req=s.Receive(ref from);
 if(req[3]!=req.Length||req[16]!=85||req[9]!=(n==1?12:15))throw new Exception("request");
 if(n!=1){
 byte[] bytes=n==0?new byte[]{62,68,65,204,0,0,63,73,16}:n==2?new byte[]{62,0,63,73,16}:new byte[]{62,145,1,63,73,16};
 if(!req.Skip(17).SequenceEqual(bytes))throw new Exception(BitConverter.ToString(req));
 }
 byte[] ack=n==1?new byte[]{129,10,0,23,1,0,48,req[8],12,12,0,128,0,1,25,85,62,68,65,204,0,0,63}:new byte[]{129,10,0,9,1,0,(byte)(n==4?96:32),req[8],15};
 s.Send(ack,ack.Length,from);
 }
 });
 b.Write(a,25.5);if(b.Value(a,0)!=25.5)throw new Exception("readback");
 b.Write(a,null);a.id=(5u<<22)+4;b.Write(a,1);
 bool failed=false;try{b.Write(a,1);}catch(Exception ex){failed=ex.Message.Contains("Reject");}
 test.Wait();if(!failed)throw new Exception("reject");
 a.id=1;try{b.Write(a,2);throw new Exception("AI");}catch(InvalidOperationException){}
 Console.WriteLine("AV REAL, readback, NULL, BV ENUM, Reject, read-only guard PASS");
 }
 return 0;}catch(Exception ex){Console.WriteLine(ex);return 1;}
 }
}
