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
  var parent=new Frame(Frame.X*100){x=Frame.Y,y=-Frame.X};
  var child=parent.Compose(new Frame(Frame.X*20));
  var local=new Frame(Frame.X*10){x=-Frame.Y,y=Frame.X};
  var expected=new Frame(Frame.X*100+Frame.Y*30);
  if(!child.Compose(local).Same(expected)||!child.Inverse().Compose(expected).Same(local))
   throw new Exception("nested occurrence transform");
  log("nested assembly rotation / translation / local inverse OK");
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
   Need(!Visible("QtyCheck")&&!Visible("AssemblyStorage")&&!Visible("BranchRow")&&!Visible("SwapTab")&&!Visible("BillTab"),"offline");
   Need(Btn("BatchTab").Parent==Btn("PlaceTab").Parent&&Btn("CoordTab").Parent==Find<FrameworkElement>("ToolRow"),"frequent actions");
   Click("Other");Need(Visible("OtherTools"),"tools open");
   Click("CoordTab");Need(Visible("OtherTools")&&Visible("CoordSection"),"XYZ via more");
   Click("BatchTab");Need(!Visible("OtherTools")&&Visible("BatchSection"),"direct batch");
   Click("PlaceTab");Click("Other");
   Click("ToggleSearch");Need(Visible("Filters"),"filters open");
   Click("MaterialButton");Need(Visible("More")&&Find<Expander>("More").IsExpanded,"material opens");
   Click("MaterialButton");Need(!Visible("More"),"material closes");
   Click("ToggleSearch");Click("Other");Need(!Visible("OtherTools")&&!Visible("Filters"),"tools close");
   Click("Connect");Need(Visible("QtyCheck")==!sw&&!Visible("AssemblyStorage")&&Txt("DocKind")==Ui.T("ScenePart")&&!Visible("SwapTab")&&!Visible("BillTab")&&!Btn("SwapRead").IsEnabled,"part");
   Click("SwapTab");Click("BillTab");Click("SwapRead");Click("BillRead");
   Need(!Visible("BillSection")&&!Visible("SwapSection")&&last==null,"hidden command guard");
   Need(Visible("BatchTab")&&Visible("Preselected")!=sw,"common");
  void PatternScenarios(){
    void Toggle(bool value)=>Click(value?"Seat1":"Seat0");
    var step=Find<TextBox>("Pitch1");
    int before=model.writes;
    Click("Hole");Click("Face");Toggle(true);
    Need(!Btn("Apply").IsEnabled&&!Visible("SeedRow")&&Visible("Circular"),"axis required");
    Click("Axis");Need(!Btn("Apply").IsEnabled,"axis through first hole");
    model.center=true;Click("Axis");model.center=false;
    Need(Btn("Apply").IsEnabled&&last==(sw?null:"Axis"),"axis picked");
    Snap(w,sw?"swcombined.png":"combined.png");
    Click("Apply");Need(model.writes==before+1&&model.lastCount==6&&!Btn("Apply").IsEnabled&&Visible("PatternRow"),"place full ring");
    Click("Hole");Click("Seat2");
    step.Text="0";Need(!Btn("Apply").IsEnabled,"zero pitch");step.Text="30";
    Click("Apply");Need(model.lastCount==4&&model.writes==before+2,"place row");
    Click("Hole");Click("Seat3");
    var two=Find<CheckBox>("Two");two.IsChecked=true;
    Find<ComboBox>("Dir2").SelectedIndex=0;Need(!Btn("Apply").IsEnabled,"parallel");
    Find<ComboBox>("Dir2").SelectedIndex=1;
    var n=Find<TextBox>("N2");n.Text="30";Need(!Btn("Apply").IsEnabled,"max 100");n.Text="3";
    Snap(w,sw?"swcombinedGrid.png":"combinedGrid.png");
    Click("Apply");Need(model.lastCount==12&&model.writes==before+3,"place grid");
    two.IsChecked=false;step.Text="35";Click("Seat0");
    Click("Clear");Click("Hole");Click("Face");Toggle(true);
    Click("RingTab");Need(Visible("SeedRow")&&!Visible("PatternRow")&&!Btn("Apply").IsEnabled,"standalone seed required");
    Click("PlaceTab");Need(Visible("PatternRow"),"no sticky pattern");
    Click("Clear");last=null;model.writes=before;log("Combined: ring, row, grid, same-axis/parallel/limits rejected; tabs preserved "+sw+" OK");
  }
  PatternScenarios();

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
   Need(!Visible("QtyCheck")&&Visible("AssemblyStorage")&&Visible("SwapTab")&&Visible("BillTab")&&Txt("DocKind")==Ui.T("SceneAssembly")&&!Visible("Linked")&&!Btn("Apply").IsEnabled,"assembly");
   Need(Find<StackPanel>("Candidates").Children.Count==0&&(sw||Find<TextBox>("X").Text==""),"no stale references");
   Click("SwapTab");Click("SwapRead");Need(Btn("Apply").IsEnabled,"instance");
   model.current=false;Click("Apply");
   Need(!Visible("SwapTab")&&!Visible("SwapSection")&&model.writes==0,"stale swap");
   Click("CoordTab");Find<TextBox>("X").Text="2";Need(!Btn("Apply").IsEnabled&&!Btn("Point").IsEnabled,"disconnected editing disabled");
   model.current=true;Click("Connect");Need(Btn("Point").IsEnabled,"reconnected");Click("BillTab");Click("BillRead");Need(Btn("Apply").IsEnabled,"BOM");
   model.assembly=false;Click("Connect");Need(!Visible("AssemblyStorage")&&!Visible("BillTab")&&!Visible("BillSection")&&Find<ListBox>("BillList").Items.Count==0,"clear bill");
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
