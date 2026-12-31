using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

internal static class Upgrade {
 static string Exe=>Assembly.GetExecutingAssembly().Location;
 const string Cache=".ZoumaUpdates";
 internal static string Signal(string id,string phase)=>@"Local\ZoumaUpdate-"+id+"-"+phase;
 internal static bool Restart(string[] args)=>args.Length==2&&args[0]=="--zouma-restart"&&Guid.TryParseExact(args[1],"N",out _);
 static void NoLink(string p){
  try{if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();}
  catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
 }
 static void DirectorySafe(string path){
  NoLink(path);Directory.CreateDirectory(path);NoLink(path);
 }
 static string Target(string root,string relative){
  string path=root;
  foreach(var part in relative.Split('/')){
   path=Path.Combine(path,part);NoLink(path);
  }
  return path;
 }
 static readonly string[] Required={"Zouma.exe","LICENSE","CAD/SOLIDWORKS/Zouma.swp","CAD/SOLIDWORKS/Zouma.bmp","版本说明.md","快速上手.txt","manual/使用说明.html","manual/CATIA.html","manual/SOLIDWORKS.html","manual/Language.html","manual/CATIA参考.html","docs/index.html","CAD/CATIA/icons/normal/I_Zouma.bmp","CAD/CATIA/icons/small/I_Zouma.bmp","CAD/CATIA/icons/large/I_Zouma.bmp"};
 static readonly string[] Images="target group combined combinedGrid swcombined flip warning color catpart entry quick solidworks xyz swxyz array grid desk updates holes swap bom language-en language-zh batch-en".Split(' ');
 static readonly string[] Allowed=Required.Concat(Images.Select(x=>"docs/"+x+".png")).ToArray();
 // No ZIP entry ever supplies a filesystem path outside the known portable bundle.
 static List<string> Extract(string work,string root,Version target,string digest){
  var zip=Path.Combine(work,"package.zip");
  var fresh=Path.Combine(work,"next");
  DirectorySafe(fresh);
  var files=new List<string>();
  long total=0;
  using(var stream=File.OpenRead(zip)){
   if(ReleaseFeed.Hash(zip)!=digest)throw new InvalidDataException();
   using(var arc=new ZipArchive(stream,ZipArchiveMode.Read)){
    string prefix=null;
    foreach(var entry in arc.Entries){
     var s=entry.FullName.Replace('\\','/');
     if(s.EndsWith("/")&&entry.Length==0)continue;
     int slash=s.IndexOf('/');
     if(slash<1)throw new InvalidDataException();
     if(prefix==null)prefix=s.Substring(0,slash);
     if(!Regex.IsMatch(prefix,@"\AZouma[a-zA-Z0-9._-]*\z")||prefix!=s.Substring(0,slash))throw new InvalidDataException();
     string rel=s.Substring(slash+1);
     if(!Allowed.Contains(rel)||files.Contains(rel)||entry.Length<=0||entry.Length>33554432||(total+=entry.Length)>134217728)throw new InvalidDataException();
     var path=Target(fresh,rel);
     DirectorySafe(Path.GetDirectoryName(path));
     using(var from=entry.Open())using(var to=new FileStream(path,FileMode.CreateNew,FileAccess.Write)){
      byte[] buf=new byte[65536];int got;
      while((got=from.Read(buf,0,buf.Length))!=0){
       if(to.Length+got>entry.Length)throw new InvalidDataException();
       to.Write(buf,0,got);
      }
      if(to.Length!=entry.Length)throw new InvalidDataException();
     }
     files.Add(rel);
    }
   }
  }
  if(Allowed.Except(files).Any())throw new InvalidDataException();
  string exe=Path.Combine(fresh,"Zouma.exe");
  if(AssemblyName.GetAssemblyName(exe).Version!=target||FileVersionInfo.GetVersionInfo(exe).ProductVersion!=target.ToString(3))throw new InvalidDataException();
  foreach(string rel in files){
   string dest=Target(root,rel);
   if(Directory.Exists(dest))throw new IOException();
   // An existing SW macro may be in use. Never replace a customized binary or change its method.
   if(rel.StartsWith("CAD/SOLIDWORKS/")&&File.Exists(dest)&&ReleaseFeed.Hash(dest)!=ReleaseFeed.Hash(Target(fresh,rel)))throw new IOException();
  }
  return files.OrderBy(f=>f=="Zouma.exe"?1:0).ToList();
 }
 static Process Spawn(string path,string args){
  return Process.Start(new ProcessStartInfo(path,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path)});
 }
 internal static async Task Prepare(ReleaseFeed.Release release,IProgress<int> progress){
  if(!Updates.Available(release.Version)||release.Package==null||Path.GetFileName(Exe)!="Zouma.exe")throw new InvalidDataException();
  string root=Path.GetDirectoryName(Exe),id=Guid.NewGuid().ToString("N");
  var cache=Path.Combine(root,Cache);DirectorySafe(cache);
  var work=Path.Combine(cache,id);DirectorySafe(work);
  var zip=Path.Combine(work,"package.zip");
  try{
   await ReleaseFeed.Download(release,zip,progress).ConfigureAwait(false);
   progress.Report(101);
   string helper=Path.Combine(work,"Apply.exe");
   File.Copy(Exe,helper);
   using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,Signal(id,"ready")))
   using(var proc=Spawn(helper,"--zouma-apply "+Process.GetCurrentProcess().Id+" "+release.Version.ToString(3)+" "+release.Package.digest.Substring(7))){
    for(int i=0;i<600;i++){
     if(ready.WaitOne(100))return;
     if(proc.HasExited)break;
    }
    throw new InvalidDataException();
   }
  }catch{try{File.Delete(zip);}catch{}throw;}
 }
 static string LinkPath(){
#if UPDATE_TRIAL
  return Path.Combine(UpgradeTrial.Home,"走马 ZOUMA.lnk");
#else
  return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"走马 ZOUMA.lnk");
