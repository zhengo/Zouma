using System;
using System.IO;
using System.Reflection;
using System.Linq;
static class SwFiles {
 public const string Name="Zouma011.swp";
 static readonly string[] Files={Name,"Zouma011.bmp"};
 public static string Folder(string exe)=>Path.Combine(Path.GetDirectoryName(exe),"CAD","SOLIDWORKS");
 public static string Macro(string exe)=>Path.Combine(Folder(exe),Name);
 static byte[] Content(string name){
  using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
  using(var mem=new MemoryStream()){input.CopyTo(mem);return mem.ToArray();}
 }
 public static bool Ready(string exe)=>Files.All(f=>Matches(Path.Combine(Folder(exe),f),f));
 static bool Matches(string path,string name)=>File.Exists(path)&&new FileInfo(path).Length<1048576&&File.ReadAllBytes(path).SequenceEqual(Content(name));
 public static void Change(string exe,bool remove){
  var dir=Folder(exe);
  foreach(var f in Files){
   string path=Path.Combine(dir,f);
   if(Directory.Exists(path)||File.Exists(path)&&!Matches(path,f))throw new IOException(Ui.T("ExistingFileDiffersFromTheBundled")+path);
  }
  if(!remove)Directory.CreateDirectory(dir);
  foreach(var f in Files){
   string path=Path.Combine(dir,f);
   if(remove){if(Matches(path,f))File.Delete(path);}
   else if(!File.Exists(path)){
    var data=Content(f);
    using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write))file.Write(data,0,data.Length);
   }
  }
  if(!remove&&!Ready(exe))throw new IOException(Ui.T("MacroVerificationFailed"));
 }
#if CHECKS
 public static void Check(string dir){
  string exe=Path.Combine(dir,"Zouma.exe");
  Change(exe,false);Change(exe,false);
  if(!Ready(exe))throw new Exception("SWP install");
  Change(exe,true);
  if(Directory.GetFiles(Folder(exe)).Length!=0)throw new Exception("SWP remove");
  File.WriteAllText(Macro(exe),"private");
  int blocked=0;
  foreach(bool remove in new[]{true,false})try{Change(exe,remove);}catch(IOException){blocked++;}
  if(blocked!=2||File.ReadAllText(Macro(exe))!="private")throw new Exception("SWP collision");
 }
#endif
}
