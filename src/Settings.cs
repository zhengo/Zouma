using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Forms=System.Windows.Forms;
partial class Desk {
 sealed class OwnerHandle:Forms.IWin32Window{
   public IntPtr Handle{get;}
   public OwnerHandle(Window w){Handle=new WindowInteropHelper(w).Handle;}
 }
 public static void Settings(Window w,Store data,Action<string> Status,bool openFiles=false,ReleaseFeed.Release offer=null){
  Window form=Load("Settings");
  form.Owner=w;
  form.MaxWidth=SystemParameters.WorkArea.Width;
  form.MaxHeight=SystemParameters.WorkArea.Height-8;
  string exe=Assembly.GetExecutingAssembly().Location;
  string profile=data.Root;
  T Find<T>(string n) where T:class=>form.FindName(n) as T;
  Button B(string n)=>Find<Button>(n);
  TextBlock Tt(string n)=>Find<TextBlock>(n);
  void On(string n,Action a)=>B(n).Click+=(sender,e)=>{
    try{a();}catch(Exception ex){MessageBox.Show(form,ex.GetBaseException().Message,Ui.T("ZOUMA151"),MessageBoxButton.OK,MessageBoxImage.Warning);}
  };
  void Open(string dir){
   if(!Directory.Exists(dir))throw new DirectoryNotFoundException(Ui.T("FolderNotFound")+dir);
   Process.Start("explorer.exe","\""+dir+"\"");
  }
  string Pick(string path,string label){
   using(var dlg=new Forms.FolderBrowserDialog{SelectedPath=path,Description=label}){
    return dlg.ShowDialog(new OwnerHandle(form))==Forms.DialogResult.OK?dlg.SelectedPath:null;
   }
  }
  void Message(string text){Tt("Footer").Text=text;Tt("Footer").ToolTip=text;}
  void Tab(string n){
   foreach(string name in new[]{"Cad","Color","Files","Updates","About"}){
    bool active=name==n;
    B(name).Background=Ink(active?"#DDF3EF":"#FFFFFF");
    B(name).Foreground=Ink(active?"#006F64":"#526B80");
    B(name).FontWeight=active?FontWeights.SemiBold:FontWeights.Normal;
    Find<FrameworkElement>(name+"View").Visibility=active?Visibility.Visible:Visibility.Collapsed;
   }
   Find<ScrollViewer>("Scroll").ScrollToTop();B("SavePaths").Visibility=n=="Files"?Visibility.Visible:Visibility.Collapsed;
   Message(n=="Cad"?Ui.T("MacrosLaunchThePanelAssignA"):n=="Files"?Ui.T("ChangingFoldersDoesNotMoveFiles"):Ui.T("ByRUOHE"));
  }
  foreach(string n in new[]{"Cad","Color","Files","Updates","About"})On(n,()=>Tab(n));
  ColorSettings(form,data,Message);
  CatMacroCard.Bind(form,profile,exe,path=>Pick(path,Ui.T("SelectARegisteredCATIAMacroFolder")+MacroInstall.Name),Message);
  B("CatIcon").Click+=async (sender,e)=>{
   try{
    var file=CatIconFiles.FindOrInstall(profile,CatLibrary.Connect(out _)!=null,out bool configured);
    bool copied=await CopyText.Try(file,null,()=>form.IsVisible);
    Message(Ui.T(copied?(configured?"CatIconPathHelp":"CatIconLocal"):"CatIconBusy"));
    Process.Start("explorer.exe","/select,\""+file+"\"");
   }catch(Exception ex){Message(Ui.T("CatIconUnavailable")+" "+ex.GetBaseException().Message);}
  };
  void Info(string key,bool ready,bool conflict,string path){
   var t=Tt(key+"Status");t.Text=conflict?Ui.T("FileMismatch"):ready?Ui.T("Ready"):Ui.T("NotSetUp");
   t.Foreground=Ink(conflict?"#9C492B":ready?"#007B70":"#697F91");
   Tt(key+"Path").Text=path;Tt(key+"Path").ToolTip=path;
   B(key+"Remove").IsEnabled=ready;
  }
  void Refresh(){
   bool swReady=SwFiles.Ready(exe);
   Info("Sw",swReady,!swReady&&File.Exists(SwFiles.Macro(exe)),SwFiles.Macro(exe));
   B("SwOpen").IsEnabled=Directory.Exists(SwFiles.Folder(exe));
   B("SwMake").Content=swReady?Ui.T("LocateMacro"):Ui.T("CreateMacroIcon");
  }
  On("SwMake",()=>{
    if(!SwFiles.Ready(exe)){SwFiles.Change(exe,false);Refresh();}
    Process.Start("explorer.exe","/select,\""+SwFiles.Macro(exe)+"\"");
    Message(Ui.T("SelectZouma011SwpAndMethodZouma091"));
  });
  On("SwOpen",()=>Open(SwFiles.Folder(exe)));
  On("SwRemove",()=>{
   if(!Ui.Confirm(form,Ui.T("RemoveThisVersionSMacro")+Ui.T("AndIcon")+Ui.T("Question")+SwFiles.Macro(exe)+Ui.T("RemoveTheToolbarButtonInCAD"),Ui.T("ZOUMA151")))return;
   SwFiles.Change(exe,true);Refresh();Message(Ui.T("MacroRemovedLibraryAndGeneratedParts"));
  });
  var loc=Find<TextBox>("Location");loc.Text=data.Parts;
  var beside=Find<RadioButton>("Beside");beside.IsChecked=data.Beside;Find<RadioButton>("Fixed").IsChecked=!data.Beside;
  Tt("Profile").Text=profile;Tt("Account").Text="Windows  ·  "+Store.User;
  Tt("Version").Text=Ui.T("ZOUMA561")+Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;
  On("OpenProgram",()=>Open(Path.GetDirectoryName(exe)));
  On("OpenProfile",()=>Open(profile));
  On("Choose",()=>loc.Text=Pick(loc.Text,Ui.T("SelectThePartsCatalogRootFolder"))??loc.Text);
  On("Default",()=>loc.Text=data.DefaultParts);
  On("SavePaths",()=>{
    if(!string.Equals(loc.Text,data.Parts,StringComparison.OrdinalIgnoreCase))data.SetParts(loc.Text);
    data.Beside=beside.IsChecked==true;
    var msg=data.Beside?Ui.T("SavedPartsWillBeStoredBeside"):Ui.T("SavedAssembliesWillReferenceTheCatalog");
    Message(msg);Status(msg);
  });
  Ui.Bind(form,profile);Updates.Bind(form,profile,offer);Tab(offer!=null?"Updates":openFiles?"Files":"Cad");Refresh();form.ShowDialog();
 }
}
