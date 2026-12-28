using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// Generated only on request from the portable client. Do not edit CATSettings or VBA projects.
static class MacroInstall {
 public const string Name="Zouma010.CATScript";
 const string Title="走马 ZOUMA 0.10  ·  CATIA 入口";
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
  If Err.Number <> 0 Then MsgBox Err.Description & vbCrLf & exe, 48, ""Zouma 0.10""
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
 public static string Profile {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Zouma","Library010");}}
 static string Receipt(string profile){return Path.Combine(profile,"macro010.txt");}
 static string[] Record(string profile){
   string record=Receipt(profile);
   if(File.Exists(record)){
     string[] a=File.ReadAllLines(record);
     if(a.Length==2&&Path.IsPathRooted(a[0])&&Path.IsPathRooted(a[1])&&Path.GetFileName(a[1])=="Zouma.exe")return a;
   }
   return new[]{"",""};
 }
 static bool Same(string a,string b){return string.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
 static byte[] Script(string exe){
   var expr=new StringBuilder("  exe = \"\"");
   for(int i=0;i<exe.Length;i++){
    if(i%24==0)expr.Append("\n  exe = exe");
    expr.Append(" & ChrW(").Append((int)exe[i]).Append(")");
   }
   return Encoding.ASCII.GetBytes(Body.Replace("\r","").Replace("@PATH@",expr.ToString()).Replace("\n","\r\n")+"\r\n");
 }
 public static bool Matches(string file,string exe){
   return File.Exists(file)&&new FileInfo(file).Length<65536&&File.ReadAllBytes(file).SequenceEqual(Script(exe));
 }
 public static string Suggest(string profile){
   string saved=Record(profile)[0];
   if(saved!=""&&Directory.Exists(saved))return saved;
   // The V5 preference format varies. Only use existing local directories as a suggestion.
   try{
     var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"DassaultSystemes","CATSettings","Scripting.CATSettings");
     if(File.Exists(path)&&new FileInfo(path).Length<2097152){
       var bytes=File.ReadAllBytes(path);
       foreach(var enc in new[]{Encoding.Default,Encoding.UTF8}){
         foreach(Match m in Regex.Matches(enc.GetString(bytes),@"[A-Za-z]:\\[^\x00-\x1f<>""|?*:]+")){
           string dir=m.Value.TrimEnd('\\');
           if(!Directory.Exists(dir))dir=Path.GetDirectoryName(dir);
           if(Directory.Exists(dir)&&Directory.EnumerateFiles(dir,"*.CATScript").Any())return dir;
         }
       }
     }
   }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
   return "";
 }
 public static void Install(string profile,string folder,string exe){
   folder=Path.GetFullPath(folder);exe=Path.GetFullPath(exe);
   if(!File.Exists(exe)||!Same(Path.GetFileName(exe),"Zouma.exe")||!Directory.Exists(folder))throw new IOException("请检查走马程序和所选宏库目录。");
   string file=Path.Combine(folder,Name);var old=Record(profile);
   if(old[0]!=""&&!Same(old[0],folder)&&Matches(Path.Combine(old[0],Name),old[1]))
      throw new IOException("本版入口已在其他宏库中。请先移除旧入口，再改用新目录。\n"+old[0]);
   bool replace=File.Exists(file)&&!Matches(file,exe);
   if(replace&&(!Same(old[0],folder)||!Matches(file,old[1])))throw new IOException("已有同名脚本，内容与上次安装记录不符，未覆盖。\n"+file);
   Directory.CreateDirectory(profile);
   if(!Matches(file,exe)){
     string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
     try{
       File.WriteAllBytes(temp,Script(exe));
       if(replace)File.Replace(temp,file,null);else File.Move(temp,file);
     }finally{if(File.Exists(temp))File.Delete(temp);}
   }
   if(!Matches(file,exe))throw new IOException("宏文件写入后核对失败。\n"+file);
   File.WriteAllLines(Receipt(profile),new[]{folder,exe});
 }
 public static bool Remove(string profile,string exe){
   var old=Record(profile);
   if(!Same(old[1],Path.GetFullPath(exe)))return false;
   string file=Path.Combine(old[0],Name);
   if(!Directory.Exists(old[0]))throw new IOException("宏库目录不可用，保留安装记录。\n"+old[0]);
   if(File.Exists(file)){
     if(!Matches(file,exe))throw new IOException("宏已修改，保留现有内容。\n"+file);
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
     var answer=MessageBox.Show("将 "+Name+" 安装到以下目录？\n\n"+dir+"\n\n是    使用该目录，更新本版入口至当前程序\n否    选择其他目录\n取消    跳过宏安装",Title,MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);
     if(answer==DialogResult.Cancel)return;
     if(answer==DialogResult.No)dir="";
   }
   if(dir==""){
     using(var dlg=new FolderBrowserDialog{Description="选择 CATIA 已添加的目录宏库。取消可跳过。"}){
       if(dlg.ShowDialog()!=DialogResult.OK)return;
       dir=dlg.SelectedPath;
     }
   }
   Install(Profile,dir,exe);
   MessageBox.Show("入口已就绪\n"+Path.Combine(dir,Name)+"\n\n在 CATIA 中按 Alt+F8 运行该宏。若找不到，请将此文件夹添加为目录宏库。\n\n首次添加按钮时，在「工具 → 自定义 → 命令 → 宏」中将它拖到工具栏。",Title);
 }
 public static void Check(string root){
   string dir=Path.Combine(root,"已有宏库"),profile=Path.Combine(root,"用户");
   string exe=Path.Combine(root,"程序 中文","Zouma.exe"),other=Path.Combine(root,"Zouma.exe");
   Directory.CreateDirectory(dir);Directory.CreateDirectory(Path.GetDirectoryName(exe));
   File.WriteAllText(exe,"test");File.WriteAllText(other,"copy");
   string file=Path.Combine(dir,Name),previous=Path.Combine(dir,"V5Parts08.CATScript");
   File.WriteAllText(previous,"original");
   Install(profile,dir,exe);Install(profile,dir,exe);
   if(!Matches(file,exe)||Suggest(profile)!=dir||!File.ReadAllText(file).Contains("ChrW(20013)"))throw new Exception("macro generation");
   Install(profile,dir,other);
   if(Remove(profile,exe)||!Remove(profile,other)||File.Exists(file))throw new Exception("macro ownership");
   Install(profile,dir,exe);File.WriteAllText(file,"manual changes");
   int stopped=0;
   try{Install(profile,dir,exe);}catch(IOException){stopped++;}
   try{Remove(profile,exe);}catch(IOException){stopped++;}
   if(stopped!=2||File.ReadAllText(file)!="manual changes"||File.ReadAllText(previous)!="original")throw new Exception("macro collision");
 }
}
