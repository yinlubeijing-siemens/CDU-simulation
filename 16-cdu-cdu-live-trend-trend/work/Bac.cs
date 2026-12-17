using System;
using System.Linq;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Collections.Generic;
using System.Diagnostics;
class Adapter {
 public IPAddress ip,cast; public string name; public bool gateway;
 public override string ToString(){return ip+"   "+name;}
 public static List<Adapter> All(){
 var list=new List<Adapter>();
 foreach(var n in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()){
 if(n.OperationalStatus!=System.Net.NetworkInformation.OperationalStatus.Up)continue;
 try{var p=n.GetIPProperties();
 foreach(var a in p.UnicastAddresses){
 if(a.Address.AddressFamily!=AddressFamily.InterNetwork||IPAddress.IsLoopback(a.Address)||a.IPv4Mask==null)continue;
 var v=a.Address.GetAddressBytes();var m=a.IPv4Mask.GetAddressBytes();
 for(int j=0;j<4;j++)v[j]=(byte)(v[j]|(255-m[j]));
 list.Add(new Adapter{ip=a.Address,cast=new IPAddress(v),name=n.Name,gateway=p.GatewayAddresses.Any(g=>g.Address.AddressFamily==AddressFamily.InterNetwork)});
 }}catch(System.Net.NetworkInformation.NetworkInformationException){}
 }
 return list.OrderByDescending(x=>x.gateway).ToList();
 }
}
class PointRef {
 public int demoIndex=-1;public double? demoValue;public IPAddress local;public byte[] route;
 public IPEndPoint ep; public uint id,dev; public string name;
 public override string ToString(){return ep==null?name:(id>>22==8?"设备 "+dev+"  "+ep+(route==null?"":"  网络 "+(route[0]*256+route[1])+" / "+BitConverter.ToString(route,3)):dev+" / "+new[]{"AI","AO","AV","BI","BO","BV","CAL","CMD","DEV"}[id>>22]+" "+(id&4194303)+"  "+name);}
}
partial class Bac:IDisposable {
 UdpClient sock; byte seq; public string log="";
 public Bac(){sock=new UdpClient(0);}
 public void Dispose(){sock.Close();}
 static uint Num(byte[] b,int p,int n){uint a=0;while(n-->0)a=a*256+b[p++];return a;}
 static int Header(byte[] b,ref IPEndPoint ep,out byte[] route){
 route=null;if(b.Length<8||b[0]!=129||Num(b,2,2)!=b.Length)return -1;
 int p=4;
 if(b[1]==4){if(b.Length<14)return -1;ep=new IPEndPoint(new IPAddress(b.Skip(4).Take(4).ToArray()),(int)Num(b,8,2));p+=6;}
 else if(b[1]!=10&&b[1]!=11)return -1;
 if(b[p++]!=1)return -1;int f=b[p++];if((f&128)!=0)return -1;
 if((f&32)!=0)p+=3+b[p+2];
 if((f&8)!=0){int n=3+b[p+2];if(n<=3||n>10||p+n>b.Length)return -1;route=b.Skip(p).Take(n).ToArray();p+=n;}
 if((f&32)!=0)p++;return p;
 }
 static UdpClient Bind(IPAddress local,int port,bool share){
 var u=new UdpClient(AddressFamily.InterNetwork);
 try{u.ExclusiveAddressUse=!share;if(share)u.Client.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.ReuseAddress,true);
 u.Client.Bind(new IPEndPoint(local,port));u.EnableBroadcast=true;return u;}catch{u.Close();throw;}
 }
 public List<PointRef> Search(string addr,int port,Adapter nic=null,bool exclusive=false){
 IPAddress ip;if(!IPAddress.TryParse(addr,out ip)||ip.AddressFamily!=AddressFamily.InterNetwork)throw new Exception("请输入 IPv4 地址");
 IPAddress local=nic==null?IPAddress.Any:nic.ip;
 bool cast=ip.Equals(IPAddress.Broadcast)||(nic!=null&&ip.Equals(nic.cast));
 if(cast&&nic!=null)ip=nic.cast;
 var list=new List<PointRef>();var sockets=new List<Socket>();var dest=new IPEndPoint(ip,port);
 UdpClient shared=null;int sent=0,frames=0;
 log="本机 "+local+"  →  "+dest+"   "+(exclusive?"独占":"共享");
 try{
 if(nic!=null||cast){
 sock.Close();sock=Bind(local,exclusive?port:0,false);
 if(!exclusive)try{shared=Bind(IPAddress.Any,port,true);sockets.Add(shared.Client);}
 catch(SocketException ex){log+="\r\n监听端口失败 "+ex.SocketErrorCode+"，只能接收单播回复。";}
 }
 sockets.Add(sock.Client);log+="\r\n发送端 "+sock.Client.LocalEndPoint+(shared==null?"":"，同时监听 UDP "+port);
 var sw=Stopwatch.StartNew();
 while(sw.ElapsedMilliseconds<5200){
 if(sent==0||(sent==1&&sw.ElapsedMilliseconds>=1550&&cast)){
 byte[] q=sent==0&&cast?new byte[]{129,11,0,12,1,32,255,255,0,255,16,8}:new byte[]{129,(byte)(cast?11:10),0,8,1,0,16,8};
 sock.Send(q,q.Length,dest);sent++;
 }
 var ready=new List<Socket>(sockets);Socket.Select(ready,null,null,120000);
 foreach(var socket in ready)try{
 IPEndPoint e=null;var b=(socket==sock.Client?sock:shared).Receive(ref e);
 byte[] route;int p=Header(b,ref e,out route);if(p<0||p+7>b.Length||b[p]!=16||b[p+1]!=0||b[p+2]!=196)continue;
 if(!cast&&!e.Address.Equals(ip))continue;
 frames++;uint id=Num(b,p+3,4);if(id>>22!=8||list.Any(a=>a.dev==(id&4194303)&&e.Equals(a.ep)&&Enumerable.SequenceEqual(a.route??new byte[0],route??new byte[0])))continue;
 list.Add(new PointRef{local=local,route=route,ep=e,id=id,dev=id&4194303,name=e.ToString()});
 }catch(SocketException ex){if(ex.SocketErrorCode!=SocketError.ConnectionReset)throw;}catch(IndexOutOfRangeException){}
 }
 log+="\r\nWho-Is × "+sent+"，收到 I-Am × "+frames+"，去重后 "+list.Count+" 台。";
 return list;
 }finally{if(shared!=null)shared.Close();}
 }
 public object Read(PointRef a,byte prop,int ix=-1){
 if(a.local!=null&&!a.local.Equals(((IPEndPoint)sock.Client.LocalEndPoint).Address)){sock.Close();sock=Bind(a.local,0,false);}
 uint i=a.id;var q=new List<byte>{129,10,0,0,1,4,0,5,++seq,12,12,(byte)(i>>24),(byte)(i>>16),(byte)(i>>8),(byte)i,25,prop};
 if(ix>=0){if(ix>255){q.Add(42);q.Add((byte)(ix>>8));}else q.Add(41);q.Add((byte)ix);}
 if(a.route!=null){q[5]|=32;q.InsertRange(6,a.route);q.Insert(6+a.route.Length,255);}
 q[3]=(byte)q.Count;sock.Send(q.ToArray(),q.Count,a.ep);sock.Client.ReceiveTimeout=600;
 var sw=Stopwatch.StartNew();
 while(sw.ElapsedMilliseconds<800)try{
 IPEndPoint e=null;var b=sock.Receive(ref e);if(!e.Equals(a.ep))continue;
 byte[] src;int p=Header(b,ref e,out src);if(p<0||!Enumerable.SequenceEqual(src??new byte[0],a.route??new byte[0])||b[p+1]!=seq)continue;
 if(b[p]!=48||b[p+2]!=12)return null;
 p+=3;if(b[p++]!=12||Num(b,p,4)!=i)continue;p+=4;
 if(b[p++]!=25||b[p++]!=prop)continue;
 if((b[p]&248)==40)p+=1+(b[p]&7);
 if(b[p++]!=62)return null;
 int tag=b[p]>>4,n=b[p++]&7;if(n==5)n=b[p++];
 if(n>253||p+n>=b.Length)return null;
 if(tag==7&&n>=1)return (b[p]==4?Encoding.BigEndianUnicode:Encoding.UTF8).GetString(b,p+1,n-1).TrimEnd('\0');
 if(tag==4&&n==4)return (double)BitConverter.ToSingle(b.Skip(p).Take(4).Reverse().ToArray(),0);
 if(tag==5&&n==8)return BitConverter.ToDouble(b.Skip(p).Take(8).Reverse().ToArray(),0);
 if((tag==12||tag==2||tag==9)&&n<=4)return Num(b,p,n);
 return null;
 }catch(SocketException){return null;}catch(IndexOutOfRangeException){}
 return null;
 }
 public List<PointRef> Points(PointRef d,Action<string> report){
 object count=Read(d,76,0);if(!(count is uint))throw new Exception("无法读取 Object_List，请检查设备响应");
 int n=(int)Math.Min((uint)count,1024u);var l=new List<PointRef>();int fails=0;
 for(int j=1;j<=n;j++){
 if(j%10==1)report("读取对象  "+j+" / "+count);
 var obj=Read(d,76,j);if(!(obj is uint)){if(++fails>=4)break;continue;}
 fails=0;uint id=(uint)obj;if(id>>22>5)continue;
 var a=new PointRef{dev=d.dev,ep=d.ep,id=id,local=d.local,route=d.route};a.name=Read(a,77) as string;l.Add(a);
 }
 return l;
 }
}
