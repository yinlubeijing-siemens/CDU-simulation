using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;
partial class App{
 // Orthographic projection. Local axes follow the rack face, depth and height.
 struct View {
 public float x,y;
 public View(float x,float y){this.x=x;this.y=y;}
 public PointF P(float w,float d,float h){return new PointF(x+w+d*.46f,y+w*.065f-d*.56f-h);}
 public View Move(float w,float d,float h){var p=P(w,d,h);return new View(p.X,p.Y);}
 }
 static Color Shade(Color c,float m){return Color.FromArgb(Math.Min(255,(int)(c.R*m)),Math.Min(255,(int)(c.G*m)),Math.Min(255,(int)(c.B*m)));}
 void Face(Graphics g,Color c,params PointF[] pp){using(var br=new SolidBrush(c))g.FillPolygon(br,pp);}
 void Stroke(Graphics g,Color c,float w,params PointF[] pp){using(var pen=new Pen(c,w){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})g.DrawLines(pen,pp);}
 void Dot(Graphics g,Color c,PointF p,float radius){using(var b=new SolidBrush(c))g.FillEllipse(b,p.X-radius,p.Y-radius,2*radius,2*radius);}
 void Oval(Graphics g,Color c,PointF p,float r,float scale=.57f){using(var b=new SolidBrush(c))g.FillEllipse(b,p.X-r,p.Y-r*scale,2*r,2*r*scale);}
 void FacePlate(Graphics g,View a,float w,float h,Color c){Face(g,c,a.P(0,0,0),a.P(w,0,0),a.P(w,0,h),a.P(0,0,h));}
 void Block(Graphics g,View a,float w,float d,float h,Color c){
 Face(g,Shade(c,.56f),a.P(w,0,0),a.P(w,d,0),a.P(w,d,h),a.P(w,0,h));
 FacePlate(g,a,w,h,c);
 Face(g,Shade(c,1.32f),a.P(0,0,h),a.P(w,0,h),a.P(w,d,h),a.P(0,d,h));
 Stroke(g,Color.FromArgb(105,Color.White),.8f,a.P(0,0,h),a.P(w,0,h),a.P(w,d,h));
 }
 void Shadow(Graphics g,View a,float w,float d){
 for(int j=0;j<4;j++){float q=3*j+2;
 Face(g,Color.FromArgb(53,1,7,13),a.P(-q,-q,0),a.P(w+q,-q,0),a.P(w+q,d,0),a.P(0,d,0));}}
 void Grid(Graphics g,int x,int y,int w,int h){
 var state=g.Save();g.SetClip(new Rectangle(x,y,w,h));
 using(var brush=new LinearGradientBrush(new Rectangle(x,y,w,h),C(0x0c1b29),C(0x1e3548),80))g.FillRectangle(brush,x,y,w,h);
 Color line=C(0x294155);
 for(int i=-4;i<h/22+2;i++)Stroke(g,line,.65f,new PointF(x,y+i*24),new PointF(x+w,y+i*24+w*.065f));
 for(int i=-12;i<w/46+3;i++)Stroke(g,line,.65f,new PointF(x+i*46,y+h),new PointF(x+i*46+h*.46f/.56f,y));
 g.Restore(state);
 }
 void Tube(Graphics g,Color c,float width,bool run,params PointF[] path){
 if(!run)c=C(0x4c6272);
 Stroke(g,C(0x06111c),width+3,path);
 Stroke(g,Shade(c,.55f),width+1,path);Stroke(g,c,width-2,path);
 using(var pen=new Pen(Color.FromArgb(120,Color.White),1.3f))g.DrawLines(pen,path.Select(p=>new PointF(p.X,p.Y-width*.23f)).ToArray());
 if(run)using(var pen=new Pen(Color.FromArgb(235,Color.White),2){DashPattern=new float[]{3,12},DashOffset=-frame*1.3f,LineJoin=LineJoin.Round})g.DrawLines(pen,path);
 }
 void Join(Graphics g,PointF p,Color c){Dot(g,C(0x0a1b27),p,6);Dot(g,C(0xa2baca),p,5);Dot(g,c,p,3.5f);}
 void Fan(Graphics g,PointF p,float r,bool run){
 Oval(g,C(0x4b6475),p,r+2);Oval(g,bg,p,r);
 for(int j=0;j<8;j++){double a=j*Math.PI/4+(run?frame*.25:0);
 Stroke(g,C(0x647c8d),1.6f,p,new PointF(p.X+(float)Math.Cos(a)*r*.9f,p.Y+(float)Math.Sin(a)*r*.5f));}
 Oval(g,C(0xabbfce),p,r*.28f);}
 int Rows{get{return count>8?2:1;}}
 int Cols{get{return (count+Rows-1)/Rows;}}
 float CW{get{return Math.Min(Rows==2?83:103,664f/Cols-14);}}
 float CH{get{return Rows==2?128:164;}}
 float CD{get{return Rows==2?28:32;}}
 View Bank(int row){float x=Rows==1?22:row==0?30:23;return new View(x,(Rows==1?426:309+row*223)+x*.065f);}
 View Cabinet(int i){int row=i/Cols;float step=664f/Cols;return Bank(row).Move((i%Cols)*step+(step-CW)/2,0,0);}
 PointF[] Outline(View v,float w,float d,float h){
 return new[]{v.P(0,0,0),v.P(w,0,0),v.P(w,d,0),v.P(w,d,h),v.P(0,d,h),v.P(0,0,h),v.P(0,0,0)};}
 int Pick(Point p){
 for(int i=count-1;i>=0;i--)using(var shape=new GraphicsPath()){shape.AddPolygon(Outline(Cabinet(i),CW,CD,CH));if(shape.IsVisible(p))return i;}return -1;}
 void Rack(Graphics g,View v,float w,float d,float h,bool active){
 Shadow(g,v,w,d);Block(g,v,w,d,h,C(0x43576a));
 FacePlate(g,v.Move(3,0,4),w-6,h-8,C(0x081320));
 for(int j=0;j<2;j++)Fan(g,v.P(w*(.28f+.44f*j),d*.5f,h),w*.16f,active);
 int n=(int)((h-13)/10);
 for(int i=0;i<n;i++){
 float z=7+i*10;FacePlate(g,v.Move(6,0,z),w-12,8,C(0x2e485e));
 for(int k=0;k<6;k++)FacePlate(g,v.Move(9+k*4,0,z+1),2,6,bg);
 Dot(g,active&&i<n*load/full?mint:C(0x152333),v.P(w-10,0,z+4),1.6f);
 Dot(g,(active&&(frame/3+i)%5==0)?orange:C(0x172538),v.P(w-16,0,z+4),1.2f);
 }}
 void CabinetBody(Graphics g,int i){
 View v=Cabinet(i);float w=CW,d=CD,h=CH;bool big=Rows==1,sel=selected.SelectedIndex==i;
 Unit a=units[i];Color edge=sel?mint:C(0x708d9f);
 Block(g,v,w,d,h,a.flowing?C(0x678399):C(0x495962));
 for(int j=0;j<4;j++)Stroke(g,C(0x354d60),1.5f,v.P(w,6+j*5,h-9),v.P(w,6+j*5,h-26));
 Fan(g,v.P(w*.35f,d*.5f,h),Math.Min(15,w*.19f),a.flowing);
 for(int j=0;j<3;j++)Stroke(g,C(0x546e83),1.4f,v.P(w*.68f,10+j*4,h),v.P(w*.89f,10+j*4,h));
 FacePlate(g,v.Move(2,0,3),w-4,h-6,C(0x132839));
 FacePlate(g,v.Move(3,0,h-23),w-6,19,sel?C(0x11665f):C(0x29465c));
 if(sel)Stroke(g,edge,2,Outline(v,w,d,h));
 float x=v.x+5,y=v.y-h+5;
 T(g,"CDU "+(i+1).ToString("00"),x,y,fg,w<70?12:14,true);
 if(w>73)Dot(g,a.flowing?mint:mut,v.P(w-10,0,h-14),3);
 if(big){for(int j=0;j<6;j++)FacePlate(g,v.Move(8,0,h-31-5*j),w-16,2,a.flowing?Temp(ret+(a.t-ret)*j/5):mut);y+=38;}
 T(g,a.flowing?TempNum(a.t)+"°C":"停机",x,y+22,a.flowing?Temp(a.t):mut,w<70?12:14,true);
 T(g,a.flowing?FlowNum(a.q):"—",x,y+42,fg,13);
 T(g,"Δ "+Pressure(a.Delta(commonLoss)),x,y+60,mint,w<70?11:13,true);
 Stroke(g,C(0x365063),1,new PointF(x,y+80),new PointF(x+w-10,y+80));
 string pumps=PercentPair(a,true),valves=PercentPair(a,false);
 T(g,"P "+pumps,x-1,y+82,blue,pumps.Length>6?11:12,true);
 T(g,"V "+valves,x-1,y+100,orange,valves.Length>6?11:12,true);
 }
 string PercentPair(Unit a,bool pump){
 string[] result=new string[2];
 for(int j=0;j<2;j++){
 bool installed=pump?j<a.device[9]:a.device[10+j]>0;
 double value=pump?(a.Running(j)?a.Speed(j):0):a.Percent(j);
 result[j]=installed?value.ToString("0"):"–";
 }
 return result[0]+"/"+result[1];
 }
 PointF MainPort(float x,bool supply){return new PointF(x,(supply?363:327)+x*.065f);}
 PointF Tap(int i,bool supply){
 View v=Cabinet(i);return MainPort(v.x+CW*(supply?.75f:.25f)+(i>=Cols?7:0),supply);
 }
 void CommonLoop(Graphics g,Color hot,Color cool,bool flow){
 // Both banks share the same two straight headers. Only true tees get collars.
 for(int i=0;i<count;i++)Shadow(g,Cabinet(i),CW,CD);
 var rack=new View(744,473);
 for(int i=0;i<Cols;i++)CabinetBody(g,i);
 var retEnd=MainPort(751,false);var supEnd=MainPort(751,true);
 Tube(g,hot,11,flow,retEnd,Tap(0,false));
 Tube(g,cool,11,flow,Tap(0,true),supEnd);
 for(int i=0;i<count;i++){
 var a=units[i];View v=Cabinet(i);bool upper=i<Cols;
 PointF right=Tap(i,true),left=Tap(i,false);
 float z=upper?0:CH,depth=upper?0:CD;
 var from=v.P(.25f*CW,depth,z);var to=v.P(.75f*CW,depth,z);
 Tube(g,hot,7,a.flowing,left,from);
 Tube(g,Temp(a.t),7,a.flowing,to,right);
 }
 for(int i=0;i<Cols;i++){Join(g,Tap(i,false),flow?hot:mut);Join(g,Tap(i,true),flow?cool:mut);}
 for(int i=count-1;i>=Cols;i--)CabinetBody(g,i);
 Rack(g,rack.Move(1,44,0),55,42,180,flow);
 Rack(g,rack,55,42,180,flow);
 Join(g,MainPort(744,false),flow?hot:mut);Join(g,MainPort(744,true),flow?cool:mut);
 for(int i=0;i<2;i++){
 var c=MainPort(708,i==1);float sign=i==1?1:-1;
 Face(g,fg,new PointF(c.X+5*sign,c.Y),new PointF(c.X-4*sign,c.Y-4),new PointF(c.X-4*sign,c.Y+4));
 }
 }
 void Plant(Graphics g){
 g.SmoothingMode=SmoothingMode.AntiAlias;
 R(g,panel,0,105,854,575);Grid(g,0,153,854,455);
 T(g,"二次侧并联回路",16,116,fg,16,true);
 T(g,"←  回水  "+TempNum(ret)+" °C",224,118,Temp(ret));
 T(g,"供水  "+TempNum(sup)+" °C  →",415,118,Temp(sup));
 T(g,"IT  服务器   "+(100*load/full).ToString("0")+"%",683,117,mint,15,true);
 bool flow=total>0;Color hot=Temp(ret),cool=Temp(sup);
 if(Rows==2)CommonLoop(g,hot,cool,flow);
 else{
 View b=Bank(0);int first=0,last=count-1;
 float w=CW,d=CD,h=CH;
 View tail=Cabinet(first);PointF inlet=tail.P(w*.5f,d+28,h+1),outlet=tail.P(w*.5f,-40,0);
 View server=new View(725,b.y+44);
 PointF high=server.P(25,0,128),low=server.P(10,0,-22);
 bool rowRun=units.Skip(first).Take(last-first+1).Any(u=>u.flowing);
 for(int j=first;j<=last;j++)Shadow(g,Cabinet(j),w,d);
 Tube(g,hot,9,rowRun,high,new PointF(high.X,inlet.Y+(high.X-inlet.X)*.065f),inlet);
 for(int i=first;i<=last;i++){
 View v=Cabinet(i);var a=units[i];var source=v.P(w*.5f,d+28,h+1);
 Tube(g,hot,7,a.flowing,source,v.P(w*.5f,d-3,h+1));Join(g,source,a.flowing?hot:mut);
 }
 for(int i=last;i>=first;i--)CabinetBody(g,i);
 Tube(g,cool,9,rowRun,outlet,low,server.P(10,0,12));
 for(int i=first;i<=last;i++){
 View v=Cabinet(i);var a=units[i];PointF port=v.P(w*.5f,-40,0);
 Tube(g,Temp(a.t),7,a.flowing,v.P(w*.5f,0,0),port);Join(g,port,a.flowing?cool:mut);
 }
 Rack(g,server.Move(1,86,0),55,39,156,flow);
 Rack(g,server.Move(1,44,0),55,42,159,flow);
 Rack(g,server.Move(0,0,0),55,42,159,flow);
 }
 if(Rows==1){
 T(g,"服务器负载",25,521,mut);T(g,HeatNum(load)+" kW",24,547,fg,22,true);
 for(int i=0;i<50;i++)R(g,i<50*load/full?orange:C(0x395268),213+i*12,534,9,27);
 T(g,"一次侧入口  "+TempNum(room)+" °C       /       二次侧温差  "+((ret-sup)*(us?1.8:1)).ToString("0.0")+(us?" °F":" K"),209,572,mut,14);
 }
 T(g,!flow?"无循环流量，热量在系统内累积":ret>=99.99?"已达到 100°C 模型上限":ret>45?"回水超过 45°C": "运行中  "+units.Take(count).Count(a=>a.flowing)+" / "+count+" 台",20,612,!flow||ret>45?orange:mint,16,true);
 T(g,"机柜读数   °C   /   m³/h   /   ΔP kPa",503,613,mut,15);
 T(g,Lang("P  水泵 1 / 2 转速 (%)       V  一次调节阀 / 二次隔离阀开度 (%)       –  未安装","P  Pump 1 / 2 speed (%)      V  Primary / isolation valve (%)      –  Not installed"),20,646,fg,14);
 }

