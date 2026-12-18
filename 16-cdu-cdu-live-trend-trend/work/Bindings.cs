using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Text.RegularExpressions;
partial class Bac{
 public static bool Writable(PointRef a){uint t=a.id>>22;return t==1||t==2||t==4||t==5;}
 public static bool Binary(PointRef a){return (a.id>>22)>=3;}
 public double? Value(PointRef a,double wave){
 if(a.ep==null)return a.demoValue??new[]{25+wave,34+2*wave,1800+600*wave,45+3*wave,0,0,65,0,1,0,0,0,1,80,90,1}[a.demoIndex];
 object v=Read(a,85);
 if(v==null||v is string||!(Math.Abs(Convert.ToDouble(v))<1e12))return null;
 return Convert.ToDouble(v);
 }
 public void Write(PointRef a,double? value){
 if(!Writable(a))throw new InvalidOperationException("AI / BI: read only");
 if(value.HasValue&&(double.IsNaN(value.Value)||Math.Abs(value.Value)>1e12||(Binary(a)&&value!=0&&value!=1)))throw new InvalidOperationException("Invalid Present_Value");
 if(a.ep==null){a.demoValue=value;return;}
 if(a.local!=null&&!a.local.Equals(((IPEndPoint)sock.Client.LocalEndPoint).Address)){sock.Close();sock=Bind(a.local,0,false);}
 uint i=a.id;
 var q=new List<byte>{129,10,0,0,1,4,0,5,++seq,15,12,(byte)(i>>24),(byte)(i>>16),(byte)(i>>8),(byte)i,25,85,62};
 if(!value.HasValue)q.Add(0);
 else if(Binary(a)){q.Add(145);q.Add((byte)value.Value);}
 else{q.Add(68);byte[] f=BitConverter.GetBytes((float)value.Value);if(BitConverter.IsLittleEndian)Array.Reverse(f);q.AddRange(f);}
 q.AddRange(new byte[]{63,73,16});
 if(a.route!=null){q[5]|=32;q.InsertRange(6,a.route);q.Insert(6+a.route.Length,255);}
 q[3]=(byte)q.Count;sock.Client.ReceiveTimeout=1500;sock.Send(q.ToArray(),q.Count,a.ep);
 var sw=Stopwatch.StartNew();
 while(sw.ElapsedMilliseconds<1500){
 try{IPEndPoint e=null;var b=sock.Receive(ref e);if(!e.Equals(a.ep))continue;
 byte[] src;int p=Header(b,ref e,out src);
 if(p<0||p+3>b.Length||!e.Equals(a.ep)||b[p+1]!=seq||!Enumerable.SequenceEqual(src??new byte[0],a.route??new byte[0]))continue;
 if(b[p]==32&&b[p+2]==15)return;
 if((b[p]&240)>=80)throw new Exception("BACnet Error / Reject / Abort: "+BitConverter.ToString(b,p));
 }catch(IndexOutOfRangeException){}catch(SocketException x){if(x.SocketErrorCode!=SocketError.TimedOut)throw;break;}
 }
 throw new TimeoutException("No ACK: verify Present_Value before retrying.");
 }
}
partial class App{

 bool testWizard;
 Dictionary<string,List<PointRef>> catalog=new Dictionary<string,List<PointRef>>();
 volatile int version;
 bool sending;
 Button writeMode,release,smart;
 string Lang(string cn,string en){return english?en:cn;}
 string DeviceId(PointRef a){return a.ep+"|"+a.dev+"|"+BitConverter.ToString(a.route??new byte[0]);}
 string ObjectId(PointRef a){return DeviceId(a)+"|"+a.id;}
 string Arrow(string k){return !Command(k)?"   [W] →   ":"   [R] ←   ";}
 string ActiveKey(){int i=targets.SelectedIndex;return i<0||i>=all.Count?null:all[i];}
 bool BitPoint(string k){return k.EndsWith("故障")||k.EndsWith("报警")||k.EndsWith("启停指令")||k.EndsWith("运行反馈")||k.EndsWith("机组运行");}
 List<PointRef> Mock(int n){
 string[] names={"AI 1   供水温度 °C","AI 2   回水温度 °C","AV 3   IT 热负荷 kW","AI 4   流量 m³/h","AV 5   供水温度 °C","BV 6   水泵 1 运行反馈","AV 7   一次调节阀 开度指令 %","AV 8   回水温度 °C","BV 9   水泵 1 启停指令","AV 10   供水温度 3 °C","AV 11   开度反馈 %","AV 12   流量 m³/h","BV 13   机组运行","AV 14   水泵 1 频率指令 %","AV 15   水泵 2 频率指令 %","BV 16   水泵 2 启停指令"};
 return names.Select((s,j)=>new PointRef{name="Demo "+(n+1)+" / "+s,dev=(uint)(1001+n),demoIndex=j,id=(uint)(((s.StartsWith("AV")?2:s.StartsWith("BV")?5:0)<<22)+j+1)}).ToList();
 }
 void LoadDemo(){
 catalog.Clear();for(int i=0;i<16;i++){
 var d=new PointRef{dev=(uint)(1001+i),id=(uint)((8<<22)+1001+i),name="Demo "+(i+1)+" / "+(1001+i)};
 catalog[DeviceId(d)]=Mock(i);devices.Items.Add(d);}
 devices.SelectedIndex=0;remote.Items.Clear();remote.Items.AddRange(catalog[DeviceId((PointRef)devices.SelectedItem)].ToArray());
 }

