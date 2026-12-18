using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Threading;
using System.Diagnostics;
using System.Linq;
partial class App {
 public void PreviewWeek(){
 paused=true;Show();hist.Clear();lines.Clear();for(int i=0;i<6;i++)lines.Add(S(i));
 var keys=lines.ToArray();
 for(int i=0;i<History.Week+3601;i++){
 double daily=Math.Sin((i%86400)/86400.0*Math.PI*2);
 double l=1750+440*daily+80*Math.Sin(i*.00053)+(i>330000?310:0);
 hist.Put(keys[0],23.8+.65*daily+.07*Math.Cos(i*.00087));
 hist.Put(keys[1],23.8+.65*daily+l/273+(i==230713?7:0));
 hist.Put(keys[2],218+16*daily+5*Math.Sin(i*.00045));
 hist.Put(keys[3],l+12);hist.Put(keys[4],l);hist.Put(keys[5],5.5+1.6*daily);
 hist.Next(true);
 }
 ShowPage(1);WaitPlot();
 Range(5);WaitPlot();
 if(curves.Length!=6||curves[1].max<34||plotEnd!=608401||hist.First!=3601)throw new Exception("peak or range");
 Console.WriteLine("Peak "+curves[1].max+" at history start "+hist.First);
 var clock=Stopwatch.StartNew();
 for(int i=0;i<12;i++){RefreshTrend(false);WaitPlot();}
 Console.WriteLine("6 traces x 604800 samples, average ms per refresh "+clock.ElapsedMilliseconds/12);
 Range(1);WaitPlot();back.PerformClick();WaitPlot();if(plotEnd!=sec-3600)throw new Exception("pan");
 follow.PerformClick();WaitPlot();if(plotEnd!=sec)throw new Exception("follow");
 lines.RemoveRange(3,3);Range(5);WaitPlot();
 for(int j=0;j<2;j++){
 if(j==1){Toggle(true);Toggle(false);}
 Application.DoEvents();using(var b=new Bitmap(1200,764)){Controls[0].DrawToBitmap(b,new Rectangle(0,0,1200,764));b.Save("week"+j+".png");}
 }
 Close();
 }
 void WaitPlot(){var sw=Stopwatch.StartNew();while(painting&&sw.ElapsedMilliseconds<5000){Application.DoEvents();Thread.Sleep(1);}if(painting||hist.Warning!=null)throw new Exception("render "+hist.Warning);Application.DoEvents();}
}
class WeekPlotTest{
 [STAThread]public static int Main(){try{Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);using(var a=new App())a.PreviewWeek();Console.WriteLine("Week plot PASS");return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}
}
