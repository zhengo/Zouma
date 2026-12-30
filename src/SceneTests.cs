#if CHECKS
using System;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using V=System.Windows.Media.Media3D.Vector3D;
partial class Desk {
 sealed partial class ModelDouble:ICatPicker{
  public Func<string,bool> pick;
  public bool Select(string id,string prompt)=>pick?.Invoke(id)??true;
  public V Point()=>new V(18.45,-2,37);
 }
 static void CheckScenes(Store db,Action<string> log){
  var plane=new Datum3(2*Frame.Z,-Frame.Z,"plane");
  var bore=new Datum3(new V(),Frame.Z,"bore",6.6){end1=2*Frame.Z,end2=-8*Frame.Z};
  if(bore.ReverseForBore(plane)!=true||bore.ReverseForBore(new Datum3(new V(),Frame.Z,"crossing"))!=null||
    new Datum3(new V(),Frame.Z,"edge").ReverseForBore(plane)!=null)throw new Exception("bore direction");
  plane.axis=Frame.Z;
  if(bore.ReverseForBore(plane)!=false)throw new Exception("flipped normal");
  log("trimmed cylinder / reversed normal / ambiguous crossing and edge OK");
  foreach(bool sw in new[]{false,true}){
   var model=new ModelDouble{swFile=sw,sample=Path.Combine(db.Root,"scene"+(sw?".SLDPRT":".CATPart"))};
   File.WriteAllText(model.sample,"test");
   var q=Boot.StartPanel(db,new[]{sw?"/swpanel":"/panel"});var w=q.window;
   q.TestHost=model;
   T Find<T>(string id)where T:class=>w.FindName(id) as T;
   Button Btn(string id)=>Find<Button>(id);
   void Click(string id)=>Btn(id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   bool Visible(string id)=>Find<FrameworkElement>(id).Visibility==Visibility.Visible;
   string Txt(string id)=>Find<TextBlock>(id).Text;
   void Need(bool ok,string msg){if(!ok)throw new Exception("scene "+sw+" "+msg+" "+Txt("Hint"));}
   string last=null;model.pick=k=>{last=k;return true;};
   Need(!Visible("SwapTab")&&!Visible("BillTab"),"offline");
   Click("Connect");Need(Txt("DocKind")==Ui.T("ScenePart")&&!Visible("SwapTab")&&!Visible("BillTab")&&!Btn("SwapRead").IsEnabled,"part");
   Click("SwapTab");Click("BillTab");Click("SwapRead");Click("BillRead");
   Need(!Visible("BillSection")&&!Visible("SwapSection")&&last==null,"hidden command guard");
   Need(Visible("BatchTab")&&Visible("Preselected")!=sw,"common");
   Click("Hole");Click("Face");Need(Btn("Apply").IsEnabled&&last==(sw?null:"Face"),"hole and face");
   Click("Clear");Snap(w,sw?"swpart.png":"catpart.png");Click("Face");
   if(!sw){
    model.pick=k=>false;Click("Hole");
    Need(!Btn("Apply").IsEnabled&&Txt("Hint")==Ui.T("PickCancelled")&&w.IsEnabled,"cancel");
    model.pick=k=>throw new Exception("mock selection error");Click("Hole");
    Need(!Btn("Apply").IsEnabled&&Txt("Hint").Contains("mock selection error")&&w.IsEnabled,"wrong input");
    var pre=Find<CheckBox>("Preselected");
    void Switch(bool value){pre.IsChecked=value;pre.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));}
    Switch(true);Click("Hole");Need(Btn("Apply").IsEnabled,"preselection");Switch(false);
    model.pick=k=>{last=k;return true;};
    Click("CoordTab");Click("Point");Need(Find<TextBox>("X").Text=="18.45"&&last=="Point","point");
   }
   Click("RingTab");Click("Seed");Click("Axis");Need(Visible("Linked")!=sw&&Btn("Apply").IsEnabled,"ring");
   Click("LineTab");Click("Read1");Need(Btn("Apply").IsEnabled,"line");
   Click("BatchTab");Click("Scan");Need(Btn("Apply").IsEnabled,"batch");
   model.assembly=true;Click("Connect");
   Need(Visible("SwapTab")&&Visible("BillTab")&&Txt("DocKind")==Ui.T("SceneAssembly")&&!Visible("Linked")&&!Btn("Apply").IsEnabled,"assembly");
   Need(Find<StackPanel>("Candidates").Children.Count==0&&(sw||Find<TextBox>("X").Text==""),"no stale references");
   Click("SwapTab");Click("SwapRead");Need(Btn("Apply").IsEnabled,"instance");
   model.current=false;Click("Apply");
   Need(!Visible("SwapTab")&&!Visible("SwapSection")&&model.writes==0,"stale swap");
   Click("CoordTab");Find<TextBox>("X").Text="2";Need(!Btn("Apply").IsEnabled&&!Btn("Point").IsEnabled,"disconnected editing disabled");
   model.current=true;Click("Connect");Need(Btn("Point").IsEnabled,"reconnected");Click("BillTab");Click("BillRead");Need(Btn("Apply").IsEnabled,"BOM");
   model.assembly=false;Click("Connect");Need(!Visible("BillTab")&&!Visible("BillSection")&&Find<ListBox>("BillList").Items.Count==0,"clear bill");
   if(!sw){
    model.pick=k=>{model.current=false;return true;};Click("Hole");
    Need(!Btn("Apply").IsEnabled&&!Visible("DocKind")&&model.writes==0,"switch during selection");
   }
   model.current=true;model.pick=k=>true;Click("Connect");Click("PlaceTab");
   model.bore=3.4;Find<TextBox>("Search").Text="M6x20";Click("Hole");Click("Face");
   Need(Visible("SizeNotice")&&Txt("SizeText").Contains("3.4")&&Btn("Apply").IsEnabled,"inline warning");
   Need(Visible("Flip")==sw,"CATIA single has no reverse, even with edges");
   model.measuredBore=true;Click("Hole");Need(Visible("Flip")==sw,"automatic reverse only for CATIA");
   Click("Apply");Click("Apply");Need(model.writes==1&&!Visible("SizeNotice"),"one direct write");
   model.bore=6.6;Click("Hole");Need(!Visible("SizeNotice"),"cleared small hole warning");
   Click("Clear");Click("BatchTab");Click("Scan");Find<TextBox>("Search").Text="M8x20";
   Need(Visible("Flip")&&!Btn("Apply").IsEnabled&&Txt("Hint").Contains("6.6"),"batch diameter guard");
   log("smaller hole / single click / duplicate guard / batch exclusion OK");
   w.Close();log((sw?"SW":"CATIA")+" simulated scenes / mode guards / stale target / alternate pick flow OK");
  }
 }
}
#endif
