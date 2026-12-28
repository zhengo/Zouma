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
 public static void Settings(Window w,Store data,Action<string> Status){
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
    try{a();}catch(Exception ex){MessageBox.Show(form,ex.GetBaseException().Message,"走马",MessageBoxButton.OK,MessageBoxImage.Warning);}
  };
  void Open(string dir){
   if(!Directory.Exists(dir))throw new DirectoryNotFoundException("目录不存在 "+dir);
   Process.Start("explorer.exe","\""+dir+"\"");
  }
  string Pick(string path,string label){
   using(var dlg=new Forms.FolderBrowserDialog{SelectedPath=path,Description=label}){
    return dlg.ShowDialog(new OwnerHandle(form))==Forms.DialogResult.OK?dlg.SelectedPath:null;
   }
  }
  void Message(string text){Tt("Footer").Text=text;Tt("Footer").ToolTip=text;}
  void Tab(string n){
   foreach(string name in new[]{"Cad","Files","Updates","About"}){
    bool active=name==n;
    B(name).Background=Ink(active?"#DDF3EF":"#FFFFFF");
    B(name).Foreground=Ink(active?"#006F64":"#526B80");
    B(name).FontWeight=active?FontWeights.SemiBold:FontWeights.Normal;
    Find<FrameworkElement>(name+"View").Visibility=active?Visibility.Visible:Visibility.Collapsed;
   }
   Find<ScrollViewer>("Scroll").ScrollToTop();B("SavePaths").Visibility=n=="Files"?Visibility.Visible:Visibility.Collapsed;
   Message(n=="Cad"?"宏文件只负责启动面板。首次使用需在 CAD 内绑定按钮。":n=="Files"?"更改目录不会移动旧文件或重定向装配。":"若合 RUOHE 出品");
  }
  foreach(string n in new[]{"Cad","Files","Updates","About"})On(n,()=>Tab(n));
  string catDir=null;
  void Info(string key,bool ready,bool conflict,string path){
   var t=Tt(key+"Status");t.Text=conflict?"文件不一致":ready?"宏已就绪":"待配置";
   t.Foreground=Ink(conflict?"#9C492B":ready?"#007B70":"#697F91");
   Tt(key+"Path").Text=path;Tt(key+"Path").ToolTip=path;
   B(key+"Remove").IsEnabled=ready;
  }
  void Refresh(){
   var own=MacroInstall.Registered(profile,exe);
   catDir=own==""?MacroInstall.Suggest(profile):Path.GetDirectoryName(own);
   string file=own!=""?own:Path.Combine(catDir,MacroInstall.Name);
   bool ready=own!=""&&MacroInstall.Matches(file,exe);
   Info("Cat",ready,!ready&&own!=""&&File.Exists(file),catDir==""?"请选择 CATIA 目录宏库":file);
   B("CatOpen").IsEnabled=Directory.Exists(catDir);
   B("CatMake").Content=ready?"更新宏":"写入目录宏库";
   bool swReady=SwFiles.Ready(exe);
   Info("Sw",swReady,!swReady&&File.Exists(SwFiles.Macro(exe)),SwFiles.Macro(exe));
   B("SwOpen").IsEnabled=Directory.Exists(SwFiles.Folder(exe));
   B("SwMake").Content=swReady?"定位宏文件":"生成宏与图标";
  }
  On("CatMake",()=>{
    string dir=Pick(catDir,"选择 CATIA 已添加的目录宏库，将写入 "+MacroInstall.Name);
    if(dir==null)return;
    MacroInstall.Install(profile,dir,exe);Refresh();Message("已写入宏库。请在 CATIA 中添加宏按钮。");
  });
  On("SwMake",()=>{
    if(!SwFiles.Ready(exe)){SwFiles.Change(exe,false);Refresh();}
    Process.Start("explorer.exe","/select,\""+SwFiles.Macro(exe)+"\"");
    Message("选择 Zouma010.swp，入口为 Zouma091.main。");
  });
  foreach(string key in new[]{"Cat","Sw"}){
    On(key+"Open",()=>Open(key=="Cat"?catDir:SwFiles.Folder(exe)));
    On(key+"Remove",()=>{
     string path=key=="Cat"?MacroInstall.Registered(profile,exe):SwFiles.Macro(exe);
     if(MessageBox.Show(form,"移除此版本的宏"+(key=="Sw"?"和图标":"")+"？\n"+path+"\n工具栏按钮需在 CAD 内移除。","走马",MessageBoxButton.OKCancel,MessageBoxImage.Question)!=MessageBoxResult.OK)return;
     if(key=="Sw")SwFiles.Change(exe,true);else MacroInstall.Remove(profile,exe);
     Refresh();Message("已移除宏，个人库和生成的零件保持原样。");
    });
  }
  var loc=Find<TextBox>("Location");loc.Text=data.Parts;
  var beside=Find<RadioButton>("Beside");beside.IsChecked=data.Beside;Find<RadioButton>("Fixed").IsChecked=!data.Beside;
  Tt("Profile").Text=profile;Tt("Account").Text="Windows  ·  "+Store.User;
  Tt("Version").Text="走马  "+Assembly.GetExecutingAssembly().GetName().Version.ToString(2);
  On("OpenProgram",()=>Open(Path.GetDirectoryName(exe)));
  On("OpenProfile",()=>Open(profile));
  On("Choose",()=>loc.Text=Pick(loc.Text,"选择标准件库根目录")??loc.Text);
  On("Default",()=>loc.Text=data.DefaultParts);
  On("SavePaths",()=>{
    if(!string.Equals(loc.Text,data.Parts,StringComparison.OrdinalIgnoreCase))data.SetParts(loc.Text);
    data.Beside=beside.IsChecked==true;
    var msg=data.Beside?"已保存，装配零件跟随总成目录。":"已保存，装配直接引用标准件库。";
    Message(msg);Status(msg);
  });
  Updates.Bind(form,profile);Tab("Cad");Refresh();form.ShowDialog();
 }
}
