using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Threading;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly:System.Reflection.AssemblyVersion("0.12.0.0")]
[assembly:System.Reflection.AssemblyTitle("走马 ZOUMA 0.12.0")]
[assembly:System.Reflection.AssemblyInformationalVersion("0.12.0")]
[assembly:System.Reflection.AssemblyCompany("合璧 duorb")]
[assembly:System.Reflection.AssemblyProduct("走马 ZOUMA")]
class Boot{
 internal static Quick StartPanel(Store db,string[] args){
  bool cat=args.Length>0&&(args[0]=="/panel"||args[0]=="/from");
  bool solid=args.Length>0&&args[0]=="/swpanel";
  string preference=Path.Combine(db.Root,"platform.txt");
  bool sw=solid||(!cat&&File.Exists(preference)&&File.ReadAllText(preference)=="SW");
  return new Quick(db,sw,cat&&args.Length>1?args[1]:null);
 }
 [STAThread] public static int Main(string[] args){
  if(args.Length==2&&args[0]=="--catia-icons")return CatIconFiles.InstallProtected(args[1]);
  bool check=false;
  try{
   #if CHECKS
   check=args.Length>0&&args[0]=="--check";
   if(args.Length==1&&args[0]=="--quantity")return QuantityCheck.Run();
   if(args.Length>1&&args[0]=="--array")return ArrayCheck.Run(args);
   if(args.Length>0&&args[0]=="--fit")return FitCheck.Run(args);
   if(args.Length==2&&args[0]=="--handoff"){
    check=true;dynamic obj=PanelSession.Accept(args[1]);File.WriteAllText("handoff.log",obj.GetExtensionName("test.CATPart"));return 0;
   }
   if(args.Length==1&&args[0]=="--update-test"){
    try{File.WriteAllText("update.log",Updates.Latest().GetAwaiter().GetResult().ToString());return 0;}
    catch(Exception ex){File.WriteAllText("update.log",ex.ToString());return 1;}
   }
   if(args.Length==2&&args[0]=="--tools-live")return ToolTrial.Run(args[1]);
   if(check){Desk.Check();return 0;}
   if(args.Length==1&&args[0]=="--sw")return SWCheck.Run();
   if(args.Length>0&&args[0]=="--live-tests")return Trials.Main(args.Skip(1).ToArray());
   #endif
   if(args.Length>0&&args[0]=="--zouma-apply"){Ui.Start(MacroInstall.Profile);return Upgrade.Apply(args);}
   string profileRoot=MacroInstall.Profile;
#if CHECKS
   profileRoot=LanguageTests.Root??profileRoot;
#endif
   // Small WPF viewports do not need a second hardware rendering context alongside CAD.
   RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;
   UserLibrary.Prepare(profileRoot);
   Ui.Start(profileRoot);
   if(args.Length==2&&args[0]=="--install-macro"){
    try{MacroInstall.Install(MacroInstall.Profile,args[1],System.Reflection.Assembly.GetExecutingAssembly().Location);return 0;}
    catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
   }
   if(args.Length==1&&args[0]=="--macro"){MacroInstall.Prompt(System.Reflection.Assembly.GetExecutingAssembly().Location);return 0;}
   bool cat=args.Length>0&&(args[0]=="/panel"||args[0]=="/from");
   var channel=PanelChannel.Name;
   string mutex=@"Local\ZoumaDeskStable"+System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
#if CHECKS
   if(LanguageTests.Root!=null){channel+="-"+System.Diagnostics.Process.GetCurrentProcess().Id;mutex=@"Local\"+channel;}
#endif
#if UPDATE_TRIAL
   channel+="-trial-"+UpgradeTrial.Key;mutex+="-trial-"+UpgradeTrial.Key;
#endif
   using(var m=new Mutex(false,mutex)){
    bool owns;try{owns=m.WaitOne(0);}catch(AbandonedMutexException){owns=true;}
    if(!owns){PanelChannel.Send(channel,args);return 0;}
    if(cat&&args.Length==3)V5.session=PanelSession.Accept(args[2]);
    Solid.MacroPid=PanelChannel.ProcessId(args);
    string root=profileRoot;

    var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
    var q=StartPanel(Store.ForApplication(root),args);
    q.window.SourceInitialized+=(sender,e)=>q.Listen(channel);
#if CHECKS
    LanguageTests.Attach(q);
#endif
    if(args.Length==0)MacroInstall.FollowInstalled(profileRoot);
    if(Upgrade.Restart(args)){
     bool notified=false;
     q.window.ContentRendered+=(s,e)=>{
      if(notified)return;
      notified=true;
      using(var ok=EventWaitHandle.OpenExisting(Upgrade.Signal(args[1],"started"))){
       MacroInstall.FollowInstalled(profileRoot);
       q.Updated();ok.Set();
      }
     };
    }
#if UPDATE_TRIAL
    UpgradeTrial.Attach(q,args);
#endif
    q.EnableReminder();app.Run(q.window);
    m.ReleaseMutex();
   }
   return 0;
  }catch(Exception e){
#if UPDATE_TRIAL
   UpgradeTrial.Log(e.ToString());return 1;
#else
   if(Upgrade.Restart(args))return 1;
   if(check)File.AppendAllText("checks.log",e.ToString());else MessageBox.Show(e.Message,Ui.T("ZOUMA151"));return 1;
#endif
   }
 }
}
#if CHECKS
partial class Desk {
 static void Snap(Window win,string file){
   win.UpdateLayout();var view=(FrameworkElement)win.Content;view.InvalidateMeasure();view.Measure(new Size(win.Width,win.SizeToContent==SizeToContent.Height?double.PositiveInfinity:win.Height));
   double height=win.SizeToContent==SizeToContent.Height?Math.Ceiling(view.DesiredSize.Height):win.Height;
   view.Arrange(new Rect(0,0,win.Width,height));view.UpdateLayout();
   if(Environment.GetEnvironmentVariable("ZTEST_LAYOUT_ONLY")=="1")return;
   var image=new RenderTargetBitmap((int)win.Width,(int)height,96,96,PixelFormats.Pbgra32);
   image.Render(view);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(image));using(var st=File.Create(file))enc.Save(st);
 }
 public static void Check(){
  File.WriteAllText("checks.log","");void Log(string s)=>File.AppendAllText("checks.log",s+"\r\n");
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  EventManager.RegisterClassHandler(typeof(Window),FrameworkElement.LoadedEvent,new RoutedEventHandler((o,e)=>{
   if(o is Window w&&w==e.OriginalSource){w.Opacity=0;w.ShowInTaskbar=false;}
  }));
  var root=Path.GetFullPath("checks"+DateTime.Now.ToString("HHmmssfff"));var db=new Store(root);var d=new Desk(db);
  var specs=new List<Spec>();
  foreach(var f in Family.All())for(int i=0;i<f.sizes.Length;i++){
    var s=f.Make(i,f.length);s.Validate();
    if(!Regex.IsMatch(s.FileName(),@"^[A-Za-z0-9]+\.CATPart$")||s.Key()!=s.Clone().Key())throw new Exception("Name");
    d.preview.Render(s,true);specs.Add(s);
  }
  if(specs.Select(s=>s.Key()).Distinct().Count()!=specs.Count)throw new Exception("Names");
  Log(specs.Count+" unique specs / render / roundtrip");
  if(specs.Any(s=>!(s.Volume()>0&&s.Weight()>0)))throw new Exception("Volume");
  var q=new Quick(db,false){TestHost=new ModelDouble{assembly=true}};
  void Connect(Quick panel)=>((Button)panel.window.FindName("Connect")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Connect(q);Snap(q.window,"quick.png");
  ((Button)q.window.FindName("UpdateLink")).Content="走马 0.12.0 已发布  ·  查看与下载 ↗";
  var strip=(Border)q.window.FindName("UpdateStrip");strip.Visibility=Visibility.Visible;
  Snap(q.window,"notice.png");strip.Visibility=Visibility.Collapsed;
  var swDoc=new Quick(db,true){TestHost=new ModelDouble{assembly=true,swFile=true}};Connect(swDoc);Snap(swDoc.window,"solidworks.png");swDoc.Mode(false,false,true);Snap(swDoc.window,"swxyz.png");swDoc.window.Close();q.Mode(false,false,true);Snap(q.window,"xyz.png");q.Mode(true);Snap(q.window,"array.png");
  q.window.Close();q=new Quick(db,false);
  q.Mode(true,true);Snap(q.window,"row.png");
  q.window.Close();q=new Quick(db,false){TestHost=new ModelDouble()};Connect(q);
  var two=(CheckBox)q.window.FindName("Two");two.IsChecked=true;q.Mode(true,true);Snap(q.window,"grid.png");
  if(!((TextBlock)q.window.FindName("GridInfo")).Text.Contains("12 件"))throw new Exception("Grid UI");
  ((ComboBox)q.window.FindName("Dir2")).SelectedIndex=0;
  if(!((TextBlock)q.window.FindName("Hint")).Text.Contains("平行"))throw new Exception("Parallel validation");
  q.window.Close();
  var f0=new Frame(new System.Windows.Media.Media3D.Vector3D(0,0,1)){x=Frame.Y,y=Frame.Z,z=Frame.X};
  var linear=new Layout(Frame.X+Frame.Y,4,30,Frame.Z,3,-15);
  var lines=linear.Plan(f0,new Frame[0]);
  if(lines.Count!=11||linear.Plan(f0,lines).Count!=0||Math.Abs(lines.Last().p.Z+29)>.00001||lines.Any(x=>x.x!=Frame.Y))throw new Exception("grid transform");
  foreach(Action action in new Action[]{()=>new Layout(Frame.X,4,5,-Frame.X,2,10),()=>new Layout(Frame.X,11,5,Frame.Y,10,10),()=>new Layout(Frame.X,2,0)}){
   bool threw=false;try{action();}catch{threw=true;}if(!threw)throw new Exception("invalid grid");
  }
  Log("one and two directions / oblique / reverse / count / parallel / pitch OK");
  if(File.Exists("Legacy05.v5lib")){
  var v5=new Store(Path.Combine(root,"legacy05"));
  int migrated=v5.Import("Legacy05.v5lib",m=>true);
  if(migrated<1)throw new Exception("legacy05");Log("0.5 package migrated: "+migrated);
  }
  if(File.Exists("Legacy04.v5lib")){
   var legacy=new Store(Path.Combine(root,"legacy04"));int imported=legacy.Import("Legacy04.v5lib",m=>true);
   if(imported<1)throw new Exception("0.4 legacy package");Log("0.4 package migrated: "+imported);
  }
  MacroInstall.Check(Path.Combine(root,"macro"));TestMacros(Path.Combine(root,"macro-card"),Log);
  SwFiles.Check(Path.Combine(root,"portable"));Log("SWP and toolbar icon / idempotent / conflict guard / removal OK");
  ToolChecks(db,Log);
  CheckScenes(new Store(Path.Combine(root,"scenes")),Log);
  if(File.Exists("Legacy010.v5lib")&&new Store(Path.Combine(root,"legacy010")).Import("Legacy010.v5lib",m=>true)<1)throw new Exception("0.10 migration");
  Updates.Check(Path.Combine(root,"reminder"));Log("opt in/out, cooldown, version order, redirect checks OK");
  if(File.Exists("Legacy09.v5lib")){if(new Store(Path.Combine(root,"legacy09")).Import("Legacy09.v5lib",m=>true)<1)throw new Exception("legacy 0.9");Log("0.9 package OK");}
  if(File.Exists("Legacy08.v5lib")){if(new Store(Path.Combine(root,"legacy08")).Import("Legacy08.v5lib",m=>true)<1)throw new Exception("0.8 package");Log("0.8 package OK");}
  if(File.Exists("Legacy07.v5lib")){
   int n7=new Store(Path.Combine(root,"legacy07")).Import("Legacy07.v5lib",m=>true);
   if(n7<1)throw new Exception("0.7 package");Log("0.7 package migrated: "+n7);
  }
  Log("macro install / repeat / redirect / removal / foreign script guard OK");
  Log("CATScript legacy migration, unchanged bytes and timestamp, downgrade guard and channel isolation OK");
  Log("suggested macro directory: "+MacroInstall.Suggest(MacroInstall.Profile));
  var routes=new Store(Path.Combine(root,"paths"));
  foreach(bool isSw in new[]{false,true}){
    string path=Path.Combine(routes.Root,"样例"+(isSw?".SLDASM":".CATProduct"));File.WriteAllText(path,"test");
    int rejects=0;
    foreach(string doc in new[]{null,"",Path.GetFileName(path),path+"missing"}){
      try{routes.Destination(specs[0],isSw,doc);}catch(InvalidOperationException){rejects++;}
    }
    string dest=routes.Destination(specs[0],isSw,path);
    if(rejects!=4||Path.GetDirectoryName(dest)!=routes.Root)throw new Exception("route");
    routes.Beside=false;
    try{routes.Destination(specs[0],isSw,path,dest);throw new Exception("mismatch accepted");}catch(IOException){}
    if(new Store(routes.Root).Destination(specs[0],isSw,null)!=routes.CatalogPath(specs[0],isSw))throw new Exception("fixed");
    routes.Beside=true;
  }
  Log("both formats / unsaved rejected / explicit fixed option / destination change rejected OK");
  if(File.Exists("Legacy03.v5lib")){
   var legacy=new Store(Path.Combine(root,"legacy03"));int imported=legacy.Import("Legacy03.v5lib",m=>true);
   if(imported<1)throw new Exception("0.3 legacy package");Log("0.3 package migrated: "+imported);
  }
  var item=specs.Single(o=>o.code=="GB70P1M6X20");
  foreach(var family in Family.All().Take(2)){
   if(family.sizes[family.DefaultSize]!="M6")throw new Exception("default");
   for(int j=0;j<2;j++){
    Spec mini=family.Make(j,6);
    var head=mini.layers[1];
    if(mini.layers[0].width!=2+j*.5||head.hole!=1.5+j*.5||head.width!=(j==0?3.8:4.5)||head.cut!=(j==0?1:1.1))throw new Exception("mini screw");
    if(family.id=="SET"&&Math.Abs(mini.layers[2].z+(j==0?.8:1.15))>1e-6)throw new Exception("mini washers");
   }
  }
  Log("M2 / M2.5 with and without washers, default M6 OK");
  if(Math.Abs(item.Weight()-7.62842331264627)>1e-7)throw new Exception("Mass");
  d.Get<ComboBox>("Alloys").SelectedItem="304 不锈钢";
  if(d.active.Key()==item.Key()||d.active.density!=7.9)throw new Exception("Alloy");
  d.Field("FixedMass").Text="7.1";if(d.active.Weight()!=7.1)throw new Exception("Override");
  d.Field("Length").Text="25";if(d.active.grams!=0)throw new Exception("Reset");
  Log("mass / override / reset / quick UI OK");db.Save(item);db.Save(Template());
  var file=Path.Combine(root,"share.v5lib");db.Export(file);
  var copy=new Store(root+"B");var other=item.Clone();other.name+=" 修订";copy.Save(other);
  if(copy.Import(file,msg=>true)!=2||copy.Import(file,msg=>true)!=0||new Store(copy.Root).Items.Count!=3)throw new Exception("Import");
  Log("library / merge / dedup / revision OK");
  var sample=Path.Combine(root,"OfflineFixture.CATPart");
  File.WriteAllText(sample,"Offline attachment packaging fixture only");
  {
   var saved=File.ReadAllBytes(sample);db.Save(Template(),sample);
   var lib=Path.Combine(root,"native.v5lib");db.Export(lib);
   if(copy.Import(lib,msg=>true)!=1||!File.ReadAllBytes(copy.Asset(Store.Hash(saved))).SequenceEqual(saved))throw new Exception("asset");
   Log("placeholder attachment / package hash OK");
  }
  d.List.SelectedIndex=1;d.List.SelectedIndex=0;Snap(d.w,"desk.png");
  if(File.Exists("Legacy.v5lib")){
   var legacy=new Store(Path.Combine(root,"legacy"));int imported=legacy.Import("Legacy.v5lib",m=>true);
   if(imported<1)throw new Exception("0.1 legacy package");Log("0.1 package migrated: "+imported);
  }
  if(File.Exists("Legacy02.v5lib")){
   var legacy=new Store(Path.Combine(root,"legacy02"));int imported=legacy.Import("Legacy02.v5lib",m=>true);
   if(imported<1||legacy.Items.Any(i=>i.density<=0))throw new Exception("0.2 legacy package");Log("0.2 package migrated: "+imported);
  }
  var axis=new Datum3(10*Frame.Y,Frame.X,"axis");var face=new Datum3(35*Frame.X,Frame.X,"face");
  var pt=Frame.Seat(new Datum3(46*Frame.Y,Frame.X,"hole"),face,true,2);
  if(Math.Abs(pt.p.X-33)>1e-6||(pt.z+Frame.X).Length>1e-6)throw new Exception("flip");
  var copies=pt.Pattern(axis,6,false,new Frame[0]);
  if(copies.Count!=5||pt.Pattern(axis,6,false,copies).Count!=0||pt.Pattern(axis,6,false,copies.Take(2)).Count!=3)throw new Exception("duplicate");
  bool rejected=false;try{Frame.Seat(axis,new Datum3(Frame.Y,Frame.Y,"face"),false,0);}catch{rejected=true;}
  if(!rejected)throw new Exception("wrong angle");
  Log("reverse / offset / missing instances / wrong angle OK");
  CheckWorkflow(new Store(Path.Combine(root,"panel")),Log);
  CheckCatalog(root,specs,Log);
  if(File.Exists("Legacy06.v5lib")){
    int n6=new Store(Path.Combine(root,"legacy06")).Import("Legacy06.v5lib",m=>true);
    if(n6<1)throw new Exception("0.6 package");Log("0.6 package migrated: "+n6);
  }
  d.List.SelectedIndex=10;d.preview.Reset(true);Snap(d.w,"al.png");d.ReloadMine();Snap(d.w,"mine.png");
  Log("WPF OK");Log("CLI discovery "+(Codex.Find()!=null));
  foreach(bool ai in new[]{false,true}){
    d.w.ShowInTaskbar=false;d.w.ShowActivated=false;d.w.Opacity=0;d.w.Show();
    d.w.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
      var owner=d.w.OwnedWindows.Cast<Window>().Single();Snap(owner,ai?"ai.png":"edit.png");owner.Close();
    }));
    d.Editor(ai?item:null,ai);d.w.Hide();
  }
  d.w.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
   var owner=d.w.OwnedWindows.Cast<Window>().Single();
   Snap(owner,"settings.png");
   ((TextBox)owner.FindName("CatPath")).Text=@"D:\CADMacros\Zouma.CATScript";
   ((TextBlock)owner.FindName("SwPath")).Text=@"D:\Tools\Zouma0120\CAD\SOLIDWORKS\Zouma.swp";
   ((TextBlock)owner.FindName("SwStatus")).Text="宏已就绪";
   ((Button)owner.FindName("SwMake")).Content="定位宏文件";
   Snap(owner,"entry.png");
   foreach(string tab in new[]{"Color","Files","About","Updates","Cad"}){
     ((Button)owner.FindName(tab)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Snap(owner,"settings"+tab+".png");
   }
   var toggle=(CheckBox)owner.FindName("UseTint");
   void CheckTint(bool enabled,int rgb){
    var read=new Store(db.Root);
    if(read.Tint!=rgb||read.ColorEnabled!=enabled)throw new Exception("placement tint persistence");
   }
   CheckTint(true,Store.Emerald);
   toggle.IsChecked=false;toggle.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
   CheckTint(false,Store.Emerald);
   db.SaveTint(true,0x2D48AB);CheckTint(true,0x2D48AB);
   ((Button)owner.FindName("ResetTint")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   CheckTint(true,Store.Emerald);
   Log("tint default, disable, custom, reset, preferences reloaded OK");
   owner.Close();
  }));
  Settings(d.w,db,d.Status);Log("editors / settings OK");d.w.Close();
  if(Environment.GetEnvironmentVariable("ZOUMA_TEST_ACCOUNT")=="1"){
    using(var codex=new Codex(Codex.Find())){
     try{var task=codex.Login();if(Task.WhenAny(task,Task.Delay(20000)).GetAwaiter().GetResult()!=task)throw new Exception("timeout");task.GetAwaiter().GetResult();Log("ChatGPT account OK");}
     catch(Exception e){Log("account/read: "+e.Message);}
    }
  }
 }
}

#endif

