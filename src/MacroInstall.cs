using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// Generated only on request from the portable client. Do not edit CATSettings or VBA projects.
static class MacroInstall {
 // Separate release channels. Keep existing preview toolbar bindings intact.
 // Production reserves Zouma.CATScript and a separate launch record.
 public const string Name="Zouma.CATScript";
 static string Title=>Ui.T("ZOUMA011CATIAShortcut");
 const string Body=@"Language=""VBSCRIPT""
Sub CATMain()
  Dim exe, docName, sh, proc, q, fs, token, file, started, link, ok, owner, elapsed, stamp
@PATH@
  q = Chr(34)
  docName = """"
  On Error Resume Next
  If CATIA.Documents.Count > 0 Then docName = CATIA.ActiveDocument.Name
  If Err.Number = 0 Then Set sh = CreateObject(""WScript.Shell"")
  Set owner = CATIA.Application
  Set fs = CreateObject(""Scripting.FileSystemObject"")
  token = fs.GetTempName
  file = fs.BuildPath(fs.GetSpecialFolder(2), token & "".zouma"")
  If Err.Number = 0 Then Set proc = sh.Exec(q & exe & q & "" /panel "" & q & docName & q & "" "" & token)
  If Err.Number <> 0 Then MsgBox Err.Description & vbCrLf & exe, 48, ""Zouma 0.11""
  If Err.Number <> 0 Then Exit Sub
  started = Timer
  stamp = -1
  Do
    elapsed = Timer - started
    If elapsed < 0 Then elapsed = elapsed + 86400
    If elapsed > 9 Then Exit Do
    If elapsed - stamp > 0.04 Then
      stamp = elapsed
      Err.Clear
      Set link = GetObject(file)
      If Err.Number = 0 Then
        ok = link.Attach((owner))
        If ok Then Exit Do
      End If
      If proc.Status <> 0 Then Exit Do
    End If
  Loop
  On Error GoTo 0
End Sub";
 public static string Profile {get{return UserLibrary.Root;}}
 static string Receipt(string profile){return Path.Combine(profile,"macro-stable.txt");}
 static string[] Record(string profile){
   string record=Receipt(profile);
   if(File.Exists(record)){
     string[] a=File.ReadAllLines(record);
     if((a.Length==2||a.Length==3)&&Path.IsPathRooted(a[0])&&Path.IsPathRooted(a[1])&&Path.GetFileName(a[1])=="Zouma.exe")return a;
   }
   return new[]{"",""};
 }
 static bool Same(string a,string b){return string.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
 static string Expression(string exe){
   var expr=new StringBuilder("  exe = \"\"");
   for(int i=0;i<exe.Length;i++){
    if(i%24==0)expr.Append("\n  exe = exe");
    expr.Append(" & ChrW(").Append((int)exe[i]).Append(")");
   }
   return expr.ToString();
 }
 static byte[] Encode(string path)=>Encoding.ASCII.GetBytes(Body.Replace("\r","").Replace("@PATH@",path).Replace("\n","\r\n")+"\r\n");
 static byte[] Legacy(string exe)=>Encode(Expression(exe));
 static byte[] Script(string profile,bool preview=false){
   // This path is fixed for the lifetime of the stable channel. The EXE can move.
   return Encode(Expression(preview?Path.Combine(profile,"macro011.txt"):Receipt(profile))+@"
  Dim route
  Set fs = CreateObject(""Scripting.FileSystemObject"")
  If Not fs.FileExists(exe) Then Exit Sub
  Set route = fs.OpenTextFile(exe, 1, False, -1)
  route.SkipLine
  exe = route.ReadLine
  route.Close
  If InStr(exe, Chr(34)) > 0 Or Mid(exe, 2, 2) <> "":\"" Then Exit Sub
  If LCase(fs.GetFileName(exe)) <> ""zouma.exe"" Then Exit Sub
  If Not fs.FileExists(exe) Then
    MsgBox ""Open the new Zouma.exe first."", 48, ""ZOUMA""
    Exit Sub
  End If");
 }
 static bool EqualFile(string file,byte[] bytes)=>File.Exists(file)&&new FileInfo(file).Length==bytes.Length&&File.ReadAllBytes(file).SequenceEqual(bytes);
 static bool Owned(string profile,string file,string exe)=>EqualFile(file,Script(profile))||EqualFile(file,Legacy(exe));
 internal static bool PreviewSafe(string profile){
   string folder=Path.GetDirectoryName(DefaultFolder(profile));
   string file=Path.Combine(folder,"Zouma011.CATScript"),receipt=Path.Combine(profile,"macro011.txt");
   if(!File.Exists(receipt))return !File.Exists(file)||EqualFile(file,Script(profile,true));
   var r=File.ReadAllLines(receipt);
   if((r.Length!=2&&r.Length!=3)||!Same(r[0],folder)||!Path.IsPathRooted(r[1])||
      !Same(Path.GetFileName(r[1]),"Zouma.exe")||(r.Length==3&&!r[2].StartsWith("0.11.0-preview.")))return false;
   return !File.Exists(file)||EqualFile(file,Script(profile,true))||EqualFile(file,Legacy(r[1]));
 }
 internal static void RemovePreview(string profile){
   if(!PreviewSafe(profile))throw new IOException(Ui.T("CatProtected"));
   File.Delete(Path.Combine(Path.GetDirectoryName(DefaultFolder(profile)),"Zouma011.CATScript"));
   File.Delete(Path.Combine(profile,"macro011.txt"));
 }
 public static bool Matches(string profile,string file,string exe){
   var a=Record(profile);
   return Same(a[1],exe)&&Same(a[0],Path.GetDirectoryName(file))&&EqualFile(file,Script(profile));
 }
 static string Build=>System.Reflection.Assembly.GetExecutingAssembly().GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>().InformationalVersion;
 static Version Rank(string build){
   var m=Regex.Match(build??"", @"^(\d+)\.(\d+)\.(\d+)$");
   if(!m.Success)return null;
   return new Version(int.Parse(m.Groups[1].Value),int.Parse(m.Groups[2].Value),int.Parse(m.Groups[3].Value),0);
 }
 // Update an already installed, unmodified stable macro only. Never register CAD libraries here.
 internal static bool Follow(string profile,string exe,string version){
   try{
    var saved=Record(profile);
    if(saved[0]==""||!File.Exists(exe)||!Same(Path.GetFileName(exe),"Zouma.exe"))return false;
    string file=Path.Combine(saved[0],Name);
    if(!Owned(profile,file,saved[1]))return false;
    string prior=saved.Length==3?saved[2]:File.Exists(saved[1])?System.Diagnostics.FileVersionInfo.GetVersionInfo(saved[1]).ProductVersion:null;
    var from=Rank(prior);var to=Rank(version);
    if(to==null||(from==null&&saved.Length==3)||(from!=null&&to<from))return false;
    if(to==from&&Matches(profile,file,exe))return true;
    Install(profile,saved[0],exe,version);
    return true;
   }catch{return false;}
 }
 internal static void FollowInstalled(string profile){
   var exe=Assembly.GetExecutingAssembly().Location;
   Follow(profile,exe,Build);
   var old=UserLibrary.Prior(profile);
   if(old!=profile)Follow(old,exe,Build); // Existing toolbar references still point here.
 }
 internal static string ManagedProfile(string root){
   var old=UserLibrary.Prior(root);
   if(old==root||File.Exists(Receipt(root)))return root;
   // Preserve a user-selected shared directory, including its existing verified script.
   return Same(TargetFolder(old),DefaultFolder(old))?root:old;
 }
 public static string DefaultFolder(string profile)=>Path.Combine(profile,"CAD","CATIA","Stable");
 public static string TargetFolder(string profile){
   var old=Record(profile);
   if(old[0]!=""&&Directory.Exists(old[0])&&Owned(profile,Path.Combine(old[0],Name),old[1]))return old[0];
   return DefaultFolder(profile);
 }
 public static bool CanUpdate(string profile,string folder,string exe){
   var old=Record(profile);
   string file=Path.Combine(folder,Name);
   return EqualFile(file,Script(profile))||EqualFile(file,Legacy(exe))||(Same(old[0],folder)&&Owned(profile,file,old[1]));
 }
 public static string Suggest(string profile)=>TargetFolder(profile);
 public static void Install(string profile,string folder,string exe)=>Install(profile,folder,exe,Build);
 static void Install(string profile,string folder,string exe,string version){
   folder=Path.GetFullPath(folder);exe=Path.GetFullPath(exe);
   if(!File.Exists(exe)||!Same(Path.GetFileName(exe),"Zouma.exe")||!Directory.Exists(folder))throw new IOException(Ui.T("CheckTheZOUMAExecutableAndMacro"));
   string file=Path.Combine(folder,Name);var old=Record(profile);
   if(old[0]!=""&&!Same(old[0],folder)&&Owned(profile,Path.Combine(old[0],Name),old[1]))
      throw new IOException(Ui.T("RemoveTheShortcutFromThePrevious")+old[0]);
   if(exe.Length<4||exe[1]!=':'||exe[2]!='\\')throw new IOException(Ui.T("CheckTheZOUMAExecutableAndMacro"));
   bool replace=File.Exists(file);
   if(replace&&!CanUpdate(profile,folder,exe))throw new IOException(Ui.T("AScriptWithThisNameDiffers")+file);
   Directory.CreateDirectory(profile);
   string record=Receipt(profile);
   string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
   string route=record+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
     File.WriteAllLines(route,new[]{folder,exe,version},Encoding.Unicode);
     if(!EqualFile(file,Script(profile))){
       File.WriteAllBytes(temp,Script(profile));
       if(replace){
        if(!CanUpdate(profile,folder,exe))throw new IOException(Ui.T("MacroModifiedExistingContentKept")+file);
        File.Replace(temp,file,null);
       }else File.Move(temp,file);
     }
     if(File.Exists(record))File.Replace(route,record,null);else File.Move(route,record);
   }finally{if(File.Exists(temp))File.Delete(temp);if(File.Exists(route))File.Delete(route);}
   if(!Matches(profile,file,exe))throw new IOException(Ui.T("MacroVerificationFailedAfterWriting")+file);
 }
 public static bool Remove(string profile,string exe){
   var old=Record(profile);
   if(!Same(old[1],Path.GetFullPath(exe)))return false;
   string file=Path.Combine(old[0],Name);
   if(!Directory.Exists(old[0]))throw new IOException(Ui.T("MacroFolderUnavailableInstallationRecordKept")+old[0]);
   if(File.Exists(file)){
     if(!Matches(profile,file,exe))throw new IOException(Ui.T("MacroModifiedExistingContentKept")+file);
     File.Delete(file);
   }
   File.Delete(Receipt(profile));return true;
 }
 public static string Registered(string profile,string exe){
   string[] old=Record(profile);
   return Same(old[1],Path.GetFullPath(exe))?Path.Combine(old[0],Name):"";
 }
 public static void Prompt(string exe){
   string dir=Suggest(Profile);
   if(dir!=""){
     var answer=MessageBox.Show(Ui.T("Install")+Name+Ui.T("InThisFolder")+dir+Ui.T("YesUpdateThisShortcutInThe"),Title,MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);
     if(answer==DialogResult.Cancel)return;
     if(answer==DialogResult.No)dir="";
   }
   if(dir==""){
     using(var dlg=new FolderBrowserDialog{Description=Ui.T("ChooseAFolderRegisteredAsA")}){
       if(dlg.ShowDialog()!=DialogResult.OK)return;
       dir=dlg.SelectedPath;
     }
   }
   if(Same(dir,DefaultFolder(Profile)))Directory.CreateDirectory(dir);
   Install(Profile,dir,exe);
   MessageBox.Show(Ui.T("ShortcutReady")+Path.Combine(dir,Name)+Ui.T("PressAltF8InCATIATo"),Title);
 }
 public static void Check(string root){
   string dir=Path.Combine(root,"已有宏库"),profile=Path.Combine(root,"用户");
   string exe=Path.Combine(root,"程序 中文","Zouma.exe"),other=Path.Combine(root,"Zouma.exe");
   Directory.CreateDirectory(dir);Directory.CreateDirectory(Path.GetDirectoryName(exe));
   File.WriteAllText(exe,"test");File.WriteAllText(other,"copy");
   string file=Path.Combine(dir,Name),previous=Path.Combine(dir,"V5Parts08.CATScript");
   File.WriteAllText(previous,"original");
   Directory.CreateDirectory(profile);
   File.WriteAllBytes(file,Legacy(exe));File.WriteAllLines(Receipt(profile),new[]{dir,exe});
   if(!Follow(profile,exe,Build))throw new Exception("legacy migration");
   Install(profile,dir,exe);Install(profile,dir,exe);
   if(!Matches(profile,file,exe)||Suggest(profile)!=dir||!File.ReadAllText(file).Contains("OpenTextFile"))throw new Exception("macro generation");
   var bytes=File.ReadAllBytes(file);var time=File.GetLastWriteTimeUtc(file);
   if(!Follow(profile,other,"0.12.1")||Follow(profile,exe,Build)||!Matches(profile,file,other)
      ||File.GetLastWriteTimeUtc(file)!=time||!EqualFile(file,bytes))throw new Exception("stable macro / downgrade");
   if(Follow(profile,exe,"0.12.0-preview.i18n.fix1"))throw new Exception("stable channel isolation");
   if(Remove(profile,exe)||!Remove(profile,other)||File.Exists(file))throw new Exception("macro ownership");
   Install(profile,dir,exe);File.WriteAllText(file,"manual changes");
   if(Follow(profile,other,Build))throw new Exception("manual macro protected");
   int stopped=0;
   try{Install(profile,dir,exe);}catch(IOException){stopped++;}
   try{Remove(profile,exe);}catch(IOException){stopped++;}
   if(stopped!=2||File.ReadAllText(file)!="manual changes"||File.ReadAllText(previous)!="original")throw new Exception("macro collision");
 }
}
