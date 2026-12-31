#if UPDATE_TRIAL
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class UpgradeTrial {
 public static string Home=>Environment.GetEnvironmentVariable("ZOUMA_TRIAL")??throw new InvalidOperationException();
 public static string Key=>Path.GetFileName(Home);
 static string Mode=>File.ReadAllText(Path.Combine(Home,"mode.txt")).Trim();
 public static void Log(string s)=>File.AppendAllText(Path.Combine(Home,"trial.log"),s+"\n");
 public class Feed:HttpMessageHandler{
  protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken cancel){
   string host=req.RequestUri.Host;
   Log("GET "+host);
   if(host=="api.github.com")return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(File.ReadAllText(Path.Combine(Home,"release.json")))});
   if(host=="github.com"){
    var r=new HttpResponseMessage(HttpStatusCode.Found);
    r.Headers.Location=new Uri(Mode=="redirect"?"https://invalid.example/simulation":"https://release-assets.githubusercontent.com/simulation");return Task.FromResult(r);
   }
   if(host!="release-assets.githubusercontent.com")throw new InvalidDataException();
   var bytes=File.ReadAllBytes(Path.Combine(Home,"package.zip"));
   if(Mode=="corrupt")bytes[100]^=1;
   return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(bytes)});
  }
 }
 static void Click(Window w,string id)=>((Button)w.FindName(id)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 static void Shot(Window w){
  w.UpdateLayout();
  var v=(FrameworkElement)w.Content;
  var b=new RenderTargetBitmap((int)Math.Ceiling(v.ActualWidth),(int)Math.Ceiling(v.ActualHeight),96,96,PixelFormats.Pbgra32);
  b.Render(v);var e=new PngBitmapEncoder();e.Frames.Add(BitmapFrame.Create(b));
  using(var f=File.Create(Path.Combine(Home,"offer.png")))e.Save(f);
 }
 public static void Attach(Quick q,string[] args){
  var w=q.window;
  if(Mode=="rollback"&&Upgrade.Restart(args)){Log("Simulated startup failure");Environment.Exit(12);}
  w.ShowActivated=false;w.Opacity=0;w.ShowInTaskbar=false;
  EventManager.RegisterClassHandler(typeof(Window),FrameworkElement.LoadedEvent,new RoutedEventHandler((o,e)=>{
   if(o is Window win&&o==e.OriginalSource){win.Opacity=0;win.ShowInTaskbar=false;}
  }));
  w.ContentRendered+=(s,e)=>w.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(async()=>{
   Log("START "+Updates.Current.ToString(3)+" "+string.Join(" ",args)+" platform="+((ComboBox)w.FindName("Platform")).SelectedIndex);
   if(args.Length!=0){
    if(Upgrade.Restart(args)){
     for(int t=0;t<200;t++){
      await Task.Delay(100);
      var file=Path.Combine(Path.GetDirectoryName(typeof(Upgrade).Assembly.Location),".ZoumaUpdates",args[1],"result.txt");
      if(File.Exists(file)&&File.ReadAllText(file).Contains("UpdateDone"))break;
     }
    }
    Log("END "+args[0]);w.Close();return;
   }
   var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(160)};
   int step=0,ticks=0;
   timer.Tick+=(a,b)=>{
    var owner=w.OwnedWindows.Cast<Window>().FirstOrDefault();
    if(owner==null)return;
    var install=(Button)owner.FindName("InstallUpdate");
    var check=(Button)owner.FindName("CheckUpdate");
    var state=(TextBlock)owner.FindName("UpdateState");
    if(++ticks>290){Log("TIMEOUT "+state.Text);timer.Stop();owner.Close();return;}
    if(step==0){
     if(Mode=="banner"){if(!install.IsVisible)throw new InvalidOperationException("banner");step=1;return;}
     Click(owner,"Updates");Click(owner,"CheckUpdate");step=1;return;
    }
    if(step==1&&check.IsEnabled){
     Log("OFFER "+state.Text);
     if(!install.IsVisible){timer.Stop();owner.Close();return;}
     Shot(owner);step=2;Click(owner,"InstallUpdate");return;
    }
    if(step==2&&install.IsEnabled){
     Log("BLOCKED "+state.Text);timer.Stop();owner.Close();
    }
   };
   if(Mode=="banner"){
    for(int i=0;i<100&&!((Button)w.FindName("UpdateLink")).IsVisible;i++)await Task.Delay(80);
    timer.Start();Click(w,"UpdateLink");
   }else{timer.Start();Click(w,"Settings");}
   timer.Stop();if(step!=2||File.ReadAllText(Path.Combine(Home,"trial.log")).Contains("BLOCKED"))w.Close();
  }));
 }
}
#endif
