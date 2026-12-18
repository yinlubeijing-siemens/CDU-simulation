using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class App{
 bool syncing;
 Label exchange;
 Button releaseAll;
 Dictionary<string,PointRef> pending=new Dictionary<string,PointRef>();
 bool Command(string k){return k.EndsWith("机组运行")||k.EndsWith("频率指令 %")||k.EndsWith("启停指令")||k.EndsWith("开度指令 %");}
 bool Compatible(string k,PointRef p){
 return (Command(k)||Bac.Writable(p))&&(!Bac.Binary(p)||BitPoint(k));
 }
 bool Conflict(string k,PointRef p){
 return maps.Any(x=>x.Key!=k&&ObjectId(x.Value)==ObjectId(p)&&(!Command(x.Key)||!Command(k)));
 }
 void ApplyCommands(){
 for(int i=0;i<count;i++){
 Unit a=units[i];double run;
 a.commands[6]=live.TryGetValue(Prefix(i)+"机组运行",out run)?(double?)run:null;
 if(selected.SelectedIndex==i&&!editing){editing=true;enabled.AutoCheck=!a.commands[6].HasValue;enabled.ForeColor=enabled.AutoCheck?fg:mint;enabled.Text=enabled.AutoCheck?"运行":"BAC";enabled.Checked=a.Enabled;editing=false;}
 for(int j=0;j<2;j++){
 string p=Prefix(i);double x;
 a.commands[j]=live.TryGetValue(p+"水泵 "+(j+1)+"  启停指令",out x)?(double?)x:null;
 a.commands[4+j]=live.TryGetValue(p+"水泵 "+(j+1)+"  频率指令 %",out x)?(double?)x:null;
 a.commands[j+2]=live.TryGetValue(p+equipment[10+j]+"  开度指令 %",out x)?(double?)x:null;
 if(page!=3||current!=i||filling)continue;
 filling=true;
 master.AutoCheck=!a.commands[6].HasValue;master.ForeColor=master.AutoCheck?fg:mint;master.Checked=a.Enabled;
 speedBox[j].Enabled=j<a.device[9]&&!a.commands[4+j].HasValue;
 if(speedBox[j].Value!=(decimal)a.Speed(j))speedBox[j].Value=(decimal)a.Speed(j);
 motors[j].AutoCheck=!a.commands[j].HasValue;motors[j].ForeColor=motors[j].AutoCheck?fg:mint;
 motors[j].Checked=a.Request(j);
 position[j].Enabled=a.device[10+j]>0&&!a.commands[2+j].HasValue;
 decimal v=(decimal)a.Percent(j);if(position[j].Value!=v)position[j].Value=v;
 filling=false;
 }
 }
 }
 void MappingControls(Panel p){
 writeMode=B(p,0,613,148,"开始写回",()=>{if(syncing)StopSync();else StartSync();});
 release=B(p,156,613,142,"释放优先级 16",()=>ReleaseOutputs(false));
 releaseAll=B(p,306,613,152,"释放全部 P16",()=>ReleaseOutputs(true));
 smart=B(p,466,613,187,"智能配对 · CDU 01",()=>Template());
 exchange=L(p,667,617,493,"");
 L(p,0,654,1150,"  [R] 命令读取     [W] 传感器及反馈写回    ·    ACK = 确认发送值    ·    BACnet 使用公制");
 FormClosing+=(o,e)=>{StopSync();};
 }
 void StopSync(){
 syncing=false;version++;
 if(writeMode==null)return;
 writeMode.Text="开始写回";writeMode.BackColor=C(0x11665f);
 exchange.Text="已停止";ModeButtons();
 }
 void ModeButtons(){
 if(writeMode==null)return;var key=ActiveKey();
 writeMode.Enabled=!sending&&(syncing||(!paused&&maps.Keys.Any(k=>!Command(k))));
 release.Enabled=!syncing&&!sending&&!polling&&key!=null&&maps.ContainsKey(key)&&pending.ContainsKey(ObjectId(maps[key]));
 releaseAll.Enabled=!syncing&&!sending&&!polling&&pending.Count>0;
 smart.Enabled=!syncing&&!sending;
 }
 bool ConfirmTargets(string text,IEnumerable<string> rows){
 using(var form=new Form{Text="FlowLab   /   BACnet",BackColor=bg,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(825,463),Font=Font}){
 var title=new Label{Text=text,ForeColor=fg,Bounds=new Rectangle(14,10,798,68)};
 var list=new ListBox{BackColor=panel,ForeColor=fg,HorizontalScrollbar=true,Bounds=new Rectangle(15,82,795,310)};
 list.Items.AddRange(rows.ToArray());
 var ok=new Button{Text=Lang("确认","Confirm"),DialogResult=DialogResult.OK,Bounds=new Rectangle(659,403,150,40)};
 var no=new Button{Text=Lang("取消","Cancel"),DialogResult=DialogResult.Cancel,Bounds=new Rectangle(501,403,147,40)};
 form.Controls.AddRange(new Control[]{title,list,no,ok});form.CancelButton=no;form.AcceptButton=no;
 return form.ShowDialog(this)==DialogResult.OK;
 }}
 void StartSync(){
 if(paused||sending||syncing)return;
 var send=maps.Where(x=>!Command(x.Key)).ToList();if(send.Count==0)return;
 if(send.Any(x=>x.Value.ep!=null)&&!ConfirmTargets(
 Lang("请核对以下控制器点和单位。按公制、优先级 16 周期写入仿真值，可能影响现场设备。仅限授权测试点。停止不会释放已写入的值。","Review targets and units. Repeated SI writes at priority 16 may affect equipment. Use authorized test points only. Stopping does not release values."),
 send.Select(x=>(x.Value.ep==null?"Demo":x.Value.ep.ToString())+"   "+(english?pattern.Replace(x.Key,m=>words[m.Value]):x.Key)+"  →  "+x.Value)))return;
 syncing=true;version++;writeMode.Text="停止写回";writeMode.BackColor=C(0xa04c25);exchange.Text="写回中";ModeButtons();Poll();
 }
 async void ReleaseOutputs(bool allTargets){
 if(syncing||sending||polling)return;
 string k=ActiveKey();
 var set=pending.Values.Where(a=>allTargets||(k!=null&&maps.ContainsKey(k)&&ObjectId(maps[k])==ObjectId(a))).ToArray();
 if(set.Length==0||!ConfirmTargets(Lang("向以下点发送 NULL 释放优先级 16。请先确认该优先级仍由本程序使用。","Release priority 16 with NULL. Verify the slot still belongs to FlowLab."),set.Select(a=>a+"   "+a.ep)))return;
 sending=true;ModeButtons();int failures=0;
 try{foreach(var a in set){
 try{await Task.Run(()=>{using(var b=new Bac())b.Write(a,null);});pending.Remove(ObjectId(a));
 foreach(var x in maps.Where(x=>ObjectId(x.Value)==ObjectId(a)))live.Remove(x.Key);}
 catch(Exception ex){info.Text=ex.Message;failures++;}
 }}finally{sending=false;exchange.Text="P16  ACK "+(set.Length-failures)+" / "+set.Length;UpdateReading();}
 }
 async void Poll(){
 if(polling||sending||maps.Count==0)return;
 int rev=version;polling=true;
 try{
 var inputs=maps.Where(x=>Command(x.Key)).ToArray();
 if(inputs.Length>0){
 var got=await Task.Run(()=>{var r=new Dictionary<string,double>();using(var b=new Bac()){
 foreach(var x in inputs){if(version!=rev)break;
 try{var v=b.Value(x.Value,0);
 if(v.HasValue&&(BitPoint(x.Key)?v==0||v==1:v>=0&&v<=100))r[x.Key]=v.Value;
 }catch(Exception){}}
 }return r;});
 if(version!=rev)return;
 foreach(var x in inputs){live.Remove(x.Key);if(got.ContainsKey(x.Key))live[x.Key]=got[x.Key];}
 }
 Step(0);if(!syncing||paused||rev!=version)return;
 foreach(var k in maps.Keys.Where(x=>!Command(x)&&(!vals.ContainsKey(x)||double.IsNaN(vals[x]))))live.Remove(k);
 var jobs=maps.Where(x=>!Command(x.Key)&&vals.ContainsKey(x.Key)&&!double.IsNaN(vals[x.Key]))
 .Select(x=>new {Key=x.Key,Point=x.Value,Val=vals[x.Key]}).ToArray();
 int success=0;
 using(var bac=new Bac()){
 foreach(var job in jobs){
 if(rev!=version||!syncing||paused)break;
 pending[ObjectId(job.Point)]=job.Point;
 try{
 await Task.Run(()=>bac.Write(job.Point,job.Val));
 if(maps.ContainsKey(job.Key)&&maps[job.Key]==job.Point)live[job.Key]=job.Val;
 success++;
 }catch(Exception ex){
 live.Remove(job.Key);StopSync();info.Text=Lang("写回未确认，已停止。","No ACK. Writes stopped. ")+job.Point+"  "+ex.Message;break;
 }
 }}
 if(rev==version)exchange.Text="写回中   ACK "+success+" / "+jobs.Length+"    RX "+inputs.Count(x=>live.ContainsKey(x.Key))+" / "+inputs.Length;
 }catch(Exception ex){StopSync();info.Text=ex.Message;}
 finally{polling=false;UpdateReading();}
 }
}
