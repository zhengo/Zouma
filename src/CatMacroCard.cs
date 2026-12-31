using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

static class CopyText {
 internal static async Task<bool> Try(string value,Action<string> write=null,Func<bool> valid=null){
  if(write==null)write=Clipboard.SetText;
  for(int i=0;i<3;i++){
   if(valid!=null&&!valid())return false;
   try{write(value);return true;}
   catch(ExternalException e) when(e.ErrorCode==unchecked((int)0x800401D0)){
    if(i<2)await Task.Delay(100*(i+1));
   }catch(Exception){return false;}
  }
  return false;
 }
}

static class CatLibrary {
 internal static bool Equal(string a,string b)=>string.Equals(a.TrimEnd('\\','/'),b.TrimEnd('\\','/'),StringComparison.OrdinalIgnoreCase);
 internal static string[] Read(dynamic controller){
  object raw=controller.GetDefaultMacroLibraries();
  if(!(raw is Array data)||data.Rank!=1||data.Cast<object>().Any(x=>!(x is string)))throw new InvalidDataException();
  return data.Cast<string>().ToArray();
 }
 internal static void Change(object ctl,string folder,bool add){
  dynamic c=ctl;
  var before=Read(ctl);
  var after=add?(before.Any(s=>Equal(s,folder))?before:before.Concat(new[]{folder}).ToArray()):
             before.Where(s=>!Equal(s,folder)).ToArray();
  if(before.SequenceEqual(after))return;
  if(!before.SequenceEqual(Read(ctl)))throw new InvalidOperationException();
  try{
   c.SetDefaultMacroLibraries((object)after.Cast<object>().ToArray());
   if(!after.SequenceEqual(Read(ctl)))throw new InvalidOperationException();
   c.SaveRepository();
   if(!after.SequenceEqual(Read(ctl)))throw new InvalidOperationException();
  }catch{
   try{
    if(after.SequenceEqual(Read(ctl))){
     c.SetDefaultMacroLibraries((object)before.Cast<object>().ToArray());
     if(before.SequenceEqual(Read(ctl)))c.SaveRepository();
    }
   }catch{}
   throw;
  }
 }
 internal static object Connect(out string status){
  status="CatUnknown";
  try{
   if(V5.session==null){
    using(var self=Process.GetCurrentProcess()){
     int count=0;
     foreach(var p in Process.GetProcessesByName("CNEXT"))using(p){
      if(p.SessionId==self.SessionId&&!p.HasExited)count++;
     }
     if(count==0){status="CatOffline";return null;}
     if(count!=1){status="CatSeveral";return null;}
    }
   }
   dynamic app=V5.Connect();
   return app.SettingControllers.Item("CATScriptMacrosSettingCtrl");
  }catch{return null;}
 }
}

