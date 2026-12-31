using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;

internal static class CatIconFiles {
 // Only a version name can cross the UAC boundary. Never take a source/destination path.
 internal static string ProtectedFolder(string release){
  if(release==null||!System.Text.RegularExpressions.Regex.IsMatch(release,@"\AB[0-9]{2,3}\z"))return null;
  string dir=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
  foreach(string step in new[]{"Dassault Systemes",release,"win_b64","resources","graphic","icons"}){
   dir=Path.Combine(dir,step);
   if(!Directory.Exists(dir)||(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)return null;
  }
  return dir;
 }
 internal static int InstallProtected(string release){
  try{
   string dir=ProtectedFolder(release);
   if(dir==null)return 2;
   Write(dir,false);return 0;
  }catch{return 1;}
 }
 static string ProtectedRelease(){
  try{
   dynamic service=V5.Connect().SystemService;
   string install=service.Environ("CATInstallPath"),paths=service.Environ("CATGraphicPath");
   var release=Directory.GetParent(install.TrimEnd('\\')).Name;
   var dir=ProtectedFolder(release);
   if(dir!=null&&CatLibrary.Equal(dir,Path.Combine(install,"resources","graphic","icons"))&&
       paths.Split(';').Any(p=>CatLibrary.Equal(p.Trim().Trim('"'),dir)))return release;
  }catch{}
  return null;
 }
 internal static async System.Threading.Tasks.Task<string> Request(string deniedFolder,string offlineRelease=null){
#if CHECKS
  if(TestRequest!=null)return await TestRequest(deniedFolder);
  return null;
#else
  string release=offlineRelease??ProtectedRelease();
  var dir=ProtectedFolder(release);
  if(dir==null||!CatLibrary.Equal(deniedFolder,dir))return null;
  var start=new System.Diagnostics.ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--catia-icons "+release){
   UseShellExecute=true,Verb="runas",WorkingDirectory=Environment.SystemDirectory
  };
  using(var child=System.Diagnostics.Process.Start(start)){
   if(child==null)return null;
   await System.Threading.Tasks.Task.Run(()=>child.WaitForExit());
   if(child.ExitCode!=0)return null;
  }
  var file=Path.Combine(dir,"normal","I_Zouma.bmp");
  return File.Exists(file)?file:null;
#endif
 }
#if CHECKS
 internal static Func<string,System.Threading.Tasks.Task<string>> TestRequest;
 internal static Func<string,bool,string> TestWrite;
 internal static string TestInstall;
 internal static DateTime? TestSessionStart;
#endif
 // Detect icons written since CATIA started, including sizes added by the elevated helper.
 internal static bool NeedsRestart(string file){
  if(string.IsNullOrEmpty(file))return false;
  try{
   string root=Directory.GetParent(Path.GetDirectoryName(file)).FullName;
   DateTime latest=new[]{"normal","small","large"}.Max(size=>File.GetLastWriteTimeUtc(Path.Combine(root,size,"I_Zouma.bmp")));
#if CHECKS
   return TestSessionStart.HasValue&&latest>=TestSessionStart.Value;
#else
   using(var self=System.Diagnostics.Process.GetCurrentProcess()){
    foreach(var p in System.Diagnostics.Process.GetProcessesByName("CNEXT"))using(p){
     if(p.SessionId==self.SessionId&&!p.HasExited&&latest>=p.StartTime.ToUniversalTime())return true;
    }
   }
   return false;
#endif
  }catch{return true;} // If session timing is unavailable, keep the first-use guidance visible.
 }
 internal static string Folder(string profile)=>Path.Combine(profile,"CAD","icons");
 static string Write(string root,bool local){
  var destinations=new List<Tuple<string,byte[]>>();
  foreach(string size in new[]{"normal","small","large"}){
   var dir=Path.Combine(root,size);
   if(local)Directory.CreateDirectory(dir);
   if(!Directory.Exists(dir)){
    if(size=="large")continue;
    throw new DirectoryNotFoundException(dir);
   }
   if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)throw new IOException(dir);
   var file=Path.Combine(dir,"I_Zouma.bmp");
   byte[] bytes;
   using(var data=Assembly.GetExecutingAssembly().GetManifestResourceStream("Zouma."+size+".bmp"))
   using(var buf=new MemoryStream()){data.CopyTo(buf);bytes=buf.ToArray();}
   if(File.Exists(file)){
    if(new FileInfo(file).Length!=bytes.Length||!File.ReadAllBytes(file).SequenceEqual(bytes))throw new IOException(file);
   }else destinations.Add(Tuple.Create(file,bytes));
  }
  foreach(var item in destinations){
   var tmp=item.Item1+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{File.WriteAllBytes(tmp,item.Item2);File.Move(tmp,item.Item1);}
   finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  return Path.Combine(root,"normal","I_Zouma.bmp");
 }
 internal static string Preload(string release,out string denied){
  denied=null;
#if CHECKS
  var root=TestInstall==null?null:Path.Combine(TestInstall,"resources","graphic","icons");
#else
  var root=ProtectedFolder(release);
#endif
  if(root==null)return null;
  try{return Write(root,false);}
  catch(UnauthorizedAccessException){denied=root;return null;}
 }
 internal static string Prepare(string profile)=>Write(Folder(profile),true);
 internal static string FindOrInstall(string profile,bool connected,out bool configured){
  var result=Find(profile,connected,out _);
  configured=result!=null;
  return result??Prepare(profile);
 }
 // Only an access denial on the actual registered installation directory can request UAC.
 internal static string Find(string profile,bool connected,out string deniedFolder){
  deniedFolder=null;
#if CHECKS
  if(TestInstall!=null)return Deploy(profile,Path.Combine(TestInstall,"resources","graphic","icons"),TestInstall,out deniedFolder);
#endif
  if(connected)try{
   dynamic service=V5.Connect().SystemService;
   string paths=service.Environ("CATGraphicPath");
   string install=service.Environ("CATInstallPath");
#if CHECKS
   // Never deploy test icons outside the isolated test profile's sibling fixture.
   install=Path.GetDirectoryName(profile);
   paths=string.Join(";",paths.Split(';').Where(p=>p.StartsWith(install+"\\",StringComparison.OrdinalIgnoreCase)));
#endif
   return Deploy(profile,paths,install,out deniedFolder);
  }catch{deniedFolder=null;}
  return null;
 }
 internal static string Deploy(string profile,string paths,string install,out string deniedFolder){
  deniedFolder=null;
  string official=Path.Combine(install??"","resources","graphic","icons");
  string local=Folder(profile);
  foreach(var entry in paths.Split(';').OrderBy(x=>CatLibrary.Equal(x,official)?1:0)){
   try{
    var path=entry.Trim().Trim('"').TrimEnd('\\');
    if(path.Length<4||path[1]!=':'||path[2]!='\\'||!string.Equals(Path.GetFileName(path),"icons",StringComparison.OrdinalIgnoreCase))continue;
    path=Path.GetFullPath(path);
    if(!CatLibrary.Equal(path,official)&&!CatLibrary.Equal(path,local)&&
       !path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)+"\\",StringComparison.OrdinalIgnoreCase))continue;
    if(!CatLibrary.Equal(path,local)&&(!Directory.Exists(path)||(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0))continue;
    string result;
    try{
#if CHECKS
     result=(TestWrite??Write)(path,CatLibrary.Equal(path,local));
#else
     result=Write(path,CatLibrary.Equal(path,local));
#endif
    }catch(UnauthorizedAccessException)when(CatLibrary.Equal(path,official)){
     deniedFolder=path;
     continue;
    }
    deniedFolder=null;return result;
   }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
  }
  return null;
 }
}
