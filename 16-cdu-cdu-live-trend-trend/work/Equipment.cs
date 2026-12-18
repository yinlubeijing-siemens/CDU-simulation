using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using System.IO;
partial class Unit{
 public int[] device={1,1,1,1,1,1,1,0,0,1,1,0,1,1,1,1,1,1,1,1,1};
 public bool[] motors={true,true};
 public double[] opening={100,100};
 public double?[] commands=new double?[7];
 public double[] manualSpeed={100,100};
 public double Speed(int n){return commands[4+n]??manualSpeed[n];}
 public bool Enabled{get{return commands[6].HasValue?commands[6]==1:on;}}
 public double PumpPower(int n){return Running(n)?p*Math.Pow(Speed(n)/100,3):0;}
 public double Delta(double common){return flowing?PipeK*q*q/1600+common:0;}
 public bool Request(int i){return commands[i].HasValue?commands[i].Value==1:motors[i];}
 public double Percent(int i){return commands[2+i]??opening[i];}
 public bool Running(int i){return Enabled&&i<device[9]&&Request(i)&&Speed(i)>0;}
 public double Power{get{return PumpPower(0)+PumpPower(1);}}
 public bool flowing{get{return q>0;}}
 public double Valve(int n){return device[10+n]>0?Percent(n)/100:1;}
}
partial class App{
 string[] equipment={"二次供水温度","二次回水温度","二次供水压力","二次回水压力","二次流量","过滤器进水压力","一次供水温度","供回水压差","漏液检测","循环水泵","一次调节阀","二次隔离阀","一次回水温度","一次供水压力","一次回水压力","一次流量","过滤器回水压力","泵1进水压力","泵1回水压力","泵2进水压力","泵2回水压力"};
 string[] measure={"°C","°C","kPa","kPa","m³/h","kPa","°C","kPa","报警","","","","°C","kPa","kPa","m³/h","kPa","kPa","kPa","kPa","kPa"};
 string Prefix(int i){return "CDU "+(i+1).ToString("00")+"   ";}
 Dictionary<string,double> Signals(int i,int[] cfg){
 var a=units[i];var d=new Dictionary<string,double>();string prefix=Prefix(i);
 double loss=a.f*a.q*a.q/1600,dp=a.flowing?a.Power*.7*3600/a.q:0;
 double primary=a.Enabled?a.u*a.Valve(0)/1.163:0;
 double priReturn=primary>0?room+a.h/(1.163*primary):double.NaN;
 double supply=a.flowing?a.t:double.NaN;
 double pipe=a.Delta(commonLoss);
 double[] data={supply,a.flowing?ret:double.NaN,150+loss+pipe,150+loss,a.q,150+loss,room,pipe,0,0,0,0,priReturn,300,200,primary,150};
  d[prefix+"机组运行"]=a.Enabled?1:0;d[prefix+"换热量  kW"]=a.h;
 foreach(int j in new[]{6,12,13,14,15,0,1,2,3,4,7,5,16,8})for(int n=1;n<=cfg[j];n++)d[prefix+equipment[j]+" "+n+"  "+measure[j]]=data[j];
 for(int n=0;n<cfg[9];n++){
 string id=prefix+"水泵 "+(n+1)+"  ";
 bool run=a.Running(n);
 for(int z=0;z<2;z++){
 int j=17+n*2+z;double value=!run||!a.flowing?double.NaN:z==0?150:150+dp;
 for(int m=1;m<=cfg[j];m++)d[prefix+equipment[j]+" "+m+"  "+measure[j]]=value;
 }
 d[id+"启停指令"]=a.Request(n)?1:0;d[id+"运行反馈"]=run?1:0;d[id+"频率指令 %"]=a.Speed(n);d[id+"功率 kW"]=a.PumpPower(n);d[id+"故障"]=0;
 }
 for(int j=0;j<2;j++)if(cfg[10+j]>0){
 string id=prefix+equipment[10+j]+"  ";
 d[id+"开度指令 %"]=a.Percent(j);d[id+"开度反馈 %"]=a.Percent(j);d[id+"故障"]=0;
 }
 return d;
 }
 Panel details;Label title,preview,caption;Surface diagram;ListBox detailList;
 NumericUpDown[] speedBox=new NumericUpDown[2],counts=new NumericUpDown[21],position=new NumericUpDown[2];
 CheckBox[] motors=new CheckBox[2];CheckBox master;Button commit;
 bool filling;int current;
 int[] Draft(){return counts.Select(x=>(int)x.Value).ToArray();}
 void Preview(){
 if(filling)return;
 for(int j=17;j<21;j++)counts[j].Enabled=counts[9].Value>=(j<19?1:2);
 bool dirty=!Draft().SequenceEqual(units[current].device);
 preview.Text="配置后共 "+Signals(current,Draft()).Count+" 个点"+(dirty?"  ·  待应用":"  ·  已生效");
 commit.Enabled=dirty;commit.BackColor=dirty?C(0x107364):C(0x233c50);
 }
 bool LeaveDetail(){
 return page!=3||!commit.Enabled||MessageBox.Show(english?"Discard unapplied equipment changes?":"设备配置尚未应用，确定放弃本次修改？",english?"Configuration":"设备配置",MessageBoxButtons.YesNo)==DialogResult.Yes;
 }
 void OpenDetail(int i){
 current=i;selected.SelectedIndex=i;filling=true;var a=units[i];
 title.Text="CDU "+(i+1).ToString("00")+"   /   机组详情";master.Checked=a.Enabled;master.AutoCheck=!a.commands[6].HasValue;
 for(int j=0;j<counts.Length;j++)counts[j].Value=a.device[j];
 for(int j=0;j<2;j++){
 speedBox[j].Value=(decimal)a.Speed(j);speedBox[j].Enabled=j<a.device[9]&&!a.commands[4+j].HasValue;motors[j].Checked=a.Request(j);motors[j].Visible=j<a.device[9];
 position[j].Value=(decimal)a.opening[j];position[j].Enabled=a.device[10+j]>0;
 }
 filling=false;Preview();detailList.Items.Clear();detailList.Items.AddRange(all.Where(k=>k.StartsWith(Prefix(i))).ToArray());
 caption.Text="  数据点  ("+detailList.Items.Count+")                                      仿真值               BAC 值";if(detailList.Items.Count>0)detailList.SelectedIndex=0;ShowPage(3);diagram.Invalidate();
 }
 void SaveDevices(int[][] configs,int size){
 var lost=maps.Keys.Where(k=>Enumerable.Range(0,count).Any(i=>k.StartsWith(Prefix(i))&&(i>=size||!Signals(i,configs[i]).ContainsKey(k)))).ToList();
 if(lost.Count>0&&MessageBox.Show(english?"Remove "+lost.Count+" BACnet mappings for deleted points?":"将解除 "+lost.Count+" 个被移除点的 BACnet 配对，是否继续？",english?"Apply equipment":"应用设备配置",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 for(int i=0;i<16;i++)units[i].device=(int[])configs[i].Clone();
 if(num.Value!=size)num.Value=size;else ChangeCount();Step(0);OpenDetail(Math.Min(current,count-1));
 }
 void ApplyDevices(bool every){
 var c=units.Select(a=>a.device).ToArray();for(int i=0;i<count;i++)if(every||current==i)c[i]=Draft();
 SaveDevices(c,count);
 }
 int[] Upgrade(int[] old){
 if(old.Length==25)return old.Take(17).Concat(new[]{old[19],old[20],old[23],old[24]}).ToArray();
 if(old.Length!=12)throw new FormatException();
 var v=new int[21];Array.Copy(old,v,12);v[16]=old[5];return v;
 }
 void FileConfig(bool save){
 if(commit.Enabled){MessageBox.Show(english?"Apply or revert the pending configuration first.":"请先应用设备配置，或将数量恢复到已生效的值。");return;}
 using(FileDialog f=save?(FileDialog)new SaveFileDialog():new OpenFileDialog()){
 f.Filter=english?"FlowLab configuration|*.cdu":"FlowLab 设备配置|*.cdu";f.FileName="FlowLab.cdu";if(f.ShowDialog()!=DialogResult.OK)return;
 try{
 if(save){File.WriteAllLines(f.FileName,new[]{"FlowLab-3",count.ToString()}.Concat(units.Select(a=>string.Join(",",a.device))));preview.Text="已导出已生效的设备清单";return;}
 var ls=File.ReadAllLines(f.FileName);if(ls.Length!=18||(ls[0]!="FlowLab-1"&&ls[0]!="FlowLab-2"&&ls[0]!="FlowLab-3"))throw new FormatException();
 int n=int.Parse(ls[1]);if(n<1||n>16)throw new FormatException();
 var configs=ls.Skip(2).Select(l=>l.Split(',').Select(int.Parse).ToArray()).ToArray();
 if(ls[0]!="FlowLab-3")configs=configs.Select(Upgrade).ToArray();
 foreach(var c in configs)if(c.Length!=21||c.Where((v,j)=>v<0||v>counts[j].Maximum).Any())throw new FormatException();
 SaveDevices(configs,n);
 }catch(Exception ex){MessageBox.Show((english?"Configuration file error. ":"设备配置文件读写失败。")+ex.Message);}
 }}
 string Display(double v){return double.IsNaN(v)?"—":v.ToString("0.##");}
 Button[] groupButtons=new Button[3];Panel[] groupsUI=new Panel[3];
 void SetGroup(int n){for(int j=0;j<3;j++){groupsUI[j].Visible=j==n;groupButtons[j].BackColor=j==n?C(0x11665f):C(0x20405a);}}
 void DetailUI(Control root){
 details=Put(root,new Panel(),20,64,1160,680);details.BackColor=bg;
 B(details,0,0,120,"‹  返回总览",()=>ShowPage(0));
 title=L(details,137,3,220,"");title.BackColor=bg;title.ForeColor=mint;title.Font=F(19,true);
 B(details,363,0,90,"上一台",()=>{if(LeaveDetail())OpenDetail((current+count-1)%count);});
 B(details,460,0,90,"下一台",()=>{if(LeaveDetail())OpenDetail((current+1)%count);});
 B(details,862,0,143,"导入设备清单",()=>FileConfig(false));B(details,1015,0,145,"导出设备清单",()=>FileConfig(true));
 var left=Put(details,new Panel(),0,51,278,629);
 L(left,16,10,245,"设备配置    /    0 表示不安装").ForeColor=mint;
 int[][] groups={new[]{6,12,13,14,15,10},new[]{0,1,2,3,4,7,5,16,8,11},new[]{9,17,18,19,20}};
 for(int t=0;t<3;t++){
 int idx=t;groupButtons[t]=B(left,new[]{8,94,196}[t],46,new[]{82,98,74}[t],new[]{"一次侧","二次侧","水泵"}[t],()=>SetGroup(idx));
 groupsUI[t]=Put(left,new Panel(),0,89,278,408);
 for(int k=0;k<groups[t].Length;k++){
 int j=groups[t][k],y=4+k*40;var p=groupsUI[t];L(p,12,y,180,equipment[j]).ForeColor=j>=9&&j<=11?blue:fg;
 counts[j]=Put(p,new NumericUpDown{Minimum=0,Maximum=j==9?2:j==10||j==11?1:3,BorderStyle=BorderStyle.FixedSingle},197,y+1,65,29,"0");
 counts[j].ValueChanged+=(o,e)=>Preview();}
 }
 L(groupsUI[2],12,217,258,"手动频率   /   BACnet 指令优先").ForeColor=mint;
 for(int j=0;j<2;j++){int n=j;
 speedBox[j]=N(groupsUI[2],12,261+44*j,"水泵 "+(j+1)+"  %",0,100,100,1);
 speedBox[j].ValueChanged+=(o,e)=>{if(!filling)units[current].manualSpeed[n]=(double)speedBox[n].Value;};}
 SetGroup(0);
 preview=L(left,16,499,254,"");preview.ForeColor=orange;
 commit=B(left,14,540,249,"应用到当前 CDU",()=>ApplyDevices(false));
 B(left,14,583,249,"复制设备配置到全部机组",()=>{if(MessageBox.Show(english?"Replace equipment on all "+count+" CDUs?":"覆盖当前 "+count+" 台机组的设备清单？",english?"Copy equipment":"批量配置",MessageBoxButtons.YesNo)==DialogResult.Yes)ApplyDevices(true);});
 diagram=Put(details,new Surface(),292,51,395,390);diagram.Paint+=(o,e)=>DrawUnit(e.Graphics);
 var control=Put(details,new Panel(),292,454,395,226);
 L(control,15,10,360,"手动控制与命令输入").ForeColor=mint;
 master=Put(control,new CheckBox(),15,52,112,28,"机组使能");
 master.CheckedChanged+=(o,e)=>{if(!filling)enabled.Checked=master.Checked;};
 for(int j=0;j<2;j++){int n=j;
 motors[j]=Put(control,new CheckBox(),136+j*120,52,115,28,"水泵 "+(j+1));
 motors[j].CheckedChanged+=(o,e)=>{if(!filling)units[current].motors[n]=motors[n].Checked;};
 position[j]=N(control,16,97+43*j,equipment[10+j]+"  %",0,100,100);
 position[j].ValueChanged+=(o,e)=>{if(!filling)units[current].opening[n]=(double)position[n].Value;};
 }
 L(control,15,185,365,"命令优先，失联恢复手动值");
 caption=L(details,701,51,459,"");caption.ForeColor=mint;
 detailList=Put(details,new ListBox{DrawMode=DrawMode.OwnerDrawFixed,IntegralHeight=false,BorderStyle=BorderStyle.None,ItemHeight=29},701,85,459,536);
 detailList.DrawItem+=(o,e)=>{
 if(e.Index<0||e.Index>=detailList.Items.Count)return;string k=(string)detailList.Items[e.Index];int y=e.Bounds.Y;
 R(e.Graphics,(e.State&DrawItemState.Selected)!=0?C(0x20536a):panel,0,y,459,29);
 T(e.Graphics,k.Substring(Prefix(current).Length),10,y+4,fg,14);
 T(e.Graphics,vals.ContainsKey(k)?Display(ConvertValue(k,vals[k])):"—",252,y+4,blue,14);
 T(e.Graphics,live.ContainsKey(k)?Display(ConvertValue(k,live[k])):maps.ContainsKey(k)?"待更新":"—",350,y+4,mint,14);
 };
 B(details,701,638,217,"选中点加入趋势",()=>{if(detailList.SelectedItem!=null){AddLine((string)detailList.SelectedItem);ShowPage(1);}});
 B(details,929,638,231,"定位到 BACnet 配对",()=>{if(detailList.SelectedItem==null)return;int index=all.IndexOf((string)detailList.SelectedItem);ShowPage(2);targets.SelectedIndex=index;targets.TopIndex=Math.Max(0,index-3);targets.Focus();});
 }

 void DrawUnit(Graphics g){
 var a=units[current];bool run=a.flowing;
 g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 T(g,"二次侧水路",16,13,fg,17,true);T(g,run?"●  循环运行":"●  无流量",275,14,run?mint:orange,15);
 T(g,"回水",18,59,mut);T(g,"供水",215,59,mut);
 T(g,run?TempNum(ret)+" °C":"—",15,81,orange,25,true);
 T(g,run?TempNum(a.t)+" °C":"—",213,81,blue,25,true);
 Pipe(g,25,157,363,157,Temp(ret),run);Pipe(g,363,157,363,276,blue,run);
 Pipe(g,363,276,285,276,blue,run);Pipe(g,125,276,25,276,blue,run);
 R(g,C(0x263e51),60,139,76,36);T(g,"过滤器",73,146,fg,14);
 R(g,C(0x21445a),200,129,101,56);for(int k=0;k<7;k++)R(g,Temp(ret+(a.t-ret)*k/6),209+12*k,137,8,18);
 T(g,"板式换热",222,159,fg,14);
 T(g,a.device[10]>0?"一次阀 "+a.Percent(0).ToString("0.#")+"%":"一次侧直通",193,191,mut,13);
 if(a.device[11]>0){R(g,C(0x20405a),38,255,78,42);T(g,"隔离阀",54,256,fg,13);T(g,a.Percent(1).ToString("0.#")+"%",57,274,mint,13);}
 for(int j=0;j<a.device[9];j++){
 int y=a.device[9]==1?276:249+54*j;bool active=run&&a.Running(j);
 Pipe(g,285,276,285,y,blue,active);Pipe(g,285,y,125,y,blue,active);Pipe(g,125,y,125,276,blue,active);
 using(var b=new SolidBrush(active?C(0x107364):C(0x384d5a)))g.FillEllipse(b,182,y-21,42,42);
 T(g,"P"+(j+1),193,y-11,fg,15,true);T(g,a.Speed(j).ToString("0.#")+"%",290,y-11,active?mint:mut,13,true);
 }
 if(a.device[9]==0)T(g,"未配置水泵",132,265,orange);
 R(g,C(0x284157),16,337,363,1);T(g,FlowNum(a.q)+" m³/h",10,350,blue,15,true);T(g,HeatNum(a.h)+" kW",126,350,fg,15,true);T(g,"泵 "+PumpNum(a.Power)+PumpU(),275,351,mut,13);
 }
 void DeviceTest(){
 var legacy=Upgrade(new[]{1,1,1,1,1,3,2,0,0,1,1,0});var old=Upgrade(Enumerable.Range(0,25).ToArray());if(old[17]!=19||old[20]!=24)throw new Exception("v2");if(legacy[16]!=3||legacy[6]!=2||legacy.Length!=21)throw new Exception("legacy");
 var baseConfig=units.Select(a=>a.device).ToArray();var max=counts.Select(c=>(int)c.Maximum).ToArray();SaveDevices(units.Select(a=>max).ToArray(),16);Sample();if(all.Count!=1158||all.Distinct().Count()!=1158)throw new Exception("maximum points");SaveDevices(baseConfig,16);
 OpenDetail(3);counts[0].Value=3;counts[9].Value=2;counts[11].Value=1;ApplyDevices(false);
 if(units[0].device[0]!=1||units[3].device[0]!=3||units[3].Power!=6)throw new Exception("device configuration");
 var key=Prefix(3)+"二次供水温度 3  °C";if(!all.Contains(key)||!vals.ContainsKey(key))throw new Exception("sensor");
 double dual=units[3].q;motors[1].Checked=false;Step(0);if(units[3].q>=dual)throw new Exception("pump");
 position[1].Value=0;Step(0);if(units[3].q!=0)throw new Exception("valve");
 motors[1].Checked=true;position[1].Value=100;position[0].Value=80;Step(0);Sample();
 Pair(all.IndexOf(key),(PointRef)remote.Items[9]);counts[2].Value=2;ApplyDevices(false);
 var pfx=Prefix(3);double drop=vals[pfx+"过滤器进水压力 1  kPa"]-vals[pfx+"过滤器回水压力 1  kPa"];
 if(Math.Abs(drop-units[3].f*units[3].q*units[3].q/1600)>.0001||!vals.ContainsKey(pfx+"泵2回水压力 1  kPa")||all.Contains(Prefix(0)+"泵2回水压力 1  kPa"))throw new Exception("sensor pressure");
 if(Math.Abs((vals[pfx+"一次回水温度 1  °C"]-room)*1.163*vals[pfx+"一次流量 1  m³/h"]-units[3].h)>.0001)throw new Exception("primary");
 if(!maps.ContainsKey(key)||!points.Items.Contains(Ext(key)))throw new Exception("mapping preservation");
 for(int j=0;j<25;j++){Application.DoEvents();System.Threading.Thread.Sleep(10);}
 }
}
