using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

// Only a single verified installation can be provisioned before CATIA is running.
static class CatStartup {
 internal static string UniqueRelease(IEnumerable<string> files,Func<string,string> trusted){
  string found=null;
  foreach(var file in files){
   var lines=File.ReadAllLines(file);
   string Value(string key)=>lines.SingleOrDefault(x=>x.StartsWith(key+"=",StringComparison.OrdinalIgnoreCase))?.Substring(key.Length+1)??"";
   foreach(var path in Value("CATInstallPath").Split(';')){
    var install=path.Trim().Trim('"').TrimEnd('\\');
    if(!Path.IsPathRooted(install)||!File.Exists(Path.Combine(install,"code","bin","CNEXT.exe")))continue;
    var release=Directory.GetParent(install)?.Name;
    var icons=trusted(release);
    if(icons==null||!CatLibrary.Equal(icons,Path.Combine(install,"resources","graphic","icons"))||
       !Value("CATGraphicPath").Split(';').Any(s=>CatLibrary.Equal(s.Trim().Trim('"'),icons)))continue;
    if(found!=null&&!string.Equals(found,release,StringComparison.OrdinalIgnoreCase))return null;
    found=release;
   }
  }
  return found;
 }
 internal static string Release(){
  try{
   var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"DassaultSystemes","CATEnv");
   return UniqueRelease(Directory.EnumerateFiles(dir,"*.txt"),CatIconFiles.ProtectedFolder);
  }catch{return null;}
 }
 internal static int ReadyPid(){
  int id=0;bool ready=false;
  using(var self=Process.GetCurrentProcess()){
   foreach(var p in Process.GetProcessesByName("CNEXT"))using(p){
    if(p.HasExited||p.SessionId!=self.SessionId)continue;
    if(id!=0)return -1;
    id=p.Id;
    ready=p.MainWindowTitle.StartsWith("CATIA",StringComparison.OrdinalIgnoreCase)&&p.MainWindowHandle!=IntPtr.Zero;
   }
  }
  return ready?id:0;
 }
 internal static async Task<object> Wait(Func<object> controller,Action<string> progress,CancellationToken cancel,
    Func<int> probe=null,int interval=800,int limit=600000){
  probe=probe??ReadyPid;
  var elapsed=Stopwatch.StartNew();
  int previous=0;
  while(elapsed.ElapsedMilliseconds<limit){
   await Task.Delay(interval,cancel);
   cancel.ThrowIfCancellationRequested();
   try{
    int id=probe();
    if(id!=previous)progress(id<0?"CatWaitSeveral":id==0?"CatWaitStart":"CatWaitReady");
    if(id>0&&id==previous){
     var c=controller();
     if(c!=null&&probe()==id)return c;
    }
    previous=id;
   }catch(OperationCanceledException){throw;}catch{previous=0;}
  }
  return null;
 }
}
