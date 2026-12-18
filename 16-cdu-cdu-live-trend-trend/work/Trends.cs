using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.IO;
using System.Text;

partial class App{
 readonly int[] spans={300,3600,21600,86400,259200,History.Week};
 Button[] ranges=new Button[6];Button follow,back,forward,exportBtn;
 Label spanLabel;
 int selectedSpan;
 long heldEnd=-1;
 long sec{get{return hist.End;}}
 long WindowEnd{get{return heldEnd<0?sec:Math.Min(sec,Math.Max(hist.First+spans[selectedSpan],heldEnd));}}
 int trendVersion;
 bool painting,again,exporting,closing;
 Plot[] curves;
 long plotEnd;
 const int PlotWidth=749,PlotHeight=551;
 class Plot {
 public string key;
 public float[] low=new float[PlotWidth+1],high=new float[PlotWidth+1];
 public float min=float.PositiveInfinity,max=float.NegativeInfinity,latest=float.NaN;
 public Plot(string k){key=k;for(int i=0;i<=PlotWidth;i++)low[i]=high[i]=float.NaN;}
 public void Add(int i,float x){
 if(float.IsNaN(x))return;
 if(x<min)min=x;if(x>max)max=x;
 if(float.IsNaN(low[i])){low[i]=high[i]=x;return;}
 if(x<low[i])low[i]=x;if(x>high[i])high[i]=x;
 }
 }
 // One background chart job at a time, retaining just the displayed columns.
 Dictionary<History.Block,Dictionary<string,float[]>> chartCache=new Dictionary<History.Block,Dictionary<string,float[]>>();
 Plot[] Summarize(History.Snapshot snap,int window){
 var plots=snap.Keys.Select(k=>new Plot(k)).ToArray();
 var cache=new Dictionary<History.Block,Dictionary<string,float[]>>();
 foreach(var part in snap.Parts){
 Dictionary<string,float[]> old;chartCache.TryGetValue(part,out old);
 var columns=new Dictionary<string,float[]>();cache[part]=columns;
 int from=(int)Math.Max(0,snap.Start-part.Start);
 int until=(int)Math.Min(History.Size,snap.End-part.Start);
 for(int i=0;i<plots.Length;i++){
 var p=plots[i];float[] data;
 if(old==null||!old.TryGetValue(p.key,out data))data=part.Read(p.key);
 columns[p.key]=data;
 if(data==null||snap.Birth[i]>=part.Start+until)continue;
 int first=(int)Math.Max(from,snap.Birth[i]-part.Start);
 for(int j=first;j<until;j++){
 long age=snap.End-1-part.Start-j;
 int x=PlotWidth-(int)((age*PlotWidth+(window-1)/2)/(window-1));
 p.Add(x,data[j]);if(age==0)p.latest=data[j];
 }
 }
 }
 chartCache=cache;return plots;
 }
 string ElapsedLabel(long t){var ts=TimeSpan.FromSeconds(Math.Max(0,t));return (ts.Days>0?ts.Days+"d ":"")+ts.ToString(@"hh\:mm\:ss");}
 void RefreshTrend(bool reset){
 if(reset){trendVersion++;curves=null;}
 if(page!=1||closing||trend==null)return;
 if(reset)trend.Invalidate();
 if(painting){again=true;return;}
 RequestPlot();
 }
 async void RequestPlot(){
 if(closing||page!=1)return;
 int window=spans[selectedSpan],rev=trendVersion;
 long end=WindowEnd;
 spanLabel.Text=hist.Warning!=null?Lang("历史缓存异常，部分记录可能缺失","Cache error. History may have gaps."):
 (heldEnd<0?Lang("实时  ","Live  "):Lang("回看  ","History  "))+ElapsedLabel(Math.Max(hist.First,end-window))+"  –  "+ElapsedLabel(end-1);
 spanLabel.ForeColor=hist.Warning==null?mut:orange;
 back.Enabled=end-window>hist.First;forward.Enabled=heldEnd>=0&&end<sec;
 follow.BackColor=heldEnd<0?C(0x11665f):C(0x20405a);
 if(lines.Count==0){curves=new Plot[0];chartCache.Clear();trend.Invalidate();return;}
 painting=true;
 try{
 using(var snap=hist.Take(lines.ToArray(),end-window,end)){
 var ready=await Task.Run(()=>Summarize(snap,window));
 if(!closing&&rev==trendVersion){curves=ready;plotEnd=end;trend.Invalidate();}
 }
 }catch(Exception ex){hist.Warning=ex.Message;}
 finally{painting=false;if(again&&!closing){again=false;RefreshTrend(false);}}
 }
 void Range(int i){
 selectedSpan=i;heldEnd=-1;
 for(int j=0;j<spans.Length;j++)ranges[j].BackColor=i==j?C(0x11665f):C(0x20405a);
 RefreshTrend(true);
 }
 void TrendUI(){
 var p=pages[1];L(p,0,0,280,"  数据点  /  拖入图表或双击").ForeColor=mint;
 points=List(p,0,37,280,642);Drag(points,i=>points.Items[i].ToString());points.DoubleClick+=(o,e)=>{if(points.SelectedItem!=null)AddLine(points.SelectedItem.ToString());};
 for(int j=0;j<6;j++){int n=j;ranges[j]=B(p,300+j*82,0,76,new[]{"5 min","1 h","6 h","1 d","3 d","7 d"}[j],()=>Range(n));}
 exportBtn=B(p,803,0,172,"导出 CSV",Export);
 B(p,984,0,176,"清空曲线",()=>{lines.Clear();RefreshTrend(true);});
 back=B(p,300,44,48,"‹",()=>{heldEnd=Math.Max(hist.First+spans[selectedSpan],WindowEnd-spans[selectedSpan]);RefreshTrend(true);});
 forward=B(p,354,44,48,"›",()=>{heldEnd=WindowEnd+spans[selectedSpan];if(heldEnd>=sec)heldEnd=-1;RefreshTrend(true);});
 follow=B(p,408,44,88,"实时",()=>{heldEnd=-1;RefreshTrend(true);});
 spanLabel=L(p,506,47,380,"");
 L(p,896,47,264,"  每秒采样   ·   7 天循环存储").ForeColor=mint;
 trend=Put(p,new Surface{AllowDrop=true},300,88,860,592);
 trend.DragEnter+=(o,e)=>e.Effect=e.Data.GetDataPresent(typeof(string))?DragDropEffects.Copy:DragDropEffects.None;
 trend.DragDrop+=(o,e)=>{var k=(string)e.Data.GetData(typeof(string));if(points.Items.Contains(k))AddLine(k);};
 trend.MouseDown+=(o,e)=>{if(lines.Count>0&&e.X>815){int i=e.Y/(PlotHeight/lines.Count);if(i<lines.Count){lines.RemoveAt(i);RefreshTrend(true);}}};
 trend.Paint+=(o,e)=>DrawTrend(e.Graphics);Range(0);
 FormClosing+=(o,e)=>{if(exporting&&MessageBox.Show(Lang("CSV 正在导出。立即退出可能导致文件不完整，确定退出？","CSV export is running. Exit with a potentially incomplete file?"),"FlowLab",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){e.Cancel=true;return;}closing=true;};
 FormClosed+=(o,e)=>hist.Dispose();
 }
 void DrawTrend(Graphics g){
 g.SmoothingMode=SmoothingMode.AntiAlias;
 if(curves==null||curves.Length==0){T(g,lines.Count==0?"从左侧拖入数据点":Lang("正在载入…","Loading…"),300,245,mut,20);return;}
 int h=PlotHeight/curves.Length;
 for(int i=0;i<curves.Length;i++){
 var p=curves[i];string k=p.key;int y=i*h;Color c=new[]{blue,orange,mint,Color.Plum,Color.Gold,Color.LightPink}[i];
 T(g,k,14,y+4,c,15,true);T(g,"×",825,y,mut,22);
 if(float.IsInfinity(p.min)){T(g,"暂无读数",642,y+5,mut);continue;}
 double min=ConvertValue(k,p.min),max=ConvertValue(k,p.max),margin=Math.Max(.1,(max-min)*.1);min-=margin;max+=margin;
 T(g,float.IsNaN(p.latest)?"—":ConvertValue(k,p.latest).ToString("0.00"),630,y+2,c,18,true);
 T(g,max.ToString("0.0"),5,y+26,mut,12);T(g,min.ToString("0.0"),5,y+h-26,mut,12);
 for(int j=0;j<=5;j++)R(g,C(0x294259),80+j*150,y+30,1,h-40);
 R(g,C(0x294259),80,y+h-10,751,1);
 PointF? last=null;using(var pen=new Pen(c,1.7f)){
 for(int j=0;j<=PlotWidth;j++){
 if(float.IsNaN(p.low[j]))continue;
 float x=80+j;
 float bottom=y+h-10-(float)((ConvertValue(k,p.low[j])-min)/(max-min))*(h-40);
 float top=y+h-10-(float)((ConvertValue(k,p.high[j])-min)/(max-min))*(h-40);
 var mid=new PointF(x,(top+bottom)/2);
 if(last.HasValue&&x-last.Value.X<=Math.Ceiling((double)PlotWidth/(spans[selectedSpan]-1)))g.DrawLine(pen,last.Value,mid);else R(g,c,x-1,mid.Y-1,2,2);
 if(top<bottom)g.DrawLine(pen,x,top,x,bottom);
 last=mid;
 }}
 }
 for(int i=0;i<=5;i++){
 long t=plotEnd-1-(long)Math.Round((5-i)*(spans[selectedSpan]-1)/5.0);
 string label=i==5&&heldEnd<0?"现在":t<0?"":ElapsedLabel(t);
 T(g,label,i==5?768:48+150*i,559,mut,12);
 }
 }
 async void Export(){
 if(exporting||lines.Count==0){if(!exporting)MessageBox.Show(Lang("请先添加曲线。","Add a series first."));return;}
 using(var d=new SaveFileDialog{Filter="CSV|*.csv",FileName="FlowLab.csv"}){
 if(d.ShowDialog()!=DialogResult.OK)return;
 int length=spans[selectedSpan];long end=WindowEnd;
 var keys=lines.ToArray();var names=keys.Select(U).ToArray();
 double[] shift=keys.Select(k=>ConvertValue(k,0)).ToArray(),factor=keys.Select(k=>ConvertValue(k,1)-ConvertValue(k,0)).ToArray();
 string path=d.FileName;exporting=true;exportBtn.Enabled=false;exportBtn.Text="导出中…";
 try{
 using(var s=hist.Take(keys,end-length,end)){
 await Task.Run(()=>{using(var w=new StreamWriter(path,false,new UTF8Encoding(true),65536))s.Csv(w,names,factor,shift);});
 }
 }catch(Exception ex){MessageBox.Show(ex.Message);}
 finally{exportBtn.Text="导出 CSV";exportBtn.Enabled=true;exporting=false;}
 }}
}