 string Normal(PointRef a,int index){
 string s=(a.name??"").Trim().ToLowerInvariant();
 s=Regex.Replace(s,@"^(demo\s*\d+\s*/\s*)","");
 s=Regex.Replace(s,@"\bcdu[\s_-]*0*"+(index+1)+@"(?!\d)","cdu");
 return Regex.Replace(s,@"[\s_.-]","");
 }
 PointRef Match(PointRef src,List<PointRef> choices,int index){
 var options=choices.Where(a=>(a.id>>22)==(src.id>>22)).ToList();string tag=Normal(src,0);
 var byName=options.Where(a=>tag.Length>0&&Normal(a,index)==tag).ToList();
 if(byName.Count==1)return byName[0];
 if(byName.Count>1)return null;
 var identical=options.Where(a=>a.id==src.id&&(tag.Length==0||Normal(a,index).Length==0)).ToList();
 return identical.Count==1?identical[0]:null;
 }
 class Proposal{public string key;public PointRef point;public bool output;public string label;public override string ToString(){return label;}}
 List<Proposal> Plan(int i,List<PointRef> choices){
 var rows=new List<Proposal>();
 foreach(var pair in maps.Where(p=>p.Key.StartsWith(Prefix(0)))){
 string key=Prefix(i)+pair.Key.Substring(Prefix(0).Length);
 PointRef m=Match(pair.Value,choices,i);bool w=!Command(key);
 string error=!all.Contains(key)?Lang("未安装","Not installed"):maps.ContainsKey(key)?Lang("已配对","Already paired"):m==null?Lang("无唯一匹配","No unique match"):
 (!Compatible(key,m)||Conflict(key,m))?Lang("写入冲突","Output conflict"):null;
 rows.Add(new Proposal{key=key,point=error==null?m:null,output=w,label=U(key)+(w?"  [W] →  ":"  [R] ←  ")+(error??m.ToString())});
 }
 return rows;
 }
 void Install(IEnumerable<Proposal> rows){
 foreach(var r in rows){
 if(r.point==null||maps.ContainsKey(r.key))continue;
 if(!Compatible(r.key,r.point)||Conflict(r.key,r.point))continue;
 maps[r.key]=r.point;
 }
 StopSync();RefreshLists();Poll();
 }
 void Template(){
 if(busy||sending||syncing)return;
 var src=maps.Where(p=>p.Key.StartsWith(Prefix(0))).Select(p=>DeviceId(p.Value)).Distinct().ToList();
 if(src.Count!=1||count<2){MessageBox.Show(Lang("需至少两台 CDU。请先把 CDU 01 的点配到同一台控制器。","Use at least two CDUs. Pair CDU 01 to one controller first."));return;}
 bool demo=maps.First(p=>p.Key.StartsWith(Prefix(0))).Value.ep==null;
 var devs=devices.Items.Cast<PointRef>().Where(d=>(d.ep==null)==demo&&!src.Contains(DeviceId(d))).OrderBy(d=>d.dev).ToList();
 if(devs.Count==0){MessageBox.Show(Lang("请先搜索其余控制器，或加载离线演示。","Discover other controllers or load the demo."));return;}
 using(var form=new Form{Text=Lang("CDU 01 智能配对模板","CDU 01 mapping template"),Font=Font,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(968,615),BackColor=bg,ForeColor=fg,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false}){
 var hint=new Label{Text=Lang("核对控制器顺序，再生成预览。仅添加勾选的配对，不执行写入。","Check controller order and preview. Only checked mappings are added. No writes are sent."),Bounds=new Rectangle(15,12,935,34)};
 var grid=new DataGridView{Bounds=new Rectangle(15,50,360,492),AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,BackgroundColor=panel,ForeColor=Color.Black,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
 grid.Columns.Add(new DataGridViewTextBoxColumn{HeaderText="CDU",ReadOnly=true,FillWeight=24,SortMode=DataGridViewColumnSortMode.NotSortable});
 var col=new DataGridViewComboBoxColumn{HeaderText=Lang("目标控制器","Controller"),FillWeight=120,DropDownWidth=495,SortMode=DataGridViewColumnSortMode.NotSortable};
 var opts=new[]{Lang("跳过","Skip")}.Concat(devs.Select((d,j)=>(j+1)+". "+U(d.ToString()))).ToArray();col.Items.AddRange(opts);grid.Columns.Add(col);
 for(int i=1;i<count;i++){int j=grid.Rows.Add((i+1).ToString("00"),opts[i<opts.Length?i:0]);grid.Rows[j].Height=30;}
 var list=new CheckedListBox{Bounds=new Rectangle(385,50,567,492),CheckOnClick=true,IntegralHeight=false,HorizontalScrollbar=true,BackColor=panel,ForeColor=fg};
 var previewBtn=new Button{Bounds=new Rectangle(15,555,190,42),Text=Lang("生成配对预览","Preview matches"),BackColor=C(0x20405a),FlatStyle=FlatStyle.Flat};
 var add=new Button{Bounds=new Rectangle(727,555,225,42),Text=Lang("应用勾选项","Apply checked"),Enabled=false,BackColor=C(0x11665f),FlatStyle=FlatStyle.Flat};
 var cancel=new Button{Bounds=new Rectangle(555,555,150,42),Text=Lang("取消","Cancel"),BackColor=C(0x20405a),FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.Cancel};
 form.Controls.AddRange(new Control[]{hint,grid,list,previewBtn,add,cancel});
 grid.CellValueChanged+=(o,e)=>{list.Items.Clear();add.Enabled=false;};
 grid.CurrentCellDirtyStateChanged+=(o,e)=>{if(grid.IsCurrentCellDirty)grid.CommitEdit(DataGridViewDataErrorContexts.Commit);};
 list.ItemCheck+=(o,e)=>{if(((Proposal)list.Items[e.Index]).point==null)e.NewValue=CheckState.Unchecked;};
 previewBtn.Click+=async(o,e)=>{
 grid.EndEdit();list.Items.Clear();grid.Enabled=previewBtn.Enabled=add.Enabled=false;
 try{
 var ids=grid.Rows.Cast<DataGridViewRow>().Select(row=>Array.IndexOf(opts,(string)row.Cells[1].Value)).ToArray();
 if(ids.Any(x=>x<0)||ids.Where(x=>x>0).Distinct().Count()!=ids.Count(x=>x>0)){hint.Text=Lang("同一控制器不能重复使用。","Select a distinct controller for each CDU.");return;}
 for(int j=0;j<ids.Length;j++){
 if(ids[j]==0)continue;var d=devs[ids[j]-1];string id=DeviceId(d);hint.Text=Lang("读取控制器 ","Reading ")+d;
 if(!catalog.ContainsKey(id)){
 try{var result=await Task.Run(()=>{using(var b=new Bac())return b.Points(d,s=>{if(form.IsDisposed)throw new OperationCanceledException();});});
 if(form.IsDisposed)return;if(result.Count>0)catalog[id]=result;}
 catch(Exception ex){if(form.IsDisposed)return;list.Items.Add(new Proposal{label=d+"  "+ex.Message});continue;}}
 foreach(var r in Plan(j+1,catalog.ContainsKey(id)?catalog[id]:new List<PointRef>()))list.Items.Add(r,r.point!=null);
 }
 hint.Text=Lang("匹配成功 / 总计  ","Matched / total  ")+list.CheckedItems.Count+" / "+list.Items.Count+Lang("    仅复制配对和方向，未安装或冲突的点会跳过。","    Mappings and modes only. Missing or conflicting points are skipped.");
 add.Enabled=list.CheckedItems.Count>0;
 }finally{if(!form.IsDisposed)grid.Enabled=previewBtn.Enabled=true;}
 };
 add.Click+=(o,e)=>{var items=list.CheckedItems.Cast<Proposal>().Where(x=>x.point!=null).ToArray();Install(items);info.Text=Lang("已新增配对 ","Mappings added: ")+items.Length;form.DialogResult=DialogResult.OK;};
 if(testWizard&&demo)form.Shown+=(o,e)=>form.BeginInvoke(new Action(()=>{
 previewBtn.PerformClick();
 using(var b=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));b.Save("template.png");}
 if(add.Enabled)add.PerformClick();else form.Close();
 }));
 form.ShowDialog(this);
 }
 }
 void ExtraTests(){
 var a=units[0];Step(0);double orig=a.q;a.d=50;Step(0);if(a.q>=orig)throw new Exception("return pipe");a.d=100;
 headerS=150;Step(0);if(a.q>=orig)throw new Exception("main");headerS=300;
 a.u=1;Step(0);double low=a.h;a.u=110;Step(0);if(a.h<=low)throw new Exception("UA");
 var k=Prefix(0)+"二次供水温度 1  °C";var dest=Prefix(1)+"二次供水温度 1  °C";
 var p=(PointRef)remote.Items[4];Pair(all.IndexOf(k),p);
 string command=Prefix(0)+"水泵 1  启停指令";
 string valve=Prefix(0)+"一次调节阀  开度指令 %";
 Pair(all.IndexOf(command),(PointRef)remote.Items[8]);
 Pair(all.IndexOf(valve),(PointRef)remote.Items[6]);
 string unitKey=Prefix(0)+"机组运行",speedKey=Prefix(0)+"水泵 1  频率指令 %";
 Pair(all.IndexOf(unitKey),(PointRef)remote.Items[12]);Pair(all.IndexOf(speedKey),(PointRef)remote.Items[13]);
 var plan=Plan(1,Mock(1));Install(plan);
 if(Command(dest)||maps[dest].dev!=1002||plan.Count!=5||Plan(1,Mock(1)).Any(r=>r.point!=null))throw new Exception("template");
 using(var b=new Bac()){b.Write(p,vals[k]);if(b.Value(p,0)!=vals[k])throw new Exception("demo write");b.Write(p,null);}
 testWizard=true;Template();testWizard=false;
 if(!maps.ContainsKey(Prefix(15)+"二次供水温度 1  °C")||maps.Count!=82)throw new Exception("wizard");
 if(Compatible(k,(PointRef)remote.Items[0]))throw new Exception("AI");
 WaitCycle();maps[command].demoValue=0;Poll();WaitCycle();if(units[0].q!=0||units[0].Percent(0)!=65)throw new Exception("commands");
 maps[command].demoValue=1;Poll();WaitCycle();if(units[0].q<=0||live.ContainsKey(k))throw new Exception("wrong direction");
 maps[unitKey].demoValue=0;Poll();WaitCycle();if(a.q!=0||a.Enabled)throw new Exception("unit off");
 maps[unitKey].demoValue=1;maps[speedKey].demoValue=0;Poll();WaitCycle();if(a.q!=0||a.Power!=0)throw new Exception("zero speed");
 maps[speedKey].demoValue=50;Poll();WaitCycle();double half=a.q;if(half<=0||Math.Abs(a.Power-a.p/8)>.001)throw new Exception("half speed");
 maps[speedKey].demoValue=100;Poll();WaitCycle();if(a.q<=half||Math.Abs(a.Power-a.p)>.001)throw new Exception("full speed");
 if(commonLoss<=0||Math.Abs(a.Delta(commonLoss)-(vals[Prefix(0)+"二次供水压力 1  kPa"]-vals[Prefix(0)+"二次回水压力 1  kPa"]))>.001)throw new Exception("dp");
 if(all.Any(z=>z.Contains("Hz")||z.Contains("泵1进水温度")||z.Contains("泵2回水温度")))throw new Exception("removed point");
 StartSync();WaitCycle();if(!live.ContainsKey(k)||p.demoValue!=live[k]||maps[command].demoValue!=1||maps[valve].demoValue!=null)throw new Exception("sensor output");
 targets.SelectedIndex=all.IndexOf(k);targets.TopIndex=all.IndexOf(k)-2;
 }
 void WaitCycle(){var sw=Stopwatch.StartNew();while(polling&&sw.ElapsedMilliseconds<5000){Application.DoEvents();System.Threading.Thread.Sleep(5);}if(polling)throw new Exception("timeout");
 }
}