#endif
 }
 static void FollowDesktop(string exe){
  string file=LinkPath();
  if(!File.Exists(file))return;
  NoLink(file);
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  dynamic link=shell.CreateShortcut(file);
  string prior=link.TargetPath;
  if(string.Equals(prior,exe,StringComparison.OrdinalIgnoreCase)||!string.IsNullOrEmpty(link.Arguments)||
     !string.Equals(Path.GetFileName(prior),"Zouma.exe",StringComparison.OrdinalIgnoreCase)||!File.Exists(prior))return;
  var info=FileVersionInfo.GetVersionInfo(prior);
  if(info.ProductName!="走马 ZOUMA"||AssemblyName.GetAssemblyName(prior).Version>AssemblyName.GetAssemblyName(exe).Version)return;
  link.TargetPath=exe;link.WorkingDirectory=Path.GetDirectoryName(exe);link.IconLocation=exe+",0";link.Save();
 }
 static void Report(string work,string key){
  try{File.AppendAllText(Path.Combine(work,"result.txt"),key+Environment.NewLine);}catch(IOException){}catch(UnauthorizedAccessException){}
#if !UPDATE_TRIAL
  if(key!="UpdateDone")System.Windows.Forms.MessageBox.Show(Ui.T(key)+"\n"+work,"ZOUMA");
#endif
 }
 internal static int Apply(string[] args){
  if(args.Length!=4||!int.TryParse(args[1],out int parentId)||!Version.TryParse(args[2],out var v)||v.Build<0||v.Revision!=-1||!Regex.IsMatch(args[3],@"\A[0-9a-f]{64}\z"))return 1;
  var target=new Version(v.Major,v.Minor,v.Build,0);
  var work=new DirectoryInfo(Path.GetDirectoryName(Exe));
  if(!Updates.Available(target)||work.Parent?.Name!=Cache||!Guid.TryParseExact(work.Name,"N",out _)||Path.GetFileName(Exe)!="Apply.exe")return 1;
  string root=work.Parent.Parent.FullName;
  string exe=Path.Combine(root,"Zouma.exe"),backup=Path.Combine(work.FullName,"previous"),next=Path.Combine(work.FullName,"next");
  var changed=new List<string>();
  bool exited=false;
  var stamps=new Dictionary<string,string>();
  try{
   NoLink(work.FullName);NoLink(work.Parent.FullName);NoLink(exe);
   List<string> files;
   using(var parent=Process.GetProcessById(parentId))
   using(var ready=EventWaitHandle.OpenExisting(Signal(work.Name,"ready"))){
    if(!string.Equals(parent.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase)||ReleaseFeed.Hash(exe)!=ReleaseFeed.Hash(Exe))return 1;
    files=Extract(work.FullName,root,target,args[3]);
    DirectorySafe(backup);
    foreach(string rel in files){
     stamps.Add(rel,ReleaseFeed.Hash(Target(next,rel)));
     string dest=Target(root,rel),old=Target(backup,rel);
     if(!File.Exists(dest))continue;
     DirectorySafe(Path.GetDirectoryName(old));File.Copy(dest,old);
    }
    ready.Set();
    if(!parent.WaitForExit(30000)){Report(work.FullName,"UpdateFailed");return 1;}
    exited=true;
   }
   foreach(string rel in files){
    var dest=Target(root,rel);var old=Target(backup,rel);var src=Target(next,rel);
    if(ReleaseFeed.Hash(src)!=stamps[rel])throw new InvalidDataException();
    if(File.Exists(old)){
     if(!File.Exists(dest)||ReleaseFeed.Hash(old)!=ReleaseFeed.Hash(dest))throw new IOException();
     if(ReleaseFeed.Hash(dest)==ReleaseFeed.Hash(src))continue;
     File.Replace(src,dest,null);
    }else{
     DirectorySafe(Path.GetDirectoryName(dest));File.Move(src,dest);
    }
    changed.Add(rel);
    if(ReleaseFeed.Hash(dest)!=stamps[rel])throw new InvalidDataException();
   }
   using(var ok=new EventWaitHandle(false,EventResetMode.ManualReset,Signal(work.Name,"started")))
   using(var child=Spawn(exe,"--zouma-restart "+work.Name)){
    for(int i=0;i<300&&!child.HasExited;i++){
     if(!ok.WaitOne(100))continue;
     try{FollowDesktop(exe);}catch{Report(work.FullName,"UpdateShortcut");}
     Report(work.FullName,"UpdateDone");
     // Keep only the rollback copy and the result. Do not touch unrecognized files.
     try{
      File.Delete(Target(work.FullName,"package.zip"));
      foreach(string rel in files){
       string tmp=Target(next,rel);
       if(File.Exists(tmp)&&ReleaseFeed.Hash(tmp)==stamps[rel])File.Delete(tmp);
      }
     }catch(IOException){}catch(UnauthorizedAccessException){}
     return 0;
    }
    if(!child.HasExited){child.CloseMainWindow();if(!child.WaitForExit(5000)){Report(work.FullName,"UpdateManual");return 2;}}
    throw new IOException();
   }
  }catch(Exception ex){
   try{File.AppendAllText(Path.Combine(work.FullName,"result.txt"),ex.GetType().Name+Environment.NewLine);}catch{}
   if(!exited)return 1;
   bool restored=true;
   changed.Reverse();
   foreach(string rel in changed){
    try{
     string dest=Target(root,rel),old=Target(backup,rel);
     if(File.Exists(old)){var temp=old+".restore";File.Copy(old,temp);File.Replace(temp,dest,null);}
     else File.Delete(dest);
    }catch{restored=false;}
   }
   if(restored)try{Spawn(exe,"--zouma-restored");}catch{restored=false;}
   Report(work.FullName,restored?"UpdateRestored":"UpdateManual");return 2;
  }
 }
}
