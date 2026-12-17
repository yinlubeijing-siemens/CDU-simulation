using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using System.Drawing;
partial class App{
 bool english,us,writing;
 const double btu=3.412141633,hp=1.34102209,gpm=4.40286754,psi=.145037738;
 Button language,scale;
 double inlet=22,full=3000;
 string TempNum(double v){return (us?v*1.8+32:v).ToString("0.0");}
 string FlowNum(double v){return (us?v*gpm:v).ToString("0.0");}
 string HeatNum(double v){return (us?v*btu:v).ToString("0.0");}
 string PumpNum(double v){return (us?v*hp:v).ToString("0.#");}
 string PumpU(){return us?" hp":" kW";}
 double ConvertValue(string k,double v){
 if(!us)return v;
 if(k.EndsWith("°C"))return v*1.8+32;
 if(k.EndsWith("m³/h"))return v*gpm;
 if(k.EndsWith("kPa"))return v*psi;
 if(k.EndsWith("kW"))return v*(k.Contains("泵")?hp:btu);
 return v;
 }
 double Input(NumericUpDown box){double v=(double)box.Value;
 if(!us)return v;
 if(box==cold)return (v-32)/1.8;
 if(box==rating)return v/btu;
 if(box==diam||box==backDia||box==mainS||box==mainR)return v*25.4;
 if(box==pump)return v/hp;
 if(box==ua)return v*1.8/btu;
 return v/psi;
 }
 void SetInput(NumericUpDown box,double value,double lo,double hi,int digits,double factor,double offset=0){
 if(!us){factor=1;offset=0;}
 box.DecimalPlaces=us?2:digits;
 box.Minimum=0;box.Maximum=1000000;
 box.Minimum=(decimal)(lo*factor+offset);box.Maximum=(decimal)(hi*factor+offset);
 box.Increment=us?.1m:digits==0?1:.1m;
 box.Value=Math.Max(box.Minimum,Math.Min(box.Maximum,(decimal)(value*factor+offset)));
 }
 void SetBranch(Unit a){
 SetInput(diam,a.d,25,400,0,1/25.4);SetInput(pump,a.p,1,100,1,hp);
 SetInput(backDia,a.dr,25,400,0,1/25.4);SetInput(ua,a.u,1,2000,0,btu/1.8);SetInput(filter,a.f,0,500,1,psi);
 }
 void Toggle(bool lang){
 if(lang)english=!english;else{
 editing=true;us=!us;
 SetInput(mainS,headerS,50,1600,0,1/25.4);SetInput(mainR,headerR,50,1600,0,1/25.4);
 SetInput(cold,inlet,5,45,1,1.8,32);SetInput(rating,full,1,50000,0,btu);
 SetBranch(units[selected.SelectedIndex]);editing=false;}
 writing=true;try{
 foreach(var pair in textMap.ToArray())if(!pair.Key.IsDisposed)pair.Key.Text=U(pair.Value);
 language.Text=english?"中文":"English";scale.Text=us?(english?"US → SI":"英制 → 公制"):(english?"SI → US":"公制 → 英制");
 Text=english?"FlowLab   |   Data center liquid cooling":"FlowLab   |   数据中心液冷仿真";
 }finally{writing=false;}
 UpdateReading();Invalidate(true);
 }
 Dictionary<Control,string> textMap=new Dictionary<Control,string>();
 void Track(Control c){
 if(!(c is Button||c is Label||c is CheckBox))return;
 textMap[c]=c.Text;
 c.TextChanged+=(o,e)=>{if(writing)return;string original=c.Text;textMap[c]=original;
 if(!us&&!english)return;writing=true;try{c.Text=U(original);}finally{writing=false;}};
 }
 string U(string s){
 if(string.IsNullOrEmpty(s))return s;
 if(us){
 s=s.Replace("40 m³/h","176.1 gpm").Replace("100°C","212°F").Replace("45°C","113°F").Replace("°C","°F").Replace("m³/h","gpm").Replace("kPa","psi").Replace(" mm"," in");
 if(s.Contains("kW/K"))s=s.Replace("kW/K","kBtu/(h·°F)");
 else if(!s.Contains("失联回退"))s=s.Replace("kW",s.Contains("泵")?"hp":"kBtu/h");
 }
 if(!english)return s;
 if(!s.Any(x=>x>=0x4e00&&x<=0x9fff))return s;
 return pattern.Replace(s,m=>words[m.Value]);
 }
 static Dictionary<string,string> words=@"FLOWLAB    /    液冷仿真|FLOWLAB
系统总览|Overview
BACnet 配对|BACnet
CDU 详情|CDU detail
仿真运行|Run
已暂停|Paused
暂停仿真|Pause
继续仿真|Resume
服务器负载|Server load
满载功率|Full load
一次侧入口|Primary inlet
并联台数|CDUs in parallel
支路参数    /    点击机柜看详情|Branch  /  Click a CDU for details
运行中|Running
运行|On
供水总管|Supply main
回水总管|Return main
供水管径|Supply ID
回水管径|Return ID
换热系数|Heat transfer
已新增配对|Mappings added
开始写回|Start writes
停止写回|Stop writes
释放全部 P16|Release all P16
待写入|Not sent
命令读取|Command input
传感器及反馈写回|Sensor and feedback output
确认发送值|Last acknowledged value
写回中|Writing
已停止|Stopped
手动控制与命令输入|Manual and BACnet controls
命令优先，失联恢复手动值|BACnet commands override manual values
按点类型自动配对|Direction by point type
命令与传感器|Commands and sensors
写入当前值|Write current
释放优先级 16|Release P16
智能配对 · CDU 01|CDU 01 template
周期读取|Poll
单次写入并回读|Write once and verify
BACnet 使用公制|BACnet uses SI
解除配对不会撤销写入|Unpairing does not release commands
内径|Pipe ID
单泵功率|Pump
换热 UA|UA
压降基准流量为|Reference flow  
将参数和启停应用到全部机组|Apply branch settings to all
重置水温与趋势历史|Reset water and history
二次侧并联回路|Secondary loop
IT 热负荷|IT load
总供水温度|Supply temp
总回水温度|Return temp
总流量|Total flow
总换热量|Heat transfer
换热量|Heat
停机|Off
IT  服务器|IT racks
二次侧温差|Secondary ΔT
无循环流量，热量在系统内累积|No flow. Heat is accumulating.
已达到 212°F 模型上限|212°F model limit reached
已达到 100°C 模型上限|100°C model limit reached
回水超过 45°C|Return above 45°C
回水超过 113°F|Return above 113°F
机柜读数为出水温度与流量|CDU outlet temperature & flow
数据点  /  拖入图表或双击|Points  /  Drag or double-click
最近 300 仿真秒   ·   各曲线独立纵轴   ·   点击 × 移除|Last 300 s   ·   Independent axes   ·   Click × to remove
导出 CSV|Export CSV
清空曲线|Clear chart
从左侧拖入数据点|Drag points here
暂无读数|No data
现在|Now
网卡|NIC
目标 IPv4|Target IP
端口|port
独占端口（兼容模式）|Exclusive port
选择网卡|Select NIC
等待搜索设备|Search for devices
系统默认|System default
搜索设备|Discover
读取数据点|Read points
搜索诊断|Diagnostics
加载离线演示|Offline demo
刷新网卡|Refresh NICs
选择与控制器相连的网卡后搜索，也可输入设备 IP 单播。默认共享端口，允许与其他客户端同时运行。|Select a network adapter or enter a device IP. Shared port is enabled by default.
BACnet 数据点    /    向右拖动|BACnet points   /   Drag to the right
放到目标行配对    /    再次拖入可替换|Drop on a target to pair or replace
已配对|Paired
选中右侧行查看读数|Select a target for readings
解除配对|Unpair
用 IT 热负荷配对值驱动仿真（kW，失联回退到滑块）|Drive IT load from BAC (kW input, slider on timeout)
只读   /   输入按公制   /   在 Live Trend 中选择 BAC 前缀点|Read only   /   BAC inputs use SI   /   Choose BAC points in Live Trend
未配对|Unpaired
等待读数或通信超时|Waiting or timed out
离线演示   ·   读数由程序生成|Offline demo   ·   Simulated readings
演示|Demo
请先搜索并选择设备|Discover and select a device first
读取中…|Reading…
正在等待 I-Am…|Waiting for I-Am…
已选择|Selected
发现|Found
台设备，请选择后读取数据点|devices. Select one and read points.
未收到 I-Am。请查看搜索诊断，确认网卡与端口，或输入控制器 IP 后再搜索。|No I-Am. Check Diagnostics, adapter and port, or enter a device IP.
已读取|Read
个支持的点（检查前 1024 个对象，超时可能缺项）|points (first 1024 objects checked, timeouts may omit points)
读取对象|Reading object
请先搜索设备。|Run discovery first.
请输入 IPv4 地址|Enter an IPv4 address
无法读取 Object_List，请检查设备响应|Cannot read Object_List. Check the device.
本机|Local
独占|Exclusive
共享|Shared
监听端口失败|Port bind failed
，只能接收单播回复。|. Unicast replies only.
发送端|Source
，同时监听 UDP|, listening on UDP
，收到 I-Am|, received I-Am
，去重后|, unique devices
请检查端口是否被独占、所选网卡是否在线。|Check port availability and NIC status.
网络|Network
BAC 输入|BAC input
返回总览|Back
机组详情|Details
上一台|Previous
下一台|Next
导入设备清单|Import config
导出设备清单|Export config
设备配置    /    0 表示不安装|Equipment  /  0 = absent
一次侧|Primary
二次侧|Secondary
一次供水温度|Pri. supply temp
一次回水温度|Pri. return temp
一次供水压力|Pri. supply pressure
一次回水压力|Pri. return pressure
一次流量|Pri. flow
二次供水温度|Sec. supply temp
二次回水温度|Sec. return temp
二次供水压力|Sec. supply pressure
二次回水压力|Sec. return pressure
二次流量|Sec. flow
过滤器进水压力|Filter inlet pressure
过滤器回水压力|Filter return pressure
泵1进水温度|P1 inlet temp
泵1回水温度|P1 return temp
泵1进水压力|P1 inlet pressure
泵1回水压力|P1 return pressure
泵2进水温度|P2 inlet temp
泵2回水温度|P2 return temp
泵2进水压力|P2 inlet pressure
泵2回水压力|P2 return pressure
供回水压差|Sec. differential P
漏液检测|Leak sensor
循环水泵|Circulation pumps
一次调节阀|Primary valve
二次隔离阀|Isolation valve
报警|Alarm
机组运行|Unit running
启停指令|Run command
运行反馈|Run status
频率|Frequency
功率|Power
故障|Fault
开度指令|Command
开度反馈|Position
配置后共|Points
个点| 
待应用|Pending
已生效|Applied
应用到当前 CDU|Apply to this CDU
复制设备配置到全部机组|Copy equipment to all CDUs
已导出已生效的设备清单|Active config exported
仿真控制   /   不向现场设备写入|Simulation only  /  No device writes
机组使能|Enable
水泵功率按单台设置，停泵或关隔离阀可断流。|Power per pump. Close the valve to stop flow.
选中点加入趋势|Add to trend
定位到 BACnet 配对|Locate BACnet target
二次侧水路|Secondary circuit
循环运行|Flowing
无流量|No flow
板式换热|Plate HX
一次阀|Pri. valve
一次侧直通|No primary valve
隔离阀|Valve
未配置水泵|No pump fitted
待更新|Waiting
供水温度|Supply temp
回水温度|Return temp
供水|Supply
回水|Return
水泵|Pump
泵|Pump
过滤器|Filter
流量|Flow
设备|Device
台。|.
台|units
数据点|Points
仿真值|Sim
BAC 值|BAC".Split('\n').Select(v=>v.TrimEnd('\r').Split('|')).ToDictionary(x=>x[0],x=>x[1]);
 static Regex pattern=new Regex(string.Join("|",words.Keys.OrderByDescending(x=>x.Length).Select(Regex.Escape)),RegexOptions.Compiled);
}