 void Can(Graphics g,PointF center,float r,float h,Color c){
 var top=new PointF(center.X,center.Y-h);
 Oval(g,Shade(c,.6f),center,r);
 using(var b=new LinearGradientBrush(new RectangleF(center.X-r,top.Y,2*r,h),Shade(c,.62f),Shade(c,.45f),0f)){
 b.InterpolationColors=new ColorBlend{Positions=new float[]{0,.26f,.52f,1},Colors=new[]{Shade(c,.55f),Shade(c,1.36f),c,Shade(c,.5f)}};
 g.FillRectangle(b,center.X-r,top.Y,2*r,h);}
 Oval(g,Shade(c,1.15f),top,r);
 }
 void Motor(Graphics g,View m,int j,Unit a){
 bool active=a.flowing&&a.Running(j);
 Color body=active?C(0x178f99):C(0x597183);
 Shadow(g,m.Move(-25,-22,0),50,44);
 Block(g,m.Move(-24,-20,0),48,40,5,C(0x506678));
 Can(g,m.P(0,0,6),22,13,body);
 Can(g,m.P(0,0,19),15,9,C(0xb3c6d0));
 Can(g,m.P(0,0,28),19,28,body);
 for(int t=-4;t<5;t++){float x=t*3.5f,y=(float)Math.Sqrt(19*19-x*x)*.57f;
 Stroke(g,Shade(body,.55f),1.6f,new PointF(m.x+x,m.y-53+y),new PointF(m.x+x,m.y-28+y));}
 Can(g,m.P(0,0,55),20,4,C(0x8ba1b2));Fan(g,m.P(0,0,59),14,active);
 T(g,"P"+(j+1),m.x-9,m.y-43,fg,13,true);
 
 }
 void Gate(Graphics g,View v,double pct,bool active){
 Color metal=C(0xc29858);
 Can(g,v.P(0,0,9),12,9,metal);Can(g,v.P(0,0,18),4,16,C(0x92a6b8));
 Block(g,v.Move(-13,-10,34),26,20,13,C(0x43596a));
 Dot(g,active&&pct>0?mint:orange,v.P(5,-10,41),2);
 Stroke(g,orange,3,v.P(-9,0,48),v.P((float)(pct*.18)-9,0,48));
 }
 void DrawUnit(Graphics g,bool large=false){
 var a=units[current];bool run=a.flowing;
 g.SmoothingMode=SmoothingMode.AntiAlias;
 g.Clear(panel);Grid(g,0,78,395,249);
 T(g,"二次侧水路",12,6,fg,16,true);T(g,run?"●  循环运行":"●  无流量",248,7,run?mint:orange,14);
 T(g,"回水",12,39,mut,14);T(g,run?TempNum(ret)+" °C":"—",78,34,orange,20,true);
 T(g,"供水",207,39,mut,14);T(g,run?TempNum(a.t)+" °C":"—",272,34,blue,20,true);
 var b=new View(13,297);Color steel=C(0x899fb0),hot=Temp(ret),coldColor=Temp(a.t);
 Shadow(g,b,270,205);Block(g,b.Move(0,0,-8),270,205,8,C(0x4c6476));
 for(int j=0;j<5;j++)Block(g,b.Move(0,j*47,0),270,6,4,C(0x60798c));
 Block(g,b.Move(3,0,0),5,205,4,steel);Block(g,b.Move(261,0,0),5,205,4,steel);
 // Filter inlet and the opposite, primary side of the plate stack.
 View rear=b.Move(0,167,0);
 Tube(g,hot,11,run,new PointF(14,rear.y-24),rear.P(51,0,24),rear.P(150,0,24));
 var filterV=rear.Move(50,0,0);
 Can(g,filterV.P(0,0,4),16,55,steel);
 for(int j=0;j<3;j++)Can(g,filterV.P(0,0,7+j*23),17,4,C(0x5e7482));
 Can(g,filterV.P(0,0,60),20,5,C(0xa3b5c5));
 for(int j=0;j<8;j++){double th=j*Math.PI/4;Dot(g,C(0x425970),new PointF(filterV.x+15*(float)Math.Cos(th),filterV.y-65+8*(float)Math.Sin(th)),1.7f);}
 Can(g,filterV.P(0,0,65),6,6,C(0x677b8d));
 T(g,"过滤器",filterV.x-26,91,fg,13,true);
 Tube(g,Temp(room),9,a.Enabled&&a.Valve(0)>0,new PointF(382,138),rear.P(236,0,67),rear.P(142,0,67));
 Tube(g,Temp(room+a.h/Math.Max(.001,a.u*a.Valve(0))),9,a.Enabled&&a.Valve(0)>0,rear.P(143,0,37),rear.P(262,0,37),new PointF(382,170));
 if(a.device[10]>0)Gate(g,rear.Move(226,0,53),a.Percent(0),a.Enabled);
 T(g,a.device[10]>0?"一次阀 "+a.Percent(0).ToString("0.#")+"%":"一次侧直通",287,79,mut,11);
 View hx=rear.Move(97,-25,2);Shadow(g,hx,63,50);
 Block(g,hx,7,50,79,C(0x276484));
 for(int j=0;j<12;j++)Block(g,hx.Move(8+j*4,-1,3),2.9f,50,72,j%2==0?C(0x8fa7bb):C(0x50677e));
 Block(g,hx.Move(56,0,0),8,50,79,C(0x39769e));
 for(int j=0;j<3;j++){Stroke(g,C(0xc6d3d7),2,hx.P(-2,0,9+j*30),hx.P(66,0,9+j*30));Dot(g,bg,hx.P(61,0,9+j*30),2);}
 T(g,"板式换热",199,85,fg,14,true);
 Tube(g,coldColor,10,run,hx.P(61,0,25),b.P(229,142,25),b.P(229,142,14),b.P(229,34,14));
 if(a.device[9]>0){
 Tube(g,coldColor,10,run,b.P(72,a.device[9]==2?105:69,14),b.P(72,27,14),b.P(-16,27,14));
 if(a.device[11]>0)Gate(g,b.Move(34,27,0),a.Percent(1),run);

 for(int j=0;j<a.device[9];j++){
 float depth=a.device[9]==1?69:j==0?105:34;
 View pumpV=b.Move(j==0?144:116,depth,0);
 bool active=run&&a.Running(j);
 Tube(g,coldColor,10,active,b.P(229,depth,14),b.P(72,depth,14));
 Join(g,b.P(229,depth,14),active?coldColor:mut);Join(g,b.P(72,depth,14),active?coldColor:mut);
 Motor(g,pumpV,j,a);
 }
 }else T(g,"未配置水泵",90,240,orange,15,true);
 R(g,C(0x0c1927),0,304,395,23);
 T(g,a.device[11]>0?"隔离阀 "+a.Percent(1).ToString("0.#")+"%":"供水",7,306,fg,12);
 T(g,"ΔP "+Pressure(a.Delta(commonLoss))+" kPa",271,306,mint,12,true);
 for(int j=0;j<a.device[9];j++)T(g,"P"+(j+1)+" "+a.Speed(j).ToString("0.#")+"%",111+j*79,306,a.Running(j)?mint:mut,12,true);
 T(g,FlowNum(a.q)+" m³/h",9,338,blue,14,true);T(g,HeatNum(a.h)+" kW",125,338,fg,14,true);T(g,"泵 "+PumpNum(a.Power)+PumpU(),276,338,mut,13);
 T(g,large?Lang("点击模型或按 Esc 返回","Click or press Esc to return"):Lang("点击模型放大","Click model to enlarge"),12,367,mut,12);
 }
 bool testZoom;
 void Enlarge(){
 using(var f=new Form{Text="FlowLab    /    CDU "+(current+1).ToString("00"),ClientSize=new Size(790,780),MinimumSize=new Size(410,430),StartPosition=FormStartPosition.CenterParent,BackColor=bg,KeyPreview=true})
 using(var t=new Timer{Interval=100}){
 var view=new Surface{Dock=DockStyle.Fill,Cursor=Cursors.Hand};f.Controls.Add(view);
 view.Paint+=(s,e)=>{float k=Math.Min(view.Width/395f,view.Height/390f);e.Graphics.TranslateTransform((view.Width-395*k)/2,(view.Height-390*k)/2);e.Graphics.ScaleTransform(k,k);DrawUnit(e.Graphics,true);};
 view.Click+=(s,e)=>f.Close();f.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)f.Close();};
 t.Tick+=(s,e)=>view.Invalidate();if(testZoom)f.Shown+=(s,e)=>f.BeginInvoke(new Action(()=>{using(var bmp=new Bitmap(view.Width,view.Height)){view.DrawToBitmap(bmp,view.ClientRectangle);bmp.Save("zoom.png");}f.Close();}));t.Start();f.ShowDialog(this);}
 }
}
