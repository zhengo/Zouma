using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Globalization;

internal static class Updates {
 public const string Releases="https://github.com/zhengo/Zouma/releases";
 public static readonly Version Current=typeof(Updates).Assembly.GetName().Version;
 public static bool Available(Version published){
  var info=(System.Reflection.AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(typeof(Updates).Assembly,typeof(System.Reflection.AssemblyInformationalVersionAttribute));
  return published>Current||published==Current&&info?.InformationalVersion?.StartsWith(Current.ToString(3)+"-preview",StringComparison.Ordinal)==true;
 }
 static string FileAt(string root,string key)=>Path.Combine(root,"update-"+key+".txt");
 public static bool Enabled(string root){
  try{return File.ReadAllText(FileAt(root,"opt-in"))=="1";}catch(FileNotFoundException){return true;}catch{return false;}
 }
 public static void Set(string root,bool yes)=>File.WriteAllText(FileAt(root,"opt-in"),yes?"1":"0");
 public static bool BeginDay(string root,DateTime utc){
  try{
   if(!Enabled(root))return false;
   var path=FileAt(root,"last");
   if(File.Exists(path)&&long.TryParse(File.ReadAllText(path),out var ticks)&&ticks>=0&&ticks<=utc.Ticks&&utc.Ticks-ticks<TimeSpan.TicksPerDay)return false;
   File.WriteAllText(path,utc.Ticks.ToString(CultureInfo.InvariantCulture));return true;
  }catch{return false;}
 }
 public static Version Parse(Uri dest){
  if(dest==null)throw new InvalidDataException();
  var u=new Uri(new Uri(Releases+"/latest"),dest);
  var m=Regex.Match(u.AbsoluteUri,@"\Ahttps://github\.com/zhengo/Zouma/releases/tag/(?:windows/|windows-|windows%2[Ff])?v([0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5})\z");
  if(!m.Success||!Version.TryParse(m.Groups[1].Value,out var v)||v.ToString()!=m.Groups[1].Value)throw new InvalidDataException();
  return new Version(v.Major,v.Minor,v.Build,0);
 }
 public static async Task<Version> Latest()=>(await ReleaseFeed.Latest().ConfigureAwait(false)).Version;
 public static void Bind(Window w,string root,ReleaseFeed.Release target=null){
  var opt=(CheckBox)w.FindName("UpdateOpt");
  var check=(Button)w.FindName("CheckUpdate");
  var open=(Button)w.FindName("ShowRelease");
  var install=(Button)w.FindName("InstallUpdate");
  var status=(TextBlock)w.FindName("UpdateState");
  ((TextBlock)w.FindName("CurrentBuild")).Text=Ui.T("ZOUMA709")+Current.ToString(3);
  void State(string msg){status.Text=msg;}
  bool installing=false;
  w.Closing+=(s,e)=>{if(installing)e.Cancel=true;};
  void Display(ReleaseFeed.Release found){
   target=found!=null&&Available(found.Version)?found:null;
   install.Visibility=target?.Package==null?Visibility.Collapsed:Visibility.Visible;
   open.Content=Ui.T(target==null?"Releases":"ViewRelease");
   if(found==null)return;
   State(target==null?Ui.T("NoUpdateNeededLatestGitHubRelease")+found.Version.ToString(3)+Ui.T("Period"):
    Ui.T("NewVersion")+found.Version.ToString(3)+Ui.T(target.Package==null?"UpdateManualOnly":"UpdateOffer"));
  }
  opt.IsChecked=Enabled(root);
  opt.Click+=(s,e)=>{
   try{Set(root,opt.IsChecked==true);State(Enabled(root)?Ui.T("EnabledChecksAtStartupAtMost"):Ui.T("AutomaticChecksDisabledYouCanStill"));}
   catch{opt.IsChecked=Enabled(root);State(Ui.T("CannotSavePreferencesCheckProfilePermissions"));}
  };
  open.Click+=(s,e)=>{try{Process.Start(new ProcessStartInfo(target?.Page??Releases){UseShellExecute=true});}catch{State(Ui.T("CannotOpenBrowserVisit")+Releases);}};
  Display(target);
  check.Click+=async(s,e)=>{
   check.IsEnabled=false;open.IsEnabled=false;Display(null);
   State(Ui.T("CheckingGitHubReleases"));
   try{Display(await Task.Run(ReleaseFeed.Latest));}
   catch{State(Ui.T("CannotCheckNowTryAgainLater"));}
   finally{check.IsEnabled=open.IsEnabled=true;}
  };
  install.Click+=async(s,e)=>{
   if(installing||target?.Package==null||!check.IsEnabled)return;
   var chosen=target;
   installing=true;
   ((FrameworkElement)w.Content).IsEnabled=false;
   State(Ui.F("UpdateProgress",0));
   try{
    var progress=new Progress<int>(n=>{if(installing)State(n>100?Ui.T("UpdateVerifying"):Ui.F("UpdateProgress",n));});
    await Task.Run(()=>Upgrade.Prepare(chosen,progress));
   }catch(Exception ex){
    installing=false;((FrameworkElement)w.Content).IsEnabled=true;
    install.Visibility=Visibility.Collapsed;
    State(Ui.T(ex is System.IO.InvalidDataException?"UpdateInvalid":"UpdateFailed"));return;
   }
   installing=false;
   var owner=w.Owner;
   w.Close();
   _=owner.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>owner.Close()));
  };
 }