static class CatMacroCard {
 internal static void ShowFinished(Window form,bool done){
  ((Border)form.FindName("CatFinished")).Visibility=done?Visibility.Visible:Visibility.Collapsed;
  ((TextBlock)form.FindName("CatGuide")).Visibility=done?Visibility.Collapsed:Visibility.Visible;
  if(done){
   ((Border)form.FindName("CatRestartNotice")).Visibility=Visibility.Collapsed;
   ((TextBlock)form.FindName("CatSteps")).Visibility=Visibility.Collapsed;
  }
 }
 internal static void ShowIconGuide(Window form,bool complete,bool conflict,bool restart,string issue,bool copiedAndSelected=false){
  TextBlock T(string key)=>(TextBlock)form.FindName(key);
  var notice=(Border)form.FindName("CatRestartNotice");
  notice.Visibility=!conflict&&(!complete||restart)?Visibility.Visible:Visibility.Collapsed;
  T("CatRestartTitle").Text=Ui.T(restart?"CatRestartNow":"CatRestartBefore");
  T("CatRestartBody").Text=Ui.T(restart?"CatRestartNext":"CatRestartWhy");
  T("CatSteps").Text=Ui.T(complete?(issue??"CatRestartHint"):"CatToolbar");
  T("CatSteps").Visibility=restart||conflict?Visibility.Collapsed:Visibility.Visible;
  ShowFinished(form,complete&&!conflict&&!restart&&copiedAndSelected);
 }
 internal static void Bind(Window form,string profile,string exe,Func<string,string> pick,Action<string> message,
    Func<object> testController=null,Func<string,bool> confirm=null,Action<string> testCopy=null,Func<string,Task<bool>> activate=null){
  Button B(string key)=>(Button)form.FindName(key);
  TextBlock T(string key)=>(TextBlock)form.FindName(key);
  var path=(TextBox)form.FindName("CatPath");
  var advanced=(Expander)form.FindName("CatAdvanced");
  string folder=null;
  var iconProfile=profile;
  string installedIcon=null,iconIssue=null;
  bool copiedAndSelected=false,requested=false;
  string legacyProfile=UserLibrary.Prior(profile);
  profile=MacroInstall.ManagedProfile(profile);
  string standard=MacroInstall.DefaultFolder(profile);
  string preview=Path.GetDirectoryName(MacroInstall.DefaultFolder(legacyProfile));
  string error="CatUnknown";
  object Controller(){
#if CHECKS
   // Language snapshots use an empty profile regardless of the user's active CATIA session.
   if(testController==null&&LanguageTests.Root!=null){error="CatOffline";return null;}
#endif
#if UPDATE_TRIAL
   error="CatOffline";return null;
#else
   return testController==null?CatLibrary.Connect(out error):testController();
#endif
  }
  bool Confirm(string s)=>confirm!=null?confirm(s):Ui.Confirm(form,s,Ui.T("ZOUMA151"));
  bool Shared(string dir,string name,bool old){
   if(!Directory.Exists(dir))return false;
   return Directory.EnumerateFileSystemEntries(dir).Any(item=>!CatLibrary.Equal(item,Path.Combine(dir,name))&&
     !(old&&CatLibrary.Equal(item,standard)&&Directory.Exists(item)));
  }
  bool? Has(object c,string dir){
   try{return c==null?(bool?)null:CatLibrary.Read(c).Any(x=>CatLibrary.Equal(x,dir));}
   catch{return null;}
  }
  void Refresh(){
   folder=MacroInstall.TargetFolder(profile);
   string file=Path.Combine(folder,MacroInstall.Name);
   bool ready=MacroInstall.Matches(profile,file,exe);
   bool conflict=File.Exists(file)&&!ready&&!MacroInstall.CanUpdate(profile,folder,exe);
   var c=Controller();
   bool? added=Has(c,folder);
   bool? old=Has(c,preview);
   bool legacy=File.Exists(Path.Combine(preview,"Zouma011.CATScript"))||File.Exists(Path.Combine(legacyProfile,"macro011.txt"))||old==true;
   void State(string name,string key,bool ok){
    T(name).Text=Ui.T(key);
    T(name).Foreground=(System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(ok?"#00786A":"#835218");
   }
   path.Text=folder;path.ToolTip=folder;
   State("CatStatus",conflict?"FileMismatch":ready?"CatFileReady":"CatMissing",ready);
   State("CatReg",added==true?"CatAdded":added==false?"CatNotAdded":error,added==true);
   bool complete=ready&&added==true;
   bool restart=complete&&CatIconFiles.NeedsRestart(installedIcon);
   ShowIconGuide(form,complete,conflict,restart,iconIssue,copiedAndSelected);
   if(!conflict&&!complete){
    if(c!=null||error=="CatSeveral"){
     T("CatRestartTitle").Text=Ui.T("CatOpenBefore");
     T("CatRestartBody").Text=Ui.T("CatOpenWhy");
    }else if(ready||File.Exists(file)){
     T("CatRestartTitle").Text=Ui.T("CatStageAgain");
    }
   }
   T("CatGuide").Text=Ui.T(conflict?"CatConflict":complete?"InToolsCustomizeCommandsMacrosDrag":
    ready?"CatManualHelp":added==true?"CatMissingGuide":"CatAutoHelp");
   B("CatMake").Content=Ui.T(ready||added==true||File.Exists(file)?"CatRepair":"InstallMacro");
   B("CatMake").IsEnabled=!conflict;
   B("CatOpen").IsEnabled=Directory.Exists(folder);
   B("CatChoose").IsEnabled=!ready&&!conflict;
   B("CatRemove").IsEnabled=!conflict&&(ready||MacroInstall.Registered(profile,exe)!=""||
     (added==true&&CatLibrary.Equal(folder,standard)));
   B("CatLegacy").Visibility=legacy?Visibility.Visible:Visibility.Collapsed;
  }
  System.Threading.CancellationTokenSource waiting=null;
  form.Closed+=(s,e)=>waiting?.Cancel();
  async Task<object> Stage(string dir){
   string release=CatStartup.Release();
   string info="CatStageLater";
   if(release!=null)try{
    installedIcon=CatIconFiles.Preload(release,out string denied);
    if(denied!=null){
     message(Ui.T("CatIconRequest"));
     await form.Dispatcher.InvokeAsync(()=>{},System.Windows.Threading.DispatcherPriority.ContextIdle);
     if(!form.IsVisible)return null;
     requested=true;
     installedIcon=await CatIconFiles.Request(denied,release);
    }
    info=installedIcon!=null?"CatStageReady":"CatStageLater";
   }catch(System.ComponentModel.Win32Exception ex)when(ex.NativeErrorCode==1223){info="CatStageSkip";}
    catch{info="CatStageLater";}
   if(!form.IsVisible)return null;
   iconIssue=info=="CatStageSkip"?"CatIconCancelled":null;
   var make=B("CatMake");
   void Progress(string key){
    T("CatRestartTitle").Text=Ui.T(key);
    message(Ui.T(key));
   }
   ((Border)form.FindName("CatRestartNotice")).Visibility=Visibility.Visible;
   T("CatRestartBody").Text=Ui.T(info);
   T("CatGuide").Text=Ui.T("CatWaitHelp");
   T("CatSteps").Visibility=Visibility.Collapsed;
   T("CatStatus").Text=Ui.T("CatFileReady");
   T("CatReg").Text=Ui.T("CatOffline");
   Progress("CatWaitStart");
   using(var stop=new System.Threading.CancellationTokenSource()){
    waiting=stop;
    make.Content=Ui.T("CatWaitStop");make.IsEnabled=true;
    try{
     var ctl=await CatStartup.Wait(Controller,Progress,stop.Token);
     if(ctl==null){message(Ui.T("CatWaitExpired"));return null;}
     if(!form.IsVisible||stop.IsCancellationRequested)return null;
     if(!MacroInstall.Matches(profile,Path.Combine(dir,MacroInstall.Name),exe)||
        !CatLibrary.Equal(dir,MacroInstall.TargetFolder(profile))||CatStartup.ReadyPid()<=0){
      message(Ui.T("CatWaitChanged"));return null;
     }
     Progress("CatSelecting");
     return ctl;
    }catch(OperationCanceledException){message(Ui.T("CatWaitCancelled"));return null;}
    finally{waiting=null;make.IsEnabled=false;}
   }
  }
  async Task Install(string dir){
   if(string.IsNullOrEmpty(dir))return;
   if(CatLibrary.Equal(dir,standard))Directory.CreateDirectory(dir);
   installedIcon=null;iconIssue=null;copiedAndSelected=false;requested=false;
   ShowFinished(form,false);
   MacroInstall.Install(profile,dir,exe);
   var c=Controller();
   bool staged=c==null&&testController==null&&error=="CatOffline"&&form.IsVisible;
   if(staged){
    c=await Stage(dir);
    if(c==null)return;
   }
   string result=error=="CatOffline"?"CatStartFirst":error=="CatSeveral"?"CatMultiple":"CatManual";
   if(c!=null)try{
    CatLibrary.Change(c,dir,true);
    message(Ui.T("CatSelecting"));
    bool selected=false;
    if(activate!=null||testController==null){
     var action=activate??CatCurrentLibrary.Activate;
     selected=await action(Path.Combine(dir,MacroInstall.Name));
    }
    result=selected?"CatSuccess":"CatSelectManual";
   }catch{result="CatManual";}
   if(c==null){message(Ui.T(result));return;}
   if(staged&&iconIssue=="CatIconCancelled"){message(Ui.T(result)+"  "+Ui.T(iconIssue));return;}
   installedIcon=null;
   string iconStatus="CatIconUnavailable";
   try{
    var icon=CatIconFiles.Find(iconProfile,c!=null&&testController==null,out string denied);
    bool registered=result=="CatSuccess"||result=="CatSelectManual";
    if(icon==null&&denied!=null&&registered&&(testCopy!=null||form.IsVisible)&&!requested){
     message(Ui.T("CatIconRequest"));
     try{
      // Let WPF paint the reason before the secure desktop takes focus.
      if(testCopy==null){
       await form.Dispatcher.InvokeAsync(()=>{},System.Windows.Threading.DispatcherPriority.ContextIdle);
       if(!form.IsVisible)return;
      }
      icon=await CatIconFiles.Request(denied);
      if(icon==null)iconStatus="CatIconFailed";
     }catch(System.ComponentModel.Win32Exception ex)when(ex.NativeErrorCode==1223){
      iconStatus="CatIconCancelled";
     }catch{iconStatus="CatIconFailed";}
    }else if(icon==null){
     icon=CatIconFiles.Prepare(iconProfile);
     iconStatus="CatIconLocal";
    }
    if(icon!=null){
     if(iconStatus!="CatIconLocal")installedIcon=icon;
     bool copied=await CopyText.Try(icon,testCopy,()=>testCopy!=null||form.IsVisible);
     if(!copied)iconStatus="CatIconBusy";
     else if(iconStatus!="CatIconLocal")iconStatus="CatIconCopied";
    }
   }catch(Exception){iconStatus="CatIconUnavailable";}
   if(installedIcon==null)iconIssue=iconStatus;
   copiedAndSelected=result=="CatSuccess"&&iconStatus=="CatIconCopied";
   message(Ui.T(result)+"  "+Ui.T(iconStatus));
  }
  void Remove(bool old){
   string dir=old?preview:folder;
   string name=old?"Zouma011.CATScript":MacroInstall.Name;
   bool dedicated=old||CatLibrary.Equal(dir,standard);
   if(Directory.Exists(dir)&&(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0){message(Ui.T("CatProtected"));return;}
   if(old&&!MacroInstall.PreviewSafe(legacyProfile)){message(Ui.T("CatProtected"));return;}
   bool unregister=dedicated&&!Shared(dir,name,old);
   if(!Confirm(Ui.T(old?"CatCleanAsk":"CatUninstallAsk")+"\n"+Path.Combine(dir,name)+"\n"+
     Ui.T(unregister?"CatUnregisterNote":"CatSharedNote")))return;
   if(old?!MacroInstall.PreviewSafe(legacyProfile):File.Exists(Path.Combine(dir,name))&&!MacroInstall.Matches(profile,Path.Combine(dir,name),exe)){
    message(Ui.T("CatProtected"));return;
   }
   if(!CatLibrary.Equal(dir,old?preview:MacroInstall.TargetFolder(profile))){Refresh();return;}
   if(unregister){
    var c=Controller();
    if(c==null){Refresh();message(Ui.T("CatNeedSession"));return;}
    if(Shared(dir,name,old)){Refresh();message(Ui.T("CatProtected"));return;}
    try{CatLibrary.Change(c,dir,false);}catch{Refresh();message(Ui.T("CatKeep"));return;}
   }
   if(old)MacroInstall.RemovePreview(legacyProfile);
   else if(MacroInstall.Registered(profile,exe)!="")MacroInstall.Remove(profile,exe);
   Refresh();message(Ui.T(unregister?"CatRemoved":"CatSharedNote"));
  }
  void On(string key,Action run){
   B(key).Click+=(s,e)=>{
    if(!B(key).IsEnabled)return;
    try{run();}catch(Exception ex){try{Refresh();}catch{}message(ex.GetBaseException().Message);}
   };
  }
  bool busy=false;
  async void Begin(string dir){
   if(busy||string.IsNullOrEmpty(dir))return;
   busy=true;
   string[] commands={"CatMake","CatChoose","CatRemove","CatRefresh","CatLegacy","CatIcon","CatCopy"};
   foreach(string name in commands)B(name).IsEnabled=false;
   try{await Install(dir);}
   catch(Exception ex){message(ex.GetBaseException().Message);}
   finally{
    busy=false;
    foreach(string name in commands)B(name).IsEnabled=true;
    try{Refresh();}catch{}
   }
  }
  On("CatMake",()=>{
   if(waiting!=null){B("CatMake").IsEnabled=false;waiting.Cancel();return;}
   Begin(folder);
  });
  On("CatChoose",()=>Begin(pick(Directory.Exists(folder)?folder:"")));
  On("CatOpen",()=>{if(Directory.Exists(folder))Process.Start("explorer.exe","\""+folder+"\"");});
  On("CatRemove",()=>Remove(false));
  On("CatLegacy",()=>Remove(true));
  On("CatRefresh",()=>{Refresh();message(Ui.T("CatChecked"));});
  B("CatCopy").Click+=async (s,e)=>{
   var button=B("CatCopy");
   if(!button.IsEnabled)return;
   string source=folder;button.IsEnabled=false;
   try{
    bool copied=await CopyText.Try(source,testCopy,()=>folder==source&&(testCopy!=null||form.IsVisible));
    if(folder!=source)return;
    if(!copied){advanced.IsExpanded=true;path.Focus();path.SelectAll();path.BringIntoView();}
    message(Ui.T(copied?"CatCopied":"CatCopyBusy"));
   }finally{button.IsEnabled=true;}
  };
  Refresh();
 }
}
