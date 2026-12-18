using System;
using System.Net;
using System.Net.Sockets;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
partial class App{
 public void DirectionTestRun(IPEndPoint ep){
 Show();
 string cmd=Prefix(0)+"水泵 1  启停指令",outKey=Prefix(0)+"二次流量 1  m³/h";
 string speed=Prefix(0)+"水泵 1  频率指令 %",unit=Prefix(0)+"机组运行";
 maps[speed]=new PointRef{ep=ep,id=(2u<<22)+14};maps[unit]=new PointRef{ep=ep,id=(5u<<22)+13};
 maps[cmd]=new PointRef{ep=ep,id=(5u<<22)+9};
 maps[outKey]=new PointRef{ep=ep,id=(2u<<22)+5};
 syncing=true;
 double last=0;for(int i=0;i<4;i++){
 Poll();WaitCycle();
 if(!live.ContainsKey(outKey)||!live.ContainsKey(cmd)||live[cmd]!=1||!live.ContainsKey(speed)||!live.ContainsKey(unit)||((live[outKey]>0)!=(i>=2))||(i==3&&live[outKey]<=last))throw new Exception("bad simulation response");last=live[outKey];
 }
 StopSync();Close();
 }
}
class DirectionTest {
 [STAThread]public static int Main(){try{
 using(var s=new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))
 using(var app=new App()){
 s.Client.ReceiveTimeout=4500;
 var responder=Task.Run(()=>{
 for(int n=0;n<16;n++){
 IPEndPoint client=null;var q=s.Receive(ref client);bool read=n%4!=3;int cycle=n/4;
 uint id=((uint)q[11]<<24)|((uint)q[12]<<16)|((uint)q[13]<<8)|q[14];
 if(q[9]!=(read?12:15)||q[16]!=85||id!=new uint[]{(2u<<22)+14,(5u<<22)+13,(5u<<22)+9,(2u<<22)+5}[n%4])throw new Exception("wrong direction");
 Console.WriteLine(read?"Read "+(n%4==0?"AV ":"BV ")+(id&4194303):("Write AV 5 = "+BitConverter.ToSingle(q.Skip(19).Take(4).Reverse().ToArray(),0)));
 byte[] r=read?new byte[]{129,10,0,20,1,0,48,q[8],12,12,q[11],q[12],q[13],q[14],25,85,62,145,(byte)(n%4==1&&cycle==0?0:1),63}:new byte[]{129,10,0,9,1,0,32,q[8],15};
 if(n%4==0){r=r.Take(17).Concat(new byte[]{68}).Concat(BitConverter.GetBytes(new float[]{100,0,50,100}[cycle]).Reverse()).Concat(new byte[]{63}).ToArray();r[3]=(byte)r.Length;}
 s.Send(r,r.Length,client);
 }
 });
 app.DirectionTestRun((IPEndPoint)s.Client.LocalEndPoint);responder.Wait();
 if(s.Available>0)throw new Exception("extra traffic");Console.WriteLine("Direction test PASS");
 }return 0;}catch(Exception ex){Console.WriteLine(ex);return 1;}}
}
