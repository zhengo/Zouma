using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Diagnostics;

internal static class ReleaseFeed {
 internal sealed class Asset {
  public string name{get;set;}
  public string digest{get;set;}
  public string browser_download_url{get;set;}
  public string state{get;set;}
  public long size{get;set;}
 }
 internal sealed class Release {
  public string tag_name{get;set;}
  public bool? draft{get;set;}
  public bool? prerelease{get;set;}
  public Asset[] assets{get;set;}
  internal Version Version;
  internal Asset Package;
  internal string Page=>Updates.Releases+"/tag/"+tag_name;
 }
 internal static string Hash(string file){
  using(var stream=File.OpenRead(file))using(var sha=SHA256.Create())
   return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
 }
 static HttpClient Client(int seconds){
  HttpMessageHandler handler=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false};
#if UPDATE_TRIAL
  handler=new UpgradeTrial.Feed();
#endif
  var c=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(seconds),MaxResponseContentBufferSize=2*1024*1024};
  c.DefaultRequestHeaders.UserAgent.ParseAdd("Zouma/"+Updates.Current.ToString(3));
  return c;
 }
 internal static Release Select(string json){
  var rows=new JavaScriptSerializer{MaxJsonLength=2097152}.Deserialize<Release[]>(json);
  Release best=null;
  foreach(var r in rows){
   if(r==null||r.draft!=false||r.prerelease!=false)continue;
   Version v;
   try{v=Updates.Parse(new Uri(Updates.Releases+"/tag/"+r.tag_name));}catch{continue;}
   if(r.tag_name!="v"+v.ToString(3)&&r.tag_name!="windows/v"+v.ToString(3)&&r.tag_name!="windows-v"+v.ToString(3))continue;
   if(best!=null&&(best.Version>v||best.Version==v&&(!best.tag_name.StartsWith("v")||r.tag_name.StartsWith("v"))))continue;
   best=r;r.Version=v;
   var candidates=(r.assets??new Asset[0]).Where(a=>a!=null&&Regex.IsMatch(a.name??"",@"\A(?i:zouma[a-z0-9._-]*\.zip)\z")
    &&!Regex.IsMatch(a.name,@"(?i)source|macos|linux|preview|symbols|arm64|debug")
    &&a.state=="uploaded"&&a.size>0&&a.size<=67108864
    &&Regex.IsMatch(a.digest??"",@"\Asha256:[a-f0-9]{64}\z")
    &&(a.browser_download_url==Updates.Releases+"/download/"+r.tag_name+"/"+a.name||
       a.browser_download_url==Updates.Releases+"/download/"+Uri.EscapeDataString(r.tag_name)+"/"+a.name)).ToArray();
   if(candidates.Length==1)r.Package=candidates[0];
  }
  return best??throw new InvalidDataException();
 }
 internal static async Task<Release> Latest(){
  using(var c=Client(12)){
   string json=await c.GetStringAsync("https://api.github.com/repos/zhengo/Zouma/releases?per_page=30").ConfigureAwait(false);
   return Select(json);
  }
 }
 internal static async Task Download(Release r,string file,IProgress<int> progress){
  var a=r.Package;
  var url=new Uri(a.browser_download_url);
  using(var c=Client(90))
  using(var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(90))){
   for(int i=0;i<4;i++){
    if(url.Scheme!="https"||!url.IsDefaultPort||url.UserInfo.Length>0||
       !(url.Host=="github.com"||url.Host=="release-assets.githubusercontent.com"||url.Host=="objects.githubusercontent.com"))throw new InvalidDataException();
    using(var response=await c.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,timeout.Token).ConfigureAwait(false)){
     int status=(int)response.StatusCode;
     if(status==301||status==302||status==303||status==307||status==308){
      url=new Uri(url,response.Headers.Location);continue;
     }
     if(status!=200)throw new IOException();
     using(var src=await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
     using(var dst=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
      byte[] buf=new byte[65536];int got,last=-1;
      while((got=await src.ReadAsync(buf,0,buf.Length,timeout.Token).ConfigureAwait(false))>0){
       if(dst.Length+got>a.size)throw new InvalidDataException();
       dst.Write(buf,0,got);int percent=(int)(100*dst.Length/a.size);
       if(last!=percent){progress.Report(percent);last=percent;}
      }
      if(dst.Length!=a.size)throw new InvalidDataException();
     }
     if(Hash(file)!=a.digest.Substring(7))throw new InvalidDataException();
     return;
    }
   }
  }
  throw new InvalidDataException();
 }
}
