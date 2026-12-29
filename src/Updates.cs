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
  var m=Regex.Match(u.AbsoluteUri,@"\Ahttps://github\.com/zhengo/Zouma/releases/tag/v([0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5})\z");
  if(!m.Success||!Version.TryParse(m.Groups[1].Value,out var v)||v.ToString()!=m.Groups[1].Value)throw new InvalidDataException();
  return new Version(v.Major,v.Minor,v.Build,0);
 }
 // Read only the official release redirect. Neither follow it nor execute downloaded content.
 public static async Task<Version> Latest(){
  using(var h=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false})
  using(var client=new HttpClient(h){Timeout=TimeSpan.FromSeconds(9)}){
   client.DefaultRequestHeaders.UserAgent.ParseAdd("Zouma/"+Current.ToString(3));
   client.DefaultRequestHeaders.CacheControl=new System.Net.Http.Headers.CacheControlHeaderValue{NoCache=true};
   using(var req=new HttpRequestMessage(HttpMethod.Head,Releases+"/latest"))
   using(var resp=await client.SendAsync(req,HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false)){
    int status=(int)resp.StatusCode;
    if(status!=302&&status!=301&&status!=303&&status!=307&&status!=308)throw new InvalidDataException();
    return Parse(resp.Headers.Location);
   }
  }
 }
 public static void Open(Version v){
  string url=v==null?Releases:Releases+"/tag/v"+v.ToString(3);
  Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
 }
 public static void Bind(Window w,string root){
  var opt=(CheckBox)w.FindName("UpdateOpt");
  var check=(Button)w.FindName("CheckUpdate");
  var open=(Button)w.FindName("ShowRelease");
  var status=(TextBlock)w.FindName("UpdateState");
  void State(string msg){status.Text=msg;}
  Version target=null;
  opt.IsChecked=Enabled(root);
  opt.Click+=(s,e)=>{
   try{Set(root,opt.IsChecked==true);State(Enabled(root)?Ui.T("EnabledChecksAtStartupAtMost"):Ui.T("AutomaticChecksDisabledYouCanStill"));}
   catch{opt.IsChecked=Enabled(root);State(Ui.T("CannotSavePreferencesCheckProfilePermissions"));}
  };
  open.Click+=(s,e)=>{try{Open(target);}catch{State(Ui.T("CannotOpenBrowserVisit")+Releases);}};
  check.Click+=async(s,e)=>{
   check.IsEnabled=false;open.IsEnabled=false;
   State(Ui.T("CheckingGitHubReleases"));
   try{
    var found=await Task.Run(Latest);
    target=Available(found)?found:null;
    State(target!=null?Ui.T("NewVersion")+found.ToString(3)+Ui.T("AvailableReviewChangesBeforeDownloading"):Ui.T("NoUpdateNeededLatestGitHubRelease")+found.ToString(3)+Ui.T("Period"));
   }catch{target=null;State(Ui.T("CannotCheckNowTryAgainLater"));}
   finally{open.Content=target==null?Ui.T("Releases"):Ui.T("ViewRelease");check.IsEnabled=open.IsEnabled=true;}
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
  if(Available(new Version(0,10,0,0))||!Available(new Version(0,11,0,0))||!Available(new Version(0,12,0,0)))throw new Exception("preview ordering");
  if(Read("/zhengo/Zouma/releases/tag/v0.11.0")<=Read(Releases+"/tag/v0.9.9")||
     Read(Releases+"/tag/v0.12.0")<=Read(Releases+"/tag/v0.11.9"))throw new Exception("version");
  foreach(var s in new[]{Releases+"/tag/v0.11.0-beta","https://example.org/zhengo/Zouma/releases/tag/v1.0.0",Releases+"/tag/v1.0.0?x=1","/other/Zouma/releases/tag/v1.0.0"}){
   try{Read(s);throw new Exception("unsafe URL");}catch(InvalidDataException){}
  }
 }
#endif
}
partial class Quick {
 public void EnableReminder(){
  window.ContentRendered+=async(s,e)=>{
   if(!Updates.BeginDay(db.Root,DateTime.UtcNow))return;
   try{
    var v=await Task.Run(Updates.Latest);
    if(!Updates.Available(v)||!Updates.Enabled(db.Root)||!window.IsLoaded)return;
    var strip=C<Border>("UpdateStrip");
    B("UpdateLink").Content=Ui.T("ZOUMA709")+v.ToString(3)+Ui.T("AvailableViewDownload");
    On("UpdateLink",()=>Updates.Open(v));
    On("UpdateHide",()=>strip.Visibility=Visibility.Collapsed);
    strip.Visibility=Visibility.Visible;
   }catch{/* Background checks never interrupt CAD operations. */}
  };
 }
}
