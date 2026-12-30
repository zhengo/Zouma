using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

static class CatLibrary {
 internal static bool Equal(string a,string b)=>string.Equals(a.TrimEnd('\\','/'),b.TrimEnd('\\','/'),StringComparison.OrdinalIgnoreCase);
 internal static string[] Read(dynamic controller){
  object raw=controller.GetDefaultMacroLibraries();
  if(!(raw is Array data)||data.Rank!=1||data.Cast<object>().Any(x=>!(x is string)))throw new InvalidDataException();
  return data.Cast<string>().ToArray();
 }
 // Only append. Never reinterpret CATVBA file names as directories or change library order.
 internal static void Add(dynamic controller,string folder){
  string[] before=Read(controller);
  if(before.Any(s=>Equal(s,folder)))return;
  if(!before.SequenceEqual((string[])Read(controller)))throw new InvalidOperationException();
  var after=before.Concat(new[]{folder}).ToArray();
  try{
   controller.SetDefaultMacroLibraries((object)after.Cast<object>().ToArray());
   if(!after.SequenceEqual((string[])Read(controller)))throw new InvalidOperationException();
   controller.SaveRepository();
   if(!after.SequenceEqual((string[])Read(controller)))throw new InvalidOperationException();
  }catch{
   // Do not overwrite a concurrent edit, unlock policy or reset unrelated preferences.
   try{
    if(after.SequenceEqual((string[])Read(controller))){
     controller.SetDefaultMacroLibraries((object)before.Cast<object>().ToArray());
    }
   }catch{}
   throw;
  }
 }
 internal static string Register(string folder){
  try{
   if(V5.session==null){
    using(var self=Process.GetCurrentProcess()){
     int count=0;
     foreach(var p in Process.GetProcessesByName("CNEXT"))using(p){
      if(p.SessionId==self.SessionId&&!p.HasExited)count++;
     }
     if(count==0)return "CatStartFirst";
     if(count!=1)return "CatMultiple";
    }
   }
   dynamic app=V5.Connect();
   dynamic controller=app.SettingControllers.Item("CATScriptMacrosSettingCtrl");
   Add(controller,folder);
   return "CatAdded";
  }catch(Exception){return "CatManual";}
 }
}
static class CatMacroCard {
 internal static void Bind(Window form,string profile,string exe,Func<string,string> pick,Action<string> message,Func<string,string> register){
  Button B(string name)=>(Button)form.FindName(name);
  TextBlock Text(string name)=>(TextBlock)form.FindName(name);
  string folder=null;
  void Refresh(string status=null){
   folder=MacroInstall.TargetFolder(profile);
   string file=Path.Combine(folder,MacroInstall.Name);
   bool ready=MacroInstall.Registered(profile,exe)!=""&&MacroInstall.Matches(profile,file,exe);
   bool conflict=File.Exists(file)&&!ready&&!MacroInstall.CanUpdate(profile,folder,exe);
   bool added=ready&&status=="CatAdded";
   Text("CatPath").Text=folder;Text("CatPath").ToolTip=file;
   Text("CatStatus").Text=Ui.T(conflict?"FileMismatch":added?"CatAdded":ready?"CatFileReady":"NotSetUp");
   Text("CatStatus").Foreground=new System.Windows.Media.SolidColorBrush(conflict?System.Windows.Media.Color.FromRgb(156,73,43):ready?System.Windows.Media.Color.FromRgb(0,123,112):System.Windows.Media.Color.FromRgb(105,127,145));
   Text("CatGuide").Text=Ui.T(added?"InToolsCustomizeCommandsMacrosDrag":ready?status??"CatFileHelp":"CatAutoHelp");
   Text("CatSteps").Text=Ui.T(added?"CatTestMacro":ready?"CatManualHelp":"CatFirstHelp");
   B("CatMake").Content=Ui.T(ready?"CatVerify":"InstallMacro");
   B("CatOpen").IsEnabled=Directory.Exists(folder);
   B("CatRemove").IsEnabled=ready;
   B("CatChoose").Visibility=ready?Visibility.Collapsed:Visibility.Visible;
  }
  void Install(string dir){
   if(dir==null)return;
   if(CatLibrary.Equal(dir,MacroInstall.DefaultFolder(profile)))Directory.CreateDirectory(dir);
   MacroInstall.Install(profile,dir,exe);
   Refresh();
   string status=register(dir);
   Refresh(status);
   message(Ui.T(status=="CatAdded"?"CatSuccess":status));
  }
  void On(string key,Action run){
   B(key).Click+=(s,e)=>{
    if(!B(key).IsEnabled)return;
    try{run();}catch(Exception ex){MessageBox.Show(form,ex.Message,Ui.T("ZOUMA151"),MessageBoxButton.OK,MessageBoxImage.Warning);}
   };
  }
  On("CatMake",()=>Install(folder));
  On("CatChoose",()=>Install(pick(Directory.Exists(folder)?folder:"")));
  On("CatCopy",()=>{Clipboard.SetText(folder);message(Ui.T("CatCopied"));});
  On("CatOpen",()=>{if(Directory.Exists(folder))Process.Start("explorer.exe","\""+folder+"\"");});
  On("CatRemove",()=>{
   string path=MacroInstall.Registered(profile,exe);
   if(!Ui.Confirm(form,Ui.T("RemoveThisVersionSMacro")+Ui.T("Question")+path+Ui.T("CatRemoveNote"),Ui.T("ZOUMA151")))return;
   if(MacroInstall.Remove(profile,exe))message(Ui.T("MacroRemovedLibraryAndGeneratedParts"));
   Refresh();
  });
  Refresh();
 }
}

