using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using System.Globalization;
class Surface:Panel{public Surface(){DoubleBuffered=true;ResizeRedraw=true;}}
partial class Unit{
 public double d=100,p=3,u=110,f=25,q,h,t=25;
 public bool on=true;

 public double PipeK{get{return 30*Math.Pow(100/d,5);}}
 public double Flow(double common){
 double lo=0,hi=400,v=Valve(1),power=Power*.7*3600;
 if(power==0||v<=0)return 0;
 double k=(PipeK+f+10*(1/Math.Max(.000001,v*v)-1))/1600;
 for(int j=0;j<36;j++){double x=(lo+hi)/2;if(x*(common+k*x*x)>power)hi=x;else lo=x;}
 return lo;
 }
 public void Calc(double r,double cold,double common){
 q=Flow(common);double c=1.163*q;
 t=flowing?cold+(r-cold)*Math.Exp(-u*Valve(0)/c):r;h=c*(r-t);
 }
}
partial class App:Form{
 Unit[] units=Enumerable.Range(0,16).Select(i=>new Unit()).ToArray();
 int count=4,page,frame,sec;
 double ret=32,sup=25,total,heat,load,room=22;
 bool paused,busy,polling,editing;
 string[] keys={"供水温度","回水温度","支路流量","换热量","泵功率","过滤压降"};
 string[] dims={"°C","°C","m³/h","kW","kW","kPa"};
 string[] sys={"总供水温度","总回水温度","总流量","总换热量","IT 热负荷","总供回水压差"};
 Dictionary<string,double> vals=new Dictionary<string,double>();
 Dictionary<string,List<double>> hist=new Dictionary<string,List<double>>();
 Dictionary<string,PointRef> maps=new Dictionary<string,PointRef>();
 Dictionary<string,double> live=new Dictionary<string,double>();
 List<string> lines=new List<string>();
 Color bg=C(0x09131f),panel=C(0x112233),fg=C(0xe4eef7),mut=C(0x96aec4),mint=C(0x42e2bd),blue=C(0x49bcff),orange=C(0xff9964);
 static Color C(int v){return Color.FromArgb(255,Color.FromArgb(v));}
 Panel[] pages=new Panel[3]; Button[] tabs=new Button[3];
 Surface graph,trend;
 double headerS=300,commonLoss;
 NumericUpDown mainS,num,rating,cold,diam,pump,ua,filter,port;
 ComboBox selected,devices;Button choose;
 ListBox points,remote,targets;
 Label selectedDP,status,percent,link;
 TextBox ip;
 CheckBox enabled;
 TrackBar slider;
 Button pause,scan,read;
 Font F(float size,bool bold=false){return new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
 T Put<T>(Control parent,T c,int x,int y,int w,int h,string s="")where T:Control{
 c.SetBounds(x,y,w,h);c.Text=s;c.ForeColor=fg;c.BackColor=panel;c.Font=Font;parent.Controls.Add(c);Track(c);return c;}
 Label L(Control p,int x,int y,int w,string text){var l=Put(p,new Label{TextAlign=ContentAlignment.MiddleLeft},x,y,w,28,text);l.ForeColor=mut;return l;}
 Button B(Control p,int x,int y,int w,string s,Action run){
 var b=Put(p,new Button{FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand},x,y,w,36,s);b.FlatAppearance.BorderSize=0;b.BackColor=C(0x20405a);b.Click+=(o,e)=>run();return b;}
 NumericUpDown N(Control p,int x,int y,string name,int min,int max,int v,int digits=0){
 L(p,x,y,155,name);return Put(p,new NumericUpDown{Minimum=min,Maximum=max,Value=v,DecimalPlaces=digits,Increment=digits==0?1:0.1m,BorderStyle=BorderStyle.FixedSingle},x+155,y+2,96,28,v.ToString());}
 ComboBox Combo(Control p,int x,int y,int w){var box=Put(p,new ComboBox{DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=24,DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat},x,y,w,32);box.DrawItem+=(o,e)=>{int i=e.Index<0?box.SelectedIndex:e.Index;using(var b=new SolidBrush((e.State&DrawItemState.Selected)!=0?C(0x20536a):panel))e.Graphics.FillRectangle(b,e.Bounds);if(i>=0&&i<box.Items.Count)TextRenderer.DrawText(e.Graphics,box.Items[i].ToString(),Font,e.Bounds,fg,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);};return box;}
 ListBox List(Control p,int x,int y,int w,int h){
 var a=Put(p,new ListBox{BorderStyle=BorderStyle.None,IntegralHeight=false,HorizontalScrollbar=true,ItemHeight=26,DrawMode=DrawMode.OwnerDrawFixed},x,y,w,h);
 a.DrawItem+=(o,e)=>{if(e.Index<0)return;using(var br=new SolidBrush((e.State&DrawItemState.Selected)!=0?C(0x20536a):panel))e.Graphics.FillRectangle(br,e.Bounds);
 string s=a.Items[e.Index].ToString();using(var br=new SolidBrush(s.Contains("→")?orange:s.Contains("←")?mint:fg))e.Graphics.DrawString(ListLabel(a,s,e.Index),Font,br,e.Bounds.X+8,e.Bounds.Y+3);};
 return a;}
 string ListLabel(ListBox box,string s,int index){
 if(box==remote&&((PointRef)box.Items[index]).ep!=null)return s;
 if(box==targets&&index<all.Count&&maps.ContainsKey(all[index])&&maps[all[index]].ep!=null)return U(all[index])+Arrow(all[index])+maps[all[index]];
 return U(s);
 }
 void Drag(ListBox a,Func<int,string> get){
 Point start=Point.Empty;int idx=-1;
 a.MouseDown+=(o,e)=>{start=e.Location;idx=a.IndexFromPoint(start);};
 a.MouseMove+=(o,e)=>{if(e.Button==MouseButtons.Left&&idx>=0&&idx<a.Items.Count&&Math.Abs(e.X-start.X)+Math.Abs(e.Y-start.Y)>6){string k=get(idx);idx=-1;a.DoDragDrop(k,DragDropEffects.Copy);}};}
 string Key(int i,int j){return "CDU "+(i+1).ToString("00")+"   "+keys[j]+"  "+dims[j];}
 string S(int i){return sys[i]+"  "+(i==4?"kW":dims[i]);}
 List<string> all=new List<string>();
 void ChangeCount(){
 StopSync();count=(int)num.Value;var before=all.ToArray();int old=selected.SelectedIndex;selected.Items.Clear();all.Clear();
 for(int j=0;j<sys.Length;j++)all.Add(S(j));
 for(int i=0;i<count;i++){selected.Items.Add("CDU "+(i+1).ToString("00"));all.AddRange(Signals(i,units[i].device).Keys);}
 foreach(var k in before.Except(all)){hist.Remove(k);hist.Remove(Ext(k));vals.Remove(k);}
 selected.SelectedIndex=Math.Max(0,Math.Min(count-1,old));
 foreach(var k in maps.Keys.Where(k=>!all.Contains(k)).ToList()){maps.Remove(k);live.Remove(k);}
 lines.RemoveAll(k=>!all.Contains(k)&&!maps.ContainsKey(k.StartsWith("BAC  ")?k.Substring(5):k));
 RefreshLists();
 }
 string Ext(string k){return "BAC  "+k;}
 void RefreshLists(){
 targets.BeginUpdate();points.BeginUpdate();int top=targets.TopIndex;targets.Items.Clear();points.Items.Clear();
 foreach(string k in all){points.Items.Add(k);targets.Items.Add(k+(maps.ContainsKey(k)?Arrow(k)+maps[k]:Command(k)?"   [R] ←":"   [W] →"));if(maps.ContainsKey(k))points.Items.Add(Ext(k));}
 targets.EndUpdate();points.EndUpdate();points.HorizontalExtent=425;targets.TopIndex=Math.Max(0,Math.Min(top,targets.Items.Count-1));targets.HorizontalExtent=900;remote.HorizontalExtent=650;ModeButtons();
 link.Text="已配对  "+maps.Count+"   ·   选中右侧行查看读数";
 }
 void SelectUnit(){
 int i=selected.SelectedIndex;if(i<0)return;choose.Text="CDU "+(i+1).ToString("00")+"   ▾";editing=true;Unit a=units[i];SetBranch(a);enabled.AutoCheck=!a.commands[6].HasValue;enabled.Checked=a.Enabled;editing=false;UpdateDP();}
 void Apply(Unit a){a.d=Input(diam);a.p=Input(pump);a.u=Input(ua);a.f=Input(filter);if(enabled.AutoCheck)a.on=enabled.Checked;}
 void Step(double dt){
 room=inlet;load=full*slider.Value/100;
 ApplyCommands();
 total=heat=0;double power=0;
 double kMain=16*Math.Pow(300/headerS,5)/(400*400);
 double lo=0,hi=count*400;
 for(int j=0;j<30;j++){
 double flow=(lo+hi)*.5,loss=kMain*flow*flow,sum=0;
 for(int i=0;i<count;i++)sum+=units[i].Flow(loss);
 if(sum>flow)lo=flow;else hi=flow;
 }
 commonLoss=kMain*lo*lo;
 for(int i=0;i<count;i++){
 var a=units[i];a.Calc(ret,room,commonLoss);total+=a.q;heat+=a.h;power+=a.Power;
 foreach(var kv in Signals(i,a.device))vals[kv.Key]=kv.Value;}
 sup=total>0?ret-heat/(1.163*total):ret;
 double[] sums={sup,ret,total,heat,load,commonLoss};for(int j=0;j<sys.Length;j++)vals[S(j)]=sums[j];
 UpdateDP();ret=Math.Min(100,ret+dt*(load+power-heat)/20900);
 }
 void Sample(){
 foreach(string k in all.Concat(maps.Keys.Select(Ext))){
 if(!hist.ContainsKey(k))hist[k]=new List<double>();var h=hist[k];
 h.Add(k.StartsWith("BAC  ")?(live.ContainsKey(k.Substring(5))?live[k.Substring(5)]:double.NaN):vals[k]);if(h.Count>300)h.RemoveAt(0);}
 sec++;
 }
 void AddLine(string k){if(lines.Contains(k))return;if(lines.Count>=6){MessageBox.Show(english?"Remove a series first (maximum 6).":"最多同时显示 6 条曲线，请先移除一条。");return;}lines.Add(k);trend.Invalidate();}
 public App(){
 Text="FlowLab   |   数据中心液冷仿真";Font=F(15);BackColor=bg;ClientSize=new Size(1200,764);StartPosition=FormStartPosition.CenterScreen;AutoScroll=true;
 var root=Put(this,new Panel(),0,0,1200,764);root.BackColor=bg;
 var brand=L(root,20,14,124,"FLOWLAB");brand.Font=F(21,true);brand.ForeColor=mint;brand.BackColor=bg;
 for(int i=0;i<3;i++){int n=i;pages[i]=Put(root,new Panel(),20,64,1160,680);pages[i].BackColor=bg;
 tabs[i]=B(root,148+i*122,11,117,new[]{"系统总览","Live Trend","BACnet 配对"}[i],()=>ShowPage(n));}
 B(root,514,11,118,"CDU 详情",()=>{if(page!=3)OpenDetail(selected.SelectedIndex);});DetailUI(root);language=B(root,643,11,87,"English",()=>Toggle(true));scale=B(root,736,11,121,"公制 → 英制",()=>Toggle(false));status=L(root,872,14,185,"");status.BackColor=bg;
 pause=B(root,1060,11,117,"暂停仿真",()=>{paused=!paused;if(paused)StopSync();ModeButtons();pause.Text=paused?"继续仿真":"暂停仿真";});
 var m=pages[0];graph=Put(m,new Surface(),0,0,854,680);graph.BackColor=bg;graph.Paint+=(o,e)=>Draw(e.Graphics);
 var side=Put(m,new Panel(),872,0,288,680);
 L(side,18,13,160,"服务器负载").ForeColor=mint;percent=L(side,177,13,98,"60 %");percent.ForeColor=orange;
 slider=Put(side,new TrackBar{Maximum=100,TickFrequency=10,Value=60},13,48,260,45);
 slider.ValueChanged+=(o,e)=>percent.Text=slider.Value+" %";
 rating=N(side,18,99,"满载功率  kW",1,50000,3000);
 cold=N(side,18,136,"一次侧入口  °C",5,45,22,1);
 cold.ValueChanged+=(o,e)=>{if(!editing)inlet=Input(cold);};rating.ValueChanged+=(o,e)=>{if(!editing)full=Input(rating);};
 num=N(side,18,173,"并联台数",1,16,4);
 mainS=N(side,18,211,"总管管径  mm",50,1600,300);
 mainS.ValueChanged+=(o,e)=>{if(!editing)headerS=Input(mainS);};
 L(side,18,257,260,"支路参数    /    点击机柜看详情").ForeColor=mint;
 selected=Combo(side,18,278,145);selected.Visible=false;choose=B(side,18,294,145,"CDU 01  ▾",()=>{var menu=new ContextMenuStrip();for(int j=0;j<count;j++){int n=j;menu.Items.Add(selected.Items[j].ToString(),null,(o,e)=>selected.SelectedIndex=n);}menu.Show(choose,0,choose.Height);});enabled=Put(side,new CheckBox(),182,296,95,30,"运行");
 diam=N(side,18,342,"支管管径  mm",25,400,100);
 pump=N(side,18,382,"单泵功率  kW",1,100,3,1);
 ua=N(side,18,422,"换热 UA  kW/K",1,2000,110);
 filter=N(side,18,462,"过滤器 Δp  kPa",0,500,25,1);
 L(side,18,496,260,"压降基准流量为 40 m³/h");
 selectedDP=L(side,18,531,259,"");selectedDP.ForeColor=mint;
 B(side,18,575,250,"将参数和启停应用到全部机组",()=>{for(int i=0;i<count;i++)Apply(units[i]);});
 B(side,18,625,250,"重置水温与趋势历史",()=>{ret=32;hist.Clear();sec=0;Step(0);Sample();});
 selected.SelectedIndexChanged+=(o,e)=>SelectUnit();
 EventHandler change=(o,e)=>{if(!editing&&selected.SelectedIndex>=0)Apply(units[selected.SelectedIndex]);};
 foreach(var x in new[]{diam,pump,ua,filter})x.ValueChanged+=change;enabled.CheckedChanged+=change;
 graph.Cursor=Cursors.Hand;graph.MouseDown+=(o,e)=>{for(int i=0;i<count;i++)if(Box(i).Contains(e.Location))OpenDetail(i);};
 TrendUI();BacUI();num.ValueChanged+=(o,e)=>ChangeCount();ChangeCount();ShowPage(0);Step(0);Sample();lines.Add(S(0));lines.Add(S(1));
 var timer=new Timer{Interval=100};timer.Tick+=(o,e)=>{
 if(!paused){Step(.1);if(++frame%10==0)Sample();}else Step(0);
 if(page==3){diagram.Invalidate();if(frame%4==0||paused)detailList.Invalidate();}if(page==0)graph.Invalidate();if(page==1)trend.Invalidate();
 status.Text=(syncing?"⇧ ":"")+(paused?"已暂停":"仿真运行")+"   "+TimeSpan.FromSeconds(sec-1).ToString(@"hh\:mm\:ss");status.ForeColor=paused?orange:mint;
 };timer.Start();
 var poll=new Timer{Interval=2000};poll.Tick+=(o,e)=>Poll();poll.Start();
 }
 void UpdateDP(){int n=selected.SelectedIndex;if(n>=0)selectedDP.Text="CDU "+(n+1).ToString("00")+"   ΔP    "+Pressure(units[n].Delta(commonLoss))+" kPa";}
 void ShowPage(int n){if(n==0)UpdateDP();if(n!=3&&!LeaveDetail())return;details.Visible=n==3;page=n;for(int i=0;i<3;i++){pages[i].Visible=n==i;tabs[i].BackColor=n==i?C(0x11665f):panel;}}

 void R(Graphics g,Color c,float x,float y,float w,float h){using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
 void T(Graphics g,string s,float x,float y,Color c,int size=15,bool bold=false){using(var b=new SolidBrush(c))using(var f=F(size,bold))g.DrawString(U(s),f,b,x,y);}
 void Pipe(Graphics g,int x,int y,int u,int v,Color c,bool active=true){
 using(var pen=new Pen(active?c:C(0x405265),6)){g.DrawLine(pen,x,y,u,v);if(active){pen.Width=2;pen.Color=Color.White;pen.DashPattern=new float[]{4,14};pen.DashOffset=-frame*1.4f;g.DrawLine(pen,x,y,u,v);}}}
 Color Temp(double t){double a=Math.Max(0,Math.Min(1,(t-22)/12));return Color.FromArgb((int)(45+210*a),(int)(186-93*a),(int)(255-180*a));}
 Rectangle Box(int i){int n=Math.Min(count,8),w=636/n;return new Rectangle(22+i%n*w+(w-Math.Min(116,w-9))/2,190+i/8*210,Math.Min(116,w-9),122);}
 string Pressure(double v){return (us?v*psi:v).ToString(us?"0.00":"0.0");}
 void Draw(Graphics g){
 string[] head={"IT 热负荷  kW","供水  °C","回水  °C","总流量  m³/h","换热量  kW","总压差  kPa"};
 double[] data={load,sup,ret,total,heat,commonLoss};
 for(int i=0;i<head.Length;i++){int x=i*143;R(g,panel,x,0,138,90);T(g,head[i],x+9,11,mut,13);string number=i==1||i==2?TempNum(data[i]):i==3?FlowNum(data[i]):i==5?Pressure(data[i]):HeatNum(data[i]);T(g,number,x+10,35,i==1?Temp(sup):i==2?Temp(ret):i==5?mint:fg,number.Length>7?19:25,true);}
 R(g,panel,0,105,854,575);T(g,"二次侧并联回路",18,116,fg,17,true);
 T(g,"←  回水  "+TempNum(ret)+" °C",240,118,Temp(ret));T(g,"供水  "+TempNum(sup)+" °C  →",435,118,Temp(sup));
 bool run=total>0;Color hot=Temp(ret),cool=Temp(sup);
 int rows=count>8?2:1;
 for(int row=0;row<rows;row++){
 int y=166+210*row;
 Pipe(g,674,y,47,y,hot,run);Pipe(g,47,y+171,700,y+171,cool,run);
 }
 Pipe(g,749,166,674,166,hot,run);if(rows==2){Pipe(g,674,166,674,376,hot,run);Pipe(g,700,337,700,547,cool,run);R(g,panel,668,331,12,12);Pipe(g,665,337,683,337,cool,run);}
 Pipe(g,700,rows==2?547:337,749,rows==2?547:337,cool,run);
 for(int i=0;i<count;i++){
 Unit a=units[i];Rectangle b=Box(i);int x=b.X,y=b.Y,w=b.Width;
 Pipe(g,x+w/2,y-24,x+w/2,y,hot,a.flowing);Pipe(g,x+w/2,y+122,x+w/2,y+147,Temp(a.t),a.flowing);
 R(g,i==selected.SelectedIndex?mint:C(0x456078),x,y,w,122);R(g,C(0x162e42),x+2,y+2,w-4,118);
 T(g,"CDU "+(i+1).ToString("00"),x+5,y+6,fg,13,true);
 for(int j=0;j<4;j++)R(g,a.flowing?Temp(ret+(a.t-ret)*j/3):mut,x+8,y+29+j*5,w-16,3);
 T(g,a.flowing?TempNum(a.t)+"°C":"停机",x+5,y+49,a.flowing?Temp(a.t):mut,14,true);
 T(g,a.flowing?FlowNum(a.q):"—",x+5,y+72,fg,14);
 T(g,"Δ "+Pressure(a.Delta(commonLoss)),x+4,y+95,mint,12,true);
 }
 int end=rows==2?570:365;
 R(g,C(0x486078),745,148,91,end-148);R(g,bg,748,151,85,end-154);
 for(int y=157;y<end-24;y+=22){R(g,C(0x21394c),753,y,75,18);for(int j=0;j<8;j++)R(g,bg,757+6*j,y+4,3,10);R(g,(frame/3+y)%5==0?fg:mint,816,y+6,6,5);}
 T(g,"IT  服务器",751,end+5,fg,15,true);
 if(rows==1){
 T(g,"服务器负载",26,406,mut);T(g,HeatNum(load)+" kW",26,434,fg,26,true);
 for(int i=0;i<50;i++)R(g,i<50*load/full?orange:C(0x284157),26+i*15,490,11,41);
 T(g,"一次侧入口  "+TempNum(room)+" °C       /       二次侧温差  "+((ret-sup)*(us?1.8:1)).ToString("0.0")+(us?" °F":" K"),25,555,mut);}
 R(g,C(0x263e51),20,611,814,1);
 T(g,!run?"无循环流量，热量在系统内累积":ret>=99.99?"已达到 100°C 模型上限":ret>45?"回水超过 45°C": "运行中  "+units.Take(count).Count(a=>a.flowing)+" / "+count+" 台",20,631,!run||ret>45?orange:mint,16,true);
 T(g,"机柜读数   °C   /   m³/h   /   ΔP kPa",503,632,mut,15);
 }
 void TrendUI(){
 var p=pages[1];L(p,0,0,280,"  数据点  /  拖入图表或双击").ForeColor=mint;
 points=List(p,0,37,280,642);Drag(points,i=>points.Items[i].ToString());points.DoubleClick+=(o,e)=>{if(points.SelectedItem!=null)AddLine(points.SelectedItem.ToString());};
 L(p,300,0,530,"  最近 300 仿真秒   ·   各曲线独立纵轴   ·   点击 × 移除");
 B(p,843,0,144,"导出 CSV",Export);B(p,997,0,163,"清空曲线",()=>lines.Clear());
 trend=Put(p,new Surface{AllowDrop=true},300,46,860,634);
 trend.DragEnter+=(o,e)=>e.Effect=e.Data.GetDataPresent(typeof(string))?DragDropEffects.Copy:DragDropEffects.None;
 trend.DragDrop+=(o,e)=>{var k=(string)e.Data.GetData(typeof(string));if(points.Items.Contains(k))AddLine(k);};
 trend.MouseDown+=(o,e)=>{if(lines.Count>0&&e.X>815){int i=e.Y/(600/lines.Count);if(i<lines.Count)lines.RemoveAt(i);}};
 trend.Paint+=(o,e)=>{
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
 if(lines.Count==0){T(g,"从左侧拖入数据点",318,277,mut,22);return;}
 int h=600/lines.Count;
 for(int i=0;i<lines.Count;i++){
 string k=lines[i];int y=i*h;Color c=new[]{blue,orange,mint,Color.Plum,Color.Gold,Color.LightPink}[i];
 T(g,k,14,y+6,c,15,true);T(g,"×",825,y+1,mut,22);
 if(!hist.ContainsKey(k))continue;var a=hist[k].Select(v=>ConvertValue(k,v)).ToList();var good=a.Where(v=>!double.IsNaN(v));if(!good.Any()){T(g,"暂无读数",642,y+6,mut);continue;}
 double min=good.Min(),max=good.Max(),margin=Math.Max(.1,(max-min)*.1);min-=margin;max+=margin;
 T(g,double.IsNaN(a.Last())?"—":a.Last().ToString("0.00"),630,y+4,c,18,true);
 T(g,max.ToString("0.0"),8,y+29,mut,12);T(g,min.ToString("0.0"),8,y+h-26,mut,12);
 for(int j=0;j<=5;j++)R(g,C(0x263f52),80+j*150,y+33,1,h-44);
 R(g,C(0x294259),80,y+h-11,751,1);
 PointF? last=null;using(var pen=new Pen(c,2)){
 for(int j=0;j<a.Count;j++){if(double.IsNaN(a[j])){last=null;continue;}
 var pt=new PointF(830-(a.Count-1-j)*750f/299,y+h-11-(float)((a[j]-min)/(max-min))*(h-44));if(last.HasValue)g.DrawLine(pen,last.Value,pt);else R(g,c,pt.X-2,pt.Y-2,4,4);last=pt;}}
 }
 for(int i=0;i<=5;i++)T(g,i==5?"现在":"−"+(299-i*60)+" s",62+150*i,607,mut,13);
 };}
 void Export(){using(var d=new SaveFileDialog{Filter="CSV|*.csv",FileName="FlowLab.csv"})if(d.ShowDialog()==DialogResult.OK)try{
 var rows=new List<string>{"sec,"+string.Join(",",lines.Select(U))};
 int n=Math.Min(300,sec);for(int i=n;i>0;i--)rows.Add((sec-i)+","+string.Join(",",lines.Select(k=>{List<double> a;if(!hist.TryGetValue(k,out a)||a.Count<i||double.IsNaN(a[a.Count-i]))return "";return ConvertValue(k,a[a.Count-i]).ToString("0.000",CultureInfo.InvariantCulture);})));
 File.WriteAllLines(d.FileName,rows,System.Text.Encoding.UTF8);
 }catch(Exception e){MessageBox.Show(e.Message);}}

 Label info,reading;
 ComboBox net;CheckBox exclusive;string diagnostic="请先搜索设备。";
 ComboBox NetworkBox(Control p,int x,int y,int w){
 var box=Put(p,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},x,y,w,32);box.Visible=false;
 string empty=x==80?"选择网卡":"等待搜索设备";Button menuButton=null;
 menuButton=B(p,x,y,w,empty,()=>{
 if(box.Items.Count==0)return;
 var menu=new ContextMenuStrip{ShowImageMargin=false,Font=Font};
 for(int i=0;i<box.Items.Count;i++){int n=i;menu.Items.Add(U(box.Items[i].ToString()),null,(o,e)=>box.SelectedIndex=n);}
 menu.Closed+=(o,e)=>BeginInvoke(new Action(()=>menu.Dispose()));
 menu.Show(menuButton,0,menuButton.Height);});
 menuButton.TextAlign=ContentAlignment.MiddleLeft;menuButton.AutoEllipsis=true;
 box.SelectedIndexChanged+=(o,e)=>menuButton.Text=" ▾   "+(box.SelectedItem==null?empty:box.SelectedItem.ToString());
 box.EnabledChanged+=(o,e)=>menuButton.Enabled=box.Enabled;
 box.Tag=menuButton;return box;}
 void BacUI(){
 var p=pages[2];L(p,0,0,78,"  网卡");
 net=NetworkBox(p,80,0,308);L(p,400,0,98,"  目标 IPv4");
 ip=Put(p,new TextBox(),500,0,165,30,"255.255.255.255");
 port=N(p,677,0,"UDP 端口",1,65535,47808);
 exclusive=Put(p,new CheckBox(),944,0,215,28,"  独占端口（兼容模式）");
 net.SelectedIndexChanged+=(o,e)=>{var a=net.SelectedItem as Adapter;ip.Text=a==null?"255.255.255.255":a.cast.ToString();};
 net.Items.AddRange(Adapter.All().ToArray());net.Items.Add("系统默认");net.SelectedIndex=0;
 scan=B(p,0,42,130,"搜索设备",()=>Search(false));
 devices=NetworkBox(p,144,42,383);devices.SelectedIndexChanged+=(o,e)=>{if(devices.SelectedIndex>=0){remote.Items.Clear();var picked=(PointRef)devices.SelectedItem;if(catalog.ContainsKey(DeviceId(picked)))remote.Items.AddRange(catalog[DeviceId(picked)].ToArray());info.Text="  已选择 "+devices.SelectedItem;}};
 read=B(p,540,42,150,"读取数据点",()=>Search(true));
 B(p,704,42,140,"搜索诊断",()=>MessageBox.Show(U(diagnostic),"BACnet/IP"));
 B(p,858,42,151,"加载离线演示",Demo);
 B(p,1022,42,138,"刷新网卡",()=>{if(busy)return;net.Items.Clear();net.Items.AddRange(Adapter.All().ToArray());net.Items.Add("系统默认");net.SelectedIndex=0;});
 info=L(p,0,86,1160,"  选择与控制器相连的网卡后搜索，也可输入设备 IP 单播。默认共享端口，允许与其他客户端同时运行。");
 L(p,0,123,525,"  01    BACnet 数据点    /    向右拖动").ForeColor=mint;L(p,546,123,614,"  02    放到目标行配对    /    再次拖入可替换").ForeColor=mint;
 remote=List(p,0,156,525,398);targets=List(p,546,156,614,398);
 Drag(remote,i=>"remote:"+i);targets.AllowDrop=true;
 targets.DragOver+=(o,e)=>{int j=targets.IndexFromPoint(targets.PointToClient(new Point(e.X,e.Y)));if(j>=0)targets.SelectedIndex=j;e.Effect=j>=0?DragDropEffects.Copy:DragDropEffects.None;};
 targets.DragDrop+=(o,e)=>{string s=e.Data.GetData(typeof(string)) as string;int j=targets.IndexFromPoint(targets.PointToClient(new Point(e.X,e.Y))),i;
 if(s!=null&&s.StartsWith("remote:")&&int.TryParse(s.Substring(7),out i)&&i>=0&&i<remote.Items.Count&&j>=0)Pair(j,remote.Items[i] as PointRef);};
 link=L(p,0,568,390,"");B(p,405,564,120,"解除配对",()=>{if(targets.SelectedIndex>=0)Pair(targets.SelectedIndex,null);});
 reading=L(p,546,568,614,"");targets.SelectedIndexChanged+=(o,e)=>UpdateReading();
 MappingControls(p);ModeButtons();
 }
 void Pair(int j,PointRef a){
 if(sending)return;string k=all[j];
 if(a!=null&&!Compatible(k,a)){info.Text=Lang("传感器请配对可写点，检查模拟量和二进制类型。","Use a writable sensor target. Check analog / binary types.");return;}
 if(a!=null&&Conflict(k,a)){info.Text=Lang("该对象已有写入或方向冲突。","Object already assigned to an output or conflicting direction.");return;}
 StopSync();live.Remove(k);hist.Remove(Ext(k));
 if(a==null){maps.Remove(k);lines.Remove(Ext(k));}else maps[k]=a;
 RefreshLists();targets.SelectedIndex=j;Poll();}
 void UpdateReading(){ModeButtons();int i=targets.SelectedIndex;if(i<0||i>=all.Count){reading.Text="";return;}
 string k=all[i];reading.Text="  "+k+"    "+(!maps.ContainsKey(k)?"未配对":live.ContainsKey(k)?(Command(k)?"RX  ":"ACK  ")+ConvertValue(k,live[k]).ToString("0.00"):Command(k)?"等待读数或通信超时":"待写入");}
 void Demo(){if(busy||sending)return;StopSync();remote.Items.Clear();devices.Items.Clear();((Button)devices.Tag).Text="等待搜索设备";
 LoadDemo();info.Text=maps.Values.Any(x=>x.ep!=null)?Lang("演示列表已加载，已有真实设备配对仍保留。","Demo list loaded. Existing hardware mappings remain."):"  离线演示   ·   读数由程序生成";}
 async void Search(bool fetch){
 var d=devices.SelectedItem as PointRef;if(busy||(fetch&&d==null)){info.Text="  请先搜索并选择设备";return;}
 busy=true;scan.Enabled=read.Enabled=false;remote.Items.Clear();if(fetch&&d.ep==null){remote.Items.AddRange(catalog[DeviceId(d)].ToArray());busy=false;scan.Enabled=read.Enabled=true;return;}if(!fetch){catalog.Clear();devices.Items.Clear();((Button)devices.Tag).Text="等待搜索设备";}
 net.Enabled=devices.Enabled=ip.Enabled=port.Enabled=exclusive.Enabled=false;
 var adapter=net.SelectedItem as Adapter;bool single=exclusive.Checked;
 string addr=ip.Text.Trim();int pt=(int)port.Value;info.Text=fetch?"  读取中…":"  正在等待 I-Am…";
 try{using(var b=new Bac()){
 if(!fetch){var r=await Task.Run(()=>b.Search(addr,pt,adapter,single));diagnostic=b.log+Environment.NewLine+string.Join(Environment.NewLine,r);devices.Items.AddRange(r.ToArray());if(r.Count>0)devices.SelectedIndex=0;info.Text=r.Count>0?"  发现 "+r.Count+" 台设备，请选择后读取数据点":"  未收到 I-Am。请查看搜索诊断，确认网卡与端口，或输入控制器 IP 后再搜索。";}
 else{IProgress<string> progress=new Progress<string>(s=>info.Text=s);
 var r=await Task.Run(()=>b.Points(d,progress.Report));catalog[DeviceId(d)]=r;remote.Items.AddRange(r.ToArray());info.Text="  已读取 "+r.Count+" 个支持的点（检查前 1024 个对象，超时可能缺项）";}
 }}catch(Exception e){info.Text=e.Message;if(!fetch)diagnostic=addr+"  UDP "+pt+"   "+e.Message+"\r\n请检查端口是否被独占、所选网卡是否在线。";}finally{scan.Enabled=read.Enabled=net.Enabled=devices.Enabled=ip.Enabled=port.Enabled=exclusive.Enabled=true;busy=false;}
 }
 [STAThread]static void Main(string[] args){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
 var a=new App();
 if(args.Contains("--test")){a.Test();return;}Application.Run(a);}
 void Test(){
 Show();for(int i=1;i<=16;i++){num.Value=i;Step(.1);if(total<=0||sup>ret||all.Count!=sys.Length+Signals(0,units[0].device).Count*i)throw new Exception("model");}
 for(int i=0;i<320;i++){slider.Value=i<80?30:i<160?95:i<220?45:85;Step(1);Sample();}selected.SelectedIndex=3;if(!choose.Text.Contains("04"))throw new Exception("unit selection");
 if(hist[S(1)].Count!=300)throw new Exception("history");
 Demo();Pair(4,(PointRef)remote.Items[2]);for(int j=0;j<25;j++){Application.DoEvents();System.Threading.Thread.Sleep(10);}
 if(live.ContainsKey(S(4)))throw new Exception("sensor read");
 DeviceTest();ExtraTests();for(int j=0;j<9;j++){if(j==8){Toggle(true);Toggle(false);SetGroup(1);}if(j==4){Toggle(true);Toggle(false);SetGroup(2);}ShowPage(j==8?3:j%4);Application.DoEvents();using(var b=new Bitmap(1200,764)){Controls[0].DrawToBitmap(b,new Rectangle(0,0,1200,764));b.Save("screen"+j+".png");}}
 Toggle(true);Toggle(false);if(Math.Abs(ConvertValue("°C",0)-32)>.0001||Math.Abs(ConvertValue("kPa",100)-14.50377)>.001||Math.Abs(Input(cold)-22)>.001||Math.Abs(Input(diam)-100)>.001||Math.Abs(Input(ua)-110)>.001||!maps.ContainsKey(S(4)))throw new Exception("conversion");
 Toggle(false);Toggle(true);if(full!=3000||inlet!=22)throw new Exception("roundtrip");
 File.WriteAllText("passed.txt",total+" "+sup+" "+ret);Close();}
}