#if CHECKS
 public static void Check(string root){
  Directory.CreateDirectory(root);
  DateTime t=DateTime.UtcNow;
  if(!Enabled(root))throw new Exception("fresh profile should remind");
  Set(root,true);
  if(!BeginDay(root,t)||BeginDay(root,t.AddHours(23))||!BeginDay(root,t.AddHours(24)))throw new Exception("daily");
  Set(root,false);if(Enabled(root)||BeginDay(root,t.AddDays(3)))throw new Exception("opt-out");Set(root,true);if(!BeginDay(root,t.AddDays(3)))throw new Exception("resume");
  Version Read(string s)=>Parse(new Uri(s,UriKind.RelativeOrAbsolute));
  if(Read("/zhengo/Zouma/releases/tag/windows/v0.11.2")!=new Version(0,11,2,0))throw new Exception("platform tag");
  if(Available(new Version(0,10,0,0))||Available(new Version(0,11,0,0))||Available(Current)||Available(new Version(0,11,2,0))||!Available(new Version(0,12,1,0)))throw new Exception("stable ordering");
  if(Read("/zhengo/Zouma/releases/tag/v0.11.0")<=Read(Releases+"/tag/v0.9.9")||
     Read(Releases+"/tag/v0.12.0")<=Read(Releases+"/tag/v0.11.9"))throw new Exception("version");
  foreach(var s in new[]{Releases+"/tag/v0.11.0-beta","https://example.org/zhengo/Zouma/releases/tag/v1.0.0",Releases+"/tag/v1.0.0?x=1","/other/Zouma/releases/tag/v1.0.0"}){
   try{Read(s);throw new Exception("unsafe URL");}catch(InvalidDataException){}
  }
 }
#endif
}
partial class Quick {
 internal void Updated()=>Hint(Ui.F("UpdateReady",Updates.Current.ToString(3)));
 public void EnableReminder(){
  window.ContentRendered+=async(s,e)=>{
   if(!Updates.BeginDay(db.Root,DateTime.UtcNow))return;
   try{
    var offer=await Task.Run(ReleaseFeed.Latest);
    var v=offer.Version;
    if(!Updates.Available(v)||!Updates.Enabled(db.Root)||!window.IsLoaded)return;
    var strip=C<Border>("UpdateStrip");
    B("UpdateLink").Content=Ui.T("ZOUMA709")+v.ToString(3)+Ui.T("AvailableViewDownload");
    On("UpdateLink",()=>Desk.Settings(window,db,msg=>{UpdateStorage();Hint(msg);},false,offer));
    On("UpdateHide",()=>strip.Visibility=Visibility.Collapsed);
    strip.Visibility=Visibility.Visible;
   }catch{/* Background checks never interrupt CAD operations. */}
  };
 }
}
