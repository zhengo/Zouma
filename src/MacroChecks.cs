#if CHECKS
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Threading;

public class MacroTestController {
 public string[] Items={"Custom.CATVBA","Another"};
 public bool Fail;
 public object[] GetDefaultMacroLibraries()=>Items.Cast<object>().ToArray();
 public void SetDefaultMacroLibraries(object values){Items=((object[])values).Cast<string>().ToArray();}
 public void SaveRepository(){if(Fail)throw new IOException();}
}
partial class Desk {
 static void TestMacros(string root, Action<string> log){
  void Need(bool ok,string text){if(!ok)throw new Exception(text);log(text+" OK");}
  var ctl=new MacroTestController();
  var orig=ctl.Items;
  string dir=MacroInstall.DefaultFolder(root),old=Path.GetDirectoryName(dir);
  string exe=Path.Combine(root,"Zouma.exe"),file=Path.Combine(dir,MacroInstall.Name);
  Directory.CreateDirectory(root);File.WriteAllText(exe,"fixture");
  string status=null;
  int calls=0,busy=0;
  string copied=null;
  bool online=true,confirm=true;
  var w=Load("Settings");
  CatMacroCard.Bind(w,root,exe,x=>null,x=>status=x,()=>online?ctl:null,x=>confirm,x=>{
   calls++;if(calls<=busy)throw new COMException("test",unchecked((int)0x800401D0));copied=x;
  },f=>System.Threading.Tasks.Task.FromResult(File.Exists(f)));
  Button B(string id)=>(Button)w.FindName(id);
  void Click(string id)=>B(id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  void Copy(int n){
   busy=n;calls=0;copied=null;
   var originalContext=SynchronizationContext.Current;
   SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(w.Dispatcher));
   try{Click("CatCopy");}finally{SynchronizationContext.SetSynchronizationContext(originalContext);}
   var end=DateTime.UtcNow.AddSeconds(4);
   while(!B("CatCopy").IsEnabled&&DateTime.UtcNow<end){
    var frame=new DispatcherFrame();
    w.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>frame.Continue=false));Dispatcher.PushFrame(frame);Thread.Sleep(10);
   }
   Need(B("CatCopy").IsEnabled,"clipboard responsive");
  }
  var stable=Path.Combine(root,"storage","Library");
  var prior=UserLibrary.Prior(stable);
  Directory.CreateDirectory(prior);
  foreach(var n in new[]{"catalog.json","a.CATPart","b.SLDPRT","language.txt","macro-stable.txt","macro011.txt"})File.WriteAllText(Path.Combine(prior,n),"prior");
  UserLibrary.Prepare(stable);
  Need(Directory.GetFiles(stable).Length==4&&File.ReadAllText(Path.Combine(stable,"a.CATPart"))=="prior"&&
      File.Exists(Path.Combine(stable,"b.SLDPRT"))&&!File.Exists(Path.Combine(stable,"macro-stable.txt"))&&!File.Exists(Path.Combine(stable,"macro011.txt")),"stable data migrated without binding receipts");
  File.WriteAllText(Path.Combine(stable,"language.txt"),"new");UserLibrary.Prepare(stable);
  Need(File.ReadAllText(Path.Combine(stable,"language.txt"))=="new"&&File.ReadAllText(Path.Combine(prior,"language.txt"))=="prior","profile migration once, preserves original");
  Need(CatIconFiles.InstallProtected("..")!=0&&CatIconFiles.InstallProtected("B31/other")!=0&&CatIconFiles.InstallProtected(root)!=0,"icon helper rejects paths and invalid arguments");
  string EnvFor(string release){
   var dir=Path.Combine(root,release,"win_b64");
   Directory.CreateDirectory(Path.Combine(dir,"code","bin"));
   File.WriteAllText(Path.Combine(dir,"code","bin","CNEXT.exe"),"fixture");
   string envFile=Path.Combine(root,release+".txt");
   File.WriteAllLines(envFile,new[]{"CATInstallPath="+dir,"CATGraphicPath="+Path.Combine(dir,"resources","graphic","icons")});
   return envFile;
  }
  string Trusted(string release)=>Path.Combine(root,release,"win_b64","resources","graphic","icons");
  var a31=EnvFor("B31");var a32=EnvFor("B32");
  Need(CatStartup.UniqueRelease(new[]{a31,a31},Trusted)=="B31"&&CatStartup.UniqueRelease(new[]{a31,a32},Trusted)==null,"offline detection: deduplicate environments, no guessing between releases");
  File.WriteAllText(a32,"CATInstallPath="+Path.Combine(root,"B32","win_b64"));
  Need(CatStartup.UniqueRelease(new[]{a32},Trusted)==null,"unregistered icon folder not selected");
  var result=System.Threading.Tasks.Task.Run(async ()=>{
   int k=0,tries=0;bool multiple=false;
   int[] ids={0,-1,-1,12,14,14,14,14};
   var value=await CatStartup.Wait(()=>++tries==1?null:ctl,s=>multiple|=s=="CatWaitSeveral",CancellationToken.None,
    ()=>ids[Math.Min(k++,ids.Length-1)],1,2000);
   if(value!=ctl||tries!=2||!multiple)return false;
   using(var stop=new CancellationTokenSource()){
    stop.Cancel();
    try{await CatStartup.Wait(()=>ctl,s=>{},stop.Token,()=>11,1,50);return false;}
    catch(OperationCanceledException){}
   }
   return await CatStartup.Wait(()=>ctl,s=>{},CancellationToken.None,()=>-1,1,35)==null;
  }).GetAwaiter().GetResult();
  Need(result,"two-stage wait: multiple sessions, process change, COM startup retry, cancel and timeout");
  string install=Path.Combine(root,"test-b31");
  string icons=Path.Combine(install,"resources","graphic","icons");
  foreach(var size in new[]{"normal","small","large"})Directory.CreateDirectory(Path.Combine(icons,size));
  CatIconFiles.TestInstall=install;
  var target=CatIconFiles.Preload("B31",out string denied);
  CatIconFiles.TestInstall=null;
  Need(target!=null&&CatIconFiles.Deploy(root,icons,install,out denied)==target,"fresh offline icons reused after startup");
  Need(denied==null&&target==Path.Combine(icons,"normal","I_Zouma.bmp")&&File.Exists(target)&&Directory.GetFiles(icons,"*.bmp",SearchOption.AllDirectories).Length==3,"CATGraphicPath exact three sizes");
  File.WriteAllText(target,"custom");
  var expected=Path.Combine(root,"CAD","icons","normal","I_Zouma.bmp");
  Need(CatIconFiles.Deploy(root,icons,install,out denied)==null&&denied==null&&File.ReadAllText(target)=="custom","custom icon preserved, fallback local");
  Need(w.FindName("CatPermit")==null,"no separate icon permission button");
  var notice=(Border)w.FindName("CatRestartNotice");
  var title=(TextBlock)w.FindName("CatRestartTitle");
  var done=(Border)w.FindName("CatFinished");
  Need(notice.Visibility==Visibility.Visible&&title.Text==Ui.T("CatOpenBefore"),"first install notice when already running");
  CatIconFiles.TestSessionStart=DateTime.UtcNow.AddMinutes(-2);
  int prompts=0;
  CatIconFiles.TestInstall=install;
  CatIconFiles.TestWrite=(path,local)=>throw new UnauthorizedAccessException();
  CatIconFiles.TestRequest=path=>{
   prompts++;
   Need(path==icons&&status==Ui.T("CatIconRequest")&&!B("CatMake").IsEnabled,"reason shown before request, one installation in progress");
   return System.Threading.Tasks.Task.FromResult(target);
  };
  try{
   File.Delete(target);
   CatIconFiles.TestWrite=null;
   target=CatIconFiles.Deploy(root,icons,install,out denied);
   CatIconFiles.TestWrite=(path,local)=>throw new UnauthorizedAccessException();
   Click("CatMake");
   Need(prompts==1&&copied==target&&status.Contains(Ui.T("CatIconCopied"))&&File.Exists(file),"one click: permission then copy installed icon");
   Need(notice.Visibility==Visibility.Visible&&title.Text==Ui.T("CatRestartNow"),"fresh install: save and restart CATIA");
   Click("CatRefresh");
   Need(title.Text==Ui.T("CatRestartNow"),"restart guidance survives status refresh");
   CatIconFiles.TestSessionStart=DateTime.UtcNow.AddMinutes(2);
   Click("CatRefresh");
   Need(done.Visibility==Visibility.Visible&&notice.Visibility==Visibility.Collapsed&&((TextBlock)w.FindName("CatFinishedTitle")).Text==Ui.T("CatStageDone"),"close Settings hint only when selected and copied, no restart pending");
   CatIconFiles.TestSessionStart=DateTime.UtcNow.AddMinutes(-2);
   Need(prompts==1,"refresh never asks");
   CatIconFiles.TestRequest=path=>{prompts++;throw new System.ComponentModel.Win32Exception(1223);};
   copied=null;Click("CatMake");
   Need(done.Visibility==Visibility.Collapsed&&notice.Visibility==Visibility.Collapsed&&((TextBlock)w.FindName("CatSteps")).Text==Ui.T("CatIconCancelled"),"cancelled icon setup does not claim success");
   Need(prompts==2&&copied==null&&status.Contains(Ui.T("CatIconCancelled"))&&MacroInstall.Matches(root,file,exe)&&ctl.Items.Length==3,"UAC cancellation keeps macro, registration and clipboard");
   CatIconFiles.TestRequest=path=>{prompts++;return System.Threading.Tasks.Task.FromResult<string>(null);};
   Click("CatMake");
   Need(prompts==3&&status.Contains(Ui.T("CatIconFailed"))&&B("CatMake").IsEnabled,"permission failure allows repair");
   CatIconFiles.TestWrite=null;
   Click("CatMake");
   Need(prompts==3&&copied==target,"existing icons require no elevation");
   File.WriteAllText(target,"custom");Click("CatMake");
   Need(prompts==3&&File.ReadAllText(target)=="custom"&&copied==expected,"name collision does not prompt");
   CatIconFiles.TestWrite=(path,local)=>throw new UnauthorizedAccessException();
   online=false;Click("CatMake");online=true;
   Need(prompts==3&&notice.Visibility==Visibility.Visible&&title.Text==Ui.T("CatStageAgain"),"offline shows setup sequence without requesting permission");
   CatIconFiles.TestRequest=path=>{prompts++;return System.Threading.Tasks.Task.FromResult(target);};
   Click("CatMake");
   Need(prompts==4&&copied==target&&ctl.Items.Length==3,"repair can retry permission without duplicate registration");
  }finally{CatIconFiles.TestRequest=null;CatIconFiles.TestWrite=null;CatIconFiles.TestInstall=null;CatIconFiles.TestSessionStart=null;}
  busy=0;Click("CatMake");
  Need(copied==expected&&File.Exists(expected)&&status.Contains(Ui.T("CatIconLocal")),"install copies complete icon file path");
  busy=0;copied=null;Click("CatMake");
  Need(copied==expected&&ctl.Items.Length==3,"repair copies icon, no duplicate");
  Need(File.Exists(file)&&ctl.Items.SequenceEqual(orig.Concat(new[]{dir})),"install twice, no duplicate");
  var bytes=File.ReadAllBytes(file);File.Delete(file);Click("CatRefresh");
  Need(B("CatMake").Content.ToString()==Ui.T("CatRepair"),"registered folder / missing script detected");
  Click("CatMake");Need(File.ReadAllBytes(file).SequenceEqual(bytes),"regenerate missing macro");
  File.Delete(Path.Combine(root,"macro-stable.txt"));Click("CatRefresh");Click("CatMake");
  Need(MacroInstall.Matches(root,file,exe),"regenerate missing receipt");
  Copy(2);Need(calls==3&&copied==dir&&status==Ui.T("CatCopied"),"clipboard transient recovery");
  Copy(5);Need(calls==3&&copied==null&&status==Ui.T("CatCopyBusy")&&((TextBox)w.FindName("CatPath")).SelectedText==dir,"clipboard busy, manual selection");
  Copy(0);Need(calls==1&&copied==dir&&ctl.Items.Length==3,"clipboard recovery, no registration changes");
  confirm=false;Click("CatRemove");confirm=true;
  Need(File.Exists(file)&&ctl.Items.Length==3,"cancel removal");
  online=false;Click("CatRemove");online=true;
  Need(File.Exists(file)&&ctl.Items.Length==3,"no session, keep macro");
  ctl.Fail=true;Click("CatRemove");ctl.Fail=false;
  Need(File.Exists(file)&&ctl.Items.Length==3,"save failure, keep registration");
  string preview=Path.Combine(old,"Zouma011.CATScript");
  File.WriteAllText(preview,"custom");CatLibrary.Change(ctl,old,true);Click("CatRefresh");Click("CatLegacy");
  Need(File.ReadAllText(preview)=="custom"&&ctl.Items.Length==4,"custom preview protected");
  var script=typeof(MacroInstall).GetMethod("Script",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
  File.WriteAllBytes(preview,(byte[])script.Invoke(null,new object[]{root,true}));
  File.WriteAllLines(Path.Combine(root,"macro011.txt"),new[]{old,exe,"0.11.0-preview.i18n.fix7"});
  Click("CatLegacy");
  Need(!File.Exists(preview)&&!File.Exists(Path.Combine(root,"macro011.txt"))&&File.Exists(file)&&ctl.Items.SequenceEqual(orig.Concat(new[]{dir})),"clean preview, stable intact");
  Click("CatRemove");
  Need(!File.Exists(file)&&!File.Exists(Path.Combine(root,"macro-stable.txt"))&&ctl.Items.SequenceEqual(orig),"uninstall preserves other entries in order");
  Click("CatMake");
  string other=Path.Combine(dir,"user.CATScript");File.WriteAllText(other,"user");
  Click("CatRemove");
  Need(!File.Exists(file)&&File.ReadAllText(other)=="user"&&ctl.Items.Length==3,"shared folder preserved");
  w.Close();
 }
}
#endif
