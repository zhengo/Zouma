#if CHECKS
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Globalization;
using System.Text;
using System.Collections.Generic;

static class LanguageTests {
 static string Var(string key)=>Environment.GetEnvironmentVariable("ZTEST_"+key);
 public static string Root=>Var("ROOT");
 public static string Display=>Var("UI");
 public static void Attach(Quick q){
  if(Root==null)return;
  var w=q.window;
  w.ShowActivated=false;w.ShowInTaskbar=false;w.Opacity=0;
  EventManager.RegisterClassHandler(typeof(Window),FrameworkElement.LoadedEvent,new RoutedEventHandler((o,e)=>{
   if(o is Window win&&o==e.OriginalSource){win.Opacity=0;win.ShowInTaskbar=false;}
  }));
  w.ContentRendered+=(s,e)=>w.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
    try{Desk.CheckLanguage(q,Root,Var("CASE"),Var("EXPECT"),int.Parse(Var("PICK")));}
    catch(Exception ex){File.AppendAllText(Path.Combine(Root,"run.log"),ex+"\n");}
    finally{w.Close();}
  }));
 }
}
partial class Desk {
 internal static void CheckLanguage(Quick q,string root,string test,string desired,int set){
  var w=q.window;
  bool en=desired=="en",capture=test=="English"||test=="Chinese";
  void Log(string msg)=>File.AppendAllText(Path.Combine(root,"run.log"),test+" "+msg+"\n");
  void Need(bool ok,string msg){if(!ok)throw new Exception(test+" "+msg);}
  void Click(Window win,string name)=>((Button)win.FindName(name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  string TextAt(string name)=>((TextBlock)w.FindName(name)).Text;
  string ButtonAt(string name)=>((Button)w.FindName(name)).Content.ToString();
  void CheckSize(DependencyObject p){
   if(p is FrameworkElement el&&!el.IsVisible)return;
   if(p is TextBlock b&&b.ActualWidth>1&&b.TextWrapping==TextWrapping.NoWrap&&b.TextTrimming==TextTrimming.None){
    var fmt=new FormattedText(b.Text,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface(b.FontFamily,b.FontStyle,b.FontWeight,b.FontStretch),b.FontSize,Brushes.Black,VisualTreeHelper.GetDpi(b).PixelsPerDip);
    if(fmt.Width>b.ActualWidth+3)Log("width review "+b.Name+" "+b.Text+" "+fmt.Width+" / "+b.ActualWidth);
   }
   for(int i=0;i<VisualTreeHelper.GetChildrenCount(p);i++)CheckSize(VisualTreeHelper.GetChild(p,i));
  }
  void Shot(Window win,string name){
   if(!capture)return;
   win.UpdateLayout();CheckSize(win);if(Environment.GetEnvironmentVariable("ZTEST_LAYOUT_ONLY")=="1")return;
   var view=(FrameworkElement)win.Content;
   var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth),(int)Math.Ceiling(view.ActualHeight),96,96,PixelFormats.Pbgra32);
   bitmap.Render(view);
   var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
   encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
   using(var stream=File.Create(Path.Combine(root,test+"-"+name+".png")))encoder.Save(stream);
  }
  Log("Windows "+Ui.WindowsLanguage()+" display "+(LanguageTests.Display??"native")+" pref "+Ui.Preference(root)+" result "+Ui.Language+" format "+CultureInfo.CurrentCulture.Name);
  Need(Ui.Language==desired&&ButtonAt("Settings")==(en?"Settings":"设置"),"startup "+w.Title);
  Need(TextAt("Hint")==Ui.T(test=="Chinese"?"GuideHole":"SelectAHoleThenClickRead"),TextAt("Hint"));
  var cat=Family.All();
  Need(new Store(root).Items.Single().name=="旧库测试 20" && !new Store(root).Beside,"old library");
  foreach(var family in cat){
   Need(!en || !Ui.Label(family.label).Any(ch=>ch>=0x4e00 && ch<=0x9fff),"translation missing "+family.id);
  }var values=new StringBuilder();
  foreach(var family in cat){
   for(int i=0;i<family.sizes.Length;i++){
    var spec=family.Make(i,family.length);
    values.AppendLine(Store.Json(NormalizeJson(Store.Parse<object>(Store.Json(spec))))+"|"+spec.Title()+"|"+spec.Key()+"|"+string.Join(",",spec.Props()));
   }
  }
  object NormalizeJson(object node){
   if(node is IDictionary<string,object> dict){
    var sorted=new SortedDictionary<string,object>(StringComparer.Ordinal);
    foreach(var field in dict)sorted.Add(field.Key,NormalizeJson(field.Value));
    return sorted;
   }
   if(node is System.Collections.IEnumerable seq&&!(node is string))return seq.Cast<object>().Select(NormalizeJson).ToArray();
   return node;
  }
  var data=Path.Combine(root,"values.txt");
  File.WriteAllText(Path.Combine(root,test+"-values.txt"),values.ToString());
  if(File.Exists(data))Need(values.ToString()==File.ReadAllText(data),"catalog or CAD property changes");
  else File.WriteAllText(data,values.ToString());
  Need(((ComboBox)w.FindName("Platform")).SelectedIndex==(test=="Chinese"?0:1),"existing platform preference");
  Need(w.Title==(en?"ZOUMA · Quick assembly":"走马 · 快速装配")+" "+Updates.Current.ToString(3),"compact title");
  Log("Title "+w.Title+" width "+w.Width);
  Shot(w,"Start");
  var model=new ModelDouble{assembly=true,sample=data,swFile=test!="Chinese"};
  q.TestHost=model;
  void Press(string name)=>Click(w,name);
  Need(((Button)w.FindName("BatchTab")).IsVisible&&!((Button)w.FindName("CoordTab")).IsVisible,"primary batch");
  Press("Other");Need(((Button)w.FindName("CoordTab")).IsVisible,"more coordinates");
  Press("CoordTab");var qty=(TextBox)w.FindName("Qty");qty.Text="101";
  Need(TextAt("Hint").StartsWith(en?"Quantity":"数量"),TextAt("Hint"));Shot(w,"Invalid");qty.Text="1";
  Press("Apply");Need(model.writes==1,"direct coordinate "+TextAt("Hint"));
  Press("RingTab");Press("Seed");Press("Axis");Shot(w,"Circular");Press("Apply");
  Need(model.writes==2&&model.lastCount==5,"direct circle");
  Press("LineTab");var two=(CheckBox)w.FindName("Two");two.IsChecked=true;two.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));Shot(w,"Linear");
  Press("BatchTab");Need(!((Button)w.FindName("CoordTab")).IsVisible,"collapse after changing command");Press("Scan");Need(ButtonAt("Apply").Contains("6"),"batch");Shot(w,"Batch");
  Press("SwapTab");Press("SwapRead");Shot(w,"Swap");
  Press("BillTab");Press("BillRead");Need(TextAt("BillTotal").Contains(en?"Known":"已知"),"BOM");Shot(w,"BOM");
  Press("PlaceTab");
  var find=(TextBox)w.FindName("Search");find.Text=en?"bearing":"轴承";Need(((ComboBox)w.FindName("PartType")).Items.Count==1,"search");find.Clear();
  Exception err=null;
  void Dialog(Window parent,string command,Action<Window> fn){
   w.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
    var owner=Application.Current.Windows.Cast<Window>().LastOrDefault(x=>x.IsVisible&&x!=parent);
    try{Need(owner!=null,"dialog "+command);fn(owner);}
    catch(Exception ex){err=ex;}
    finally{owner?.Close();}
   }));
   Click(parent,command);if(err!=null)throw err;
  }
  Need(((Button)w.FindName("AssemblyStorage")).IsVisible&&ButtonAt("AssemblyStorage")==Ui.T("StorageCatalog"),"catalog label");
  Shot(w,"StorageCatalog");
  void SelectStorage(string option,bool save){
   Dialog(w,"AssemblyStorage",owner=>{
    Need(((FrameworkElement)owner.FindName("FilesView")).IsVisible,"direct files tab");
    ((RadioButton)owner.FindName(option)).IsChecked=true;
    if(save)Click(owner,"SavePaths");
   });
  }
  SelectStorage("Beside",false);
  Need(ButtonAt("AssemblyStorage")==Ui.T("StorageCatalog"),"dismiss storage");
  SelectStorage("Beside",true);
  Need(ButtonAt("AssemblyStorage")==Ui.T("StorageBeside")&&new Store(root).Beside,"beside label");
  Shot(w,"StorageBeside");
  Dialog(w,"Settings",owner=>{
   Need(((FrameworkElement)owner.FindName("CadView")).IsVisible,"regular settings entry");
   Click(owner,"Files");
   ((RadioButton)owner.FindName("Fixed")).IsChecked=true;
   Click(owner,"SavePaths");
  });
  Need(ButtonAt("AssemblyStorage")==Ui.T("StorageCatalog")&&!new Store(root).Beside,"settings route restored");
  Log("Storage label, direct entry, cancel, save and regular settings OK");
  find.Text="M6x20";model.bore=3.4;Press("Hole");Press("Face");
  Need(TextAt("SizeText").Contains(en?"smaller":"小于")&&TextAt("SizeText").Contains("3.4"),"inline size");
  Shot(w,"Warning");
  Press("Seat1");
  model.center=true;Press("Axis");model.center=false;
  Need(ButtonAt("Apply")==Ui.F("QuickInsert",6)&&((Button)w.FindName("Apply")).IsEnabled,"combined");
  Shot(w,"Combined");
  Press("Seat3");Shot(w,"CombinedGrid");
  Press("Seat0");
  Press("Apply");Need(model.writes==3,"hole direct write");
  find.Clear();
  if(capture)Dialog(w,"Library",owner=>{
    Shot(owner,"Library");
    Dialog(owner,"New",x=>Shot(x,"Editor"));
    Dialog(owner,"Assistant",x=>Shot(x,"AI"));
  });
  Dialog(w,"Settings",owner=>{
    ((TextBox)owner.FindName("CatPath")).Text=@"D:\CADMacros\Zouma.CATScript";
    ((TextBlock)owner.FindName("SwPath")).Text=@"D:\Tools\Zouma0120\CAD\SOLIDWORKS\Zouma.swp";
    ((TextBox)owner.FindName("Location")).Text=@"D:\Tools\Zouma0120\标准件库";
    ((TextBlock)owner.FindName("Account")).Text="Windows · Demo";
    ((TextBlock)owner.FindName("Profile")).Text=@"%LOCALAPPDATA%\Zouma\Library";
    var box=(ComboBox)owner.FindName("LanguageChoice");
    Need(box.Items.Count==3&&box.SelectedIndex==Array.IndexOf(Ui.Options,Ui.Preference(root)),"saved option");
    foreach(string key in new[]{"Cad","Color","Files","Updates","About"}){
     Click(owner,key);Shot(owner,key);
     if(key=="Cad"){
      TextBlock Label(string id)=>(TextBlock)owner.FindName(id);
      Need(Label("CatRestartTitle").IsVisible&&Label("CatRestartTitle").Text==Ui.T("CatRestartBefore"),"first install hint");
      Label("CatRestartTitle").Text=Ui.T("CatWaitStart");
      Label("CatRestartBody").Text=Ui.T("CatStageReady");
      Label("CatGuide").Text=Ui.T("CatWaitHelp");
      Label("CatSteps").Visibility=Visibility.Collapsed;
      Label("CatStatus").Text=Ui.T("CatFileReady");
      Label("Footer").Text=Ui.T("CatWaitStart");
      ((Button)owner.FindName("CatMake")).Content=Ui.T("CatWaitStop");
      Shot(owner,"Waiting");
      // Render the post-install layout with a simulated successful registration.
      CatMacroCard.ShowIconGuide(owner,true,false,true,null);
      Label("CatGuide").Text=Ui.T("InToolsCustomizeCommandsMacrosDrag");
      Label("CatReg").Text=Ui.T("CatAdded");Label("CatStatus").Text=Ui.T("CatFileReady");
      Label("Footer").Text=Ui.T("CatSuccess")+"  "+Ui.T("CatIconCopied");
      ((Button)owner.FindName("CatMake")).Content=Ui.T("CatRepair");
      Need(Label("CatRestartTitle").Text.Contains(en?"Save your work":"保存工作"),"post-install hint");
      Shot(owner,"IconRestart");
      var done=(Border)owner.FindName("CatFinished");
      Need(!done.IsVisible,"no completion during restart");
      CatMacroCard.ShowIconGuide(owner,true,false,false,null,true);
      Need(done.IsVisible&&Label("CatFinishedTitle").Text.Contains(en?"close Settings":"关闭设置")&&!Label("CatGuide").IsVisible,"close Settings guidance");
      Shot(owner,"CatFinished");
      CatMacroCard.ShowIconGuide(owner,true,false,false,"CatIconBusy");
      Need(!done.IsVisible&&Label("CatSteps").IsVisible,"no completion for clipboard error");
     }
     if(key=="About"){
      string credit=en?"by duorb":"合璧 duorb 出品";
      int credits=0;
      void Inspect(DependencyObject item){
       if(item is TextBlock tb&&tb.IsVisible){
        Need(!tb.Text.Contains("若合")&&!tb.Text.ToLowerInvariant().Contains("ruohe"),"legacy credit");
        if(tb.Text==credit)credits++;
       }
       for(int i=0;i<VisualTreeHelper.GetChildrenCount(item);i++)Inspect(VisualTreeHelper.GetChild(item,i));
      }
      owner.UpdateLayout();Inspect(owner);Need(credits==3,"header, card and footer: "+credits);
      Log("About "+credit+" x "+credits);
     }
    }
    if(set>=0){
     box.SelectedIndex=set;
     Need(Ui.Preference(root)==Ui.Options[set],"choice save");
     Need(((TextBlock)owner.FindName("LanguageNote")).Text.Contains("Restart"),"restart note");
     Shot(owner,"Changed");
    }
  });
  Need(model.writes==3,"unexpected write");Log("PASS");
 }
}
#endif



