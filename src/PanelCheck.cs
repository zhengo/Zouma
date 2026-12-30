#if CHECKS
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

partial class Desk {
 sealed partial class ModelDouble:IPanelHost {
  public bool current=true;
  public double bore=9;
  public bool measuredBore,center;
  public int writes,lastCount;
  public bool swFile;
  public string title=>assembly?(swFile?"Test.SLDASM":"Test.CATProduct"):(swFile?"Test.SLDPRT":"Test.CATPart");
  public string full=>title;
  public bool assembly{get;set;}
  public Frame frame;
  public string item;
  public void Target(){}
  public void Verify(){if(!current)throw new InvalidOperationException("文档已切换");}
  public Datum3 Read(bool plane){
   if(plane)return new Datum3(15*Frame.Z,Frame.Z,"plane");
   if(center)return new Datum3(25*Frame.X,Frame.Z,"axis");
   var hole=new Datum3(5*Frame.X,Frame.Z,"hole",bore);
   if(measuredBore){hole.end1=5*Frame.X;hole.end2=hole.end1+15*Frame.Z;}
   return hole;
  }
  public Seed ReadSeed()=>new Seed(null,new Frame(45*Frame.X),"seed"){path=sample};
  public int Count(Seed s,Layout layout)=>layout.Plan(s.frame,new Frame[0]).Count;
  public int Pattern(Seed s,Layout layout){writes++;return lastCount=Count(s,layout);}
  public string Destination(Spec s)=>assembly?(swFile?s.Key()+".SLDPRT":s.FileName()):null;
  public string Place(Spec s,Frame position,string approved){writes++;frame=position;item=s.name;return "";}
  public string Insert(Spec s,int n,double pitch,double x,double y,double z,string approved){
   if(n==1&&x==0&&y==0&&z==0&&approved==Destination(s)){writes++;return "";}
   if(n!=6||pitch!=35||x!=-25||y!=8.1||z!=4||!s.name.Contains("M8×35")||approved!=Destination(s))throw new Exception("coordinate payload");
   lastCount=n;writes++;return "";
  }
  public string Generate(Spec s){throw new Exception("unexpected generation");}
 }
 static void CheckWorkflow(Store db,Action<string> log){
  void Need(bool ok,string detail){if(!ok)throw new Exception(detail);}
  var q=Boot.StartPanel(db,new string[0]);var win=q.window;
  T Find<T>(string id) where T:class=>win.FindName(id) as T;
  ComboBox Menu(string id)=>Find<ComboBox>(id);
  TextBox FieldOf(string id)=>Find<TextBox>(id);
  string Label(string id)=>Find<TextBlock>(id).Text;
  bool Enabled(string id)=>Find<Button>(id).IsEnabled;
  void Press(string id)=>Find<Button>(id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Need(Menu("Platform").SelectedIndex==0,"first platform");
  foreach(var f in Family.All()){
   Menu("PartType").SelectedIndex=Family.All().FindIndex(x=>x.id==f.id);
   for(int i=0;i<f.sizes.Length;i++){
    Menu("Option").SelectedIndex=i;
    Need(Enabled("Generate")&&Label("FileName")==f.Make(i,f.length).FileName(),"picker "+f.id+" "+i+" "+Label("Hint"));
   }
  }
  Menu("PartType").SelectedIndex=0;
  Need(db.Items.Count==0&&!Enabled("Apply")&&Enabled("Generate"),"first run "+Label("Hint"));
  var model=new ModelDouble{assembly=true};
  q.TestHost=model;
  FieldOf("Search").Text="6204";Need(Menu("Option").SelectedItem.ToString()=="6204","bearing lookup");
  FieldOf("Search").Text="40X40x750";Need(Menu("Option").SelectedItem.ToString()=="40×40"&&FieldOf("Len").Text=="750","profile lookup");
  FieldOf("Search").Text="M2.5x8";Need(Menu("Option").SelectedItem.ToString()=="M2.5"&&Label("FileName").StartsWith("GB70P1M2P5X8R"),"M2.5 lookup");
  FieldOf("Search").Text="M2x6";Need(Menu("Option").SelectedItem.ToString()=="M2"&&Label("FileName").StartsWith("GB70P1M2X6R"),"M2 lookup");
  FieldOf("Search").Text="M8×35";Need(Menu("Option").SelectedItem.ToString()=="M8"&&FieldOf("Len").Text=="35","bolt lookup");
  Press("ClearSearch");Press("CoordTab");Need(Enabled("Apply"),"coordinates");
  Menu("Group").SelectedItem="紧固件";FieldOf("Search").Text="70.1";Need(Menu("PartType").Items.Count==2,"filter standard");
  Menu("PartType").SelectedIndex=1;Menu("Option").SelectedItem="M8";
  FieldOf("Len").Text="35";Menu("Material").SelectedItem="304 不锈钢";
  FieldOf("Qty").Text="6";FieldOf("X").Text="-25";FieldOf("Y").Text="8.1";FieldOf("Pitch").Text="35";
  FieldOf("FixedMass").Text="21";Need(Label("Mass").Contains("126")&&Enabled("Apply"),"count mass");
  Snap(win,"coordinates.png");var key=Label("FileName");
  FieldOf("Qty").Text="101";Need(!Enabled("Apply"),"over count");
  FieldOf("Qty").Text="6";FieldOf("Pitch").Text="0";Need(!Enabled("Apply"),"zero pitch");
  FieldOf("Pitch").Text="35";FieldOf("Z").Text="100001";Need(!Enabled("Apply"),"coordinate limit");
  FieldOf("Z").Text="4";Need(Enabled("Apply"),"coord recovery");
  win.Show();
  void Visit(bool save){
   bool hidden=false,onlyLibrary=false;
   win.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
    var lib=Application.Current.Windows.OfType<Window>().FirstOrDefault(x=>x.IsVisible&&x.FindName("Return")!=null);
    if(lib==null)return;
    try{
     hidden=!win.IsVisible;
     onlyLibrary=new[]{"Insert","Generate","Quick","Platform","Connect","Qty","X"}.All(i=>lib.FindName(i)==null);
     ((ListBox)lib.FindName("Catalog")).SelectedIndex=10;
     if(save)((Button)lib.FindName("Save")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }finally{
     if(save)((Button)lib.FindName("Return")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));else lib.Close();
    }
   }));
   Press("Library");
   Need(hidden&&onlyLibrary&&win.IsVisible,"manager roundtrip "+Label("Hint"));
  }
  Visit(true);
  Need(db.Items.Count==1&&Label("FileName")==key&&FieldOf("Search").Text=="70.1"&&FieldOf("Len").Text=="35"&&FieldOf("Qty").Text=="6"&&FieldOf("X").Text=="-25"&&FieldOf("Z").Text=="4"&&FieldOf("FixedMass").Text=="21"&&Enabled("Apply"),"retained draft");
  Press("Apply");Need(model.writes==1&&model.lastCount==6,"coordinates "+Label("Hint"));
  FieldOf("Len").Text="";Visit(false);
  Need(!Enabled("Apply")&&FieldOf("Len").Text==""&&Menu("Option").SelectedItem.ToString()=="M8","invalid draft retained");
  FieldOf("Len").Text="35";
  Press("ClearSearch");Menu("Group").SelectedItem="我的库";
  Need(Menu("PartType").Items.Count==1&&Label("FileName").StartsWith("AL")&&Enabled("Apply"),"new personal item");
  FieldOf("Search").Text="NoSuchItem";Need(!Enabled("Generate")&&!Enabled("Apply")&&Label("FileName")=="","stale part");
  Press("ClearSearch");Menu("Platform").SelectedIndex=1;
  Need(Label("FileName").EndsWith(".SLDPRT")&&File.ReadAllText(Path.Combine(db.Root,"platform.txt"))=="SW","SW");
  Menu("Group").SelectedIndex=0;FieldOf("Search").Text="轴承";Menu("Option").SelectedItem="6204";
  Menu("Material").SelectedItem="自定义";FieldOf("Custom").Text="轴承钢测试";FieldOf("Rho").Text="0";Need(!Enabled("Apply"),"density");
  FieldOf("Rho").Text="7.8";Need(Enabled("Apply"),"custom material");
  Menu("Platform").SelectedIndex=0;Need(Label("FileName").EndsWith(".CATPart"),"CAT");
  Press("PlaceTab");Press("ClearSearch");Menu("PartType").SelectedIndex=0;
  Menu("Option").SelectedItem="M6";FieldOf("Len").Text="20";
  Find<CheckBox>("Flip").IsChecked=true;FieldOf("Offset").Text="2";
  Press("Hole");Press("Face");
  for(int i=0;i<7;i++)Visit(false);
  Need(Enabled("Apply")&&model.writes==1&&Label("Hint").Contains("17")&&Label("HoleText").Contains("hole"),"position kept across visits");
  Press("Apply");
  Need(model.writes==2&&model.frame.p==5*Frame.X+17*Frame.Z&&model.frame.z==Frame.Z&&model.item.Contains("M6×20")&&!Enabled("Apply"),"hole payload "+Label("Hint"));
  Menu("Platform").SelectedIndex=1;model.assembly=false;
  Press("RingTab");Press("Seed");Press("Axis");Press("Apply");Need(model.lastCount==5&&model.writes==3,"circle");
  Press("LineTab");Press("Apply");Need(model.lastCount==3&&model.writes==4,"row");
  Find<CheckBox>("Two").IsChecked=true;FieldOf("N2").Text="3";FieldOf("N1").Text="8";Visit(false);
  Press("Apply");Need(model.lastCount==23&&model.writes==5,"matrix");
  model.current=false;Visit(false);
  Need(!Enabled("Apply")&&model.writes==5&&Label("Hint").Contains("重新读取定位"),"stale document");
  log("simulated host / lookup by size / direct coordinate placement / hidden reverse ignored / circular + single + dual linear / 11 manager visits / document change guard OK");
  Need(FieldOf("N1").Text=="8"&&Find<StackPanel>("Linear").IsVisible,"retain line tab");
  win.Close();
  void CheckEntry(string[] args,int expected){
   var entry=Boot.StartPanel(db,args);
   Need(((ComboBox)entry.window.FindName("Platform")).SelectedIndex==expected&&entry.window.FindName("Apply")!=null,"launch "+string.Join(" ",args));
   entry.window.Close();
  }
  CheckEntry(new string[0],1);CheckEntry(new[]{"/panel"},0);CheckEntry(new[]{"/swpanel"},1);
  var macro=Boot.StartPanel(db,new[]{"/panel","Macro.CATPart"});
  macro.TestHost=new ModelDouble{assembly=true};
  var platform=(ComboBox)macro.window.FindName("Platform");
  var connect=(Button)macro.window.FindName("Connect");
  Need(platform.IsEnabled,"macro switch enabled");platform.SelectedIndex=1;
  connect.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Need(((TextBlock)macro.window.FindName("Doc")).Text=="Test.CATProduct","no CATIA name check in SW mode");
  platform.SelectedIndex=0;
  connect.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Need(((TextBlock)macro.window.FindName("Hint")).Text.Contains("宏来源"),"CATIA guard restored");
  macro.window.Close();
  var s=Template();var catPath=Path.Combine(db.Root,"cat.CATPart");var swPath=Path.Combine(db.Root,"sw.SLDPRT");
  File.WriteAllText(catPath,"offline cat");File.WriteAllText(swPath,"offline sw");
  s.name="测试 CAT";db.Save(s,catPath);s.name="测试 SW";db.Save(s,swPath);
  var native=new Quick(db,false);var pick=(ComboBox)native.window.FindName("PartType");
  ((ComboBox)native.window.FindName("Group")).SelectedItem="我的库";
  Need(pick.Items.Count==2&&pick.Items.Cast<string>().Any(v=>v.Contains("测试 CAT")),"CAT attachment");
  ((ComboBox)native.window.FindName("Platform")).SelectedIndex=1;
  Need(pick.Items.Count==2&&pick.Items.Cast<string>().Any(v=>v.Contains("测试 SW")),"SW attachment");native.window.Close();
  log("87 panel choices / default and saved platform / panel + swpanel + macro / native platform filtering OK");
  log("panel / library hide and return X and button / revision / retained valid + invalid drafts / no results / coordinate guards / material / macro mode switch and restored document guard OK");
 }
}
#endif
