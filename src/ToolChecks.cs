#if CHECKS
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using V=System.Windows.Media.Media3D.Vector3D;
partial class Desk {
 sealed partial class ModelDouble:ITools {
  public string sample;
  public List<Datum3> Holes(bool scan,out Datum3 plane){
   plane=scan?new Datum3(10*Frame.Z,Frame.Z,"平面"):null;
   return HoleSet.Unique(Enumerable.Range(0,6).Select(i=>new Datum3(36*Frame.Turn(Frame.X,Frame.Z,Math.PI*i/3),Frame.Z,"圆边",6.6))
    .Concat(new[]{new Datum3(36*Frame.X+Frame.Z,-Frame.Z,"圆柱",6.6),new Datum3(Frame.Z,Frame.Z,"圆柱",20)}));
  }
  public List<Frame> Vacant(string f,List<Frame> wanted)=>wanted.Skip(1).ToList();
  public string Batch(Spec s,List<Frame> f,string path){lastCount=f.Count;writes++;return path;}
  public string Swap(Seed old,Spec s,string path){writes++;return path;}
  public List<BomItem> Bill(bool flat)=>new List<BomItem>{
   new BomItem{name="内六角圆柱头螺钉 M6×20",number="GB70",path="A.CATPart",grams=7.628m,material="碳钢",qty=5},
   new BomItem{name="内六角圆柱头螺钉 M6×20",number="GB70",path="A.CATPart",grams=7.628m,material="碳钢"},
   new BomItem{name="试验法兰",number="FLANGE",path="FL.CATPart"}};
 }
 static void ToolChecks(Store db,Action<string> log){
  void Need(bool test,string detail){if(!test)throw new Exception(detail);}
  var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"M6x30.1","M6x30.2"};
  Need(Catia.InstanceName("M6x20.5","M6x20","M6x30",names)=="M6x30.5","keep index");
  Need(Catia.InstanceName("M6x20.1","M6x20","M6x30",names)=="M6x30.3","avoid sibling collision");
  foreach(string alias in new[]{"左支座.1","M6x20.左","M6x20.1.A","M6x20."})
   Need(Catia.InstanceName(alias,"M6x20","M6x30",names)==alias,"custom name");
  log("CATIA occurrence suffix / conflict / custom names OK");
  var model=new ModelDouble{assembly=true,sample=Path.Combine(db.Root,"Test.CATPart")};
  File.WriteAllText(model.sample,"mock");
  var q=new Quick(db,false){TestHost=model};q.TestConfirm=t=>model.accepted;
  var win=q.window;
  Button B(string key)=>(Button)win.FindName(key);
  void Click(string key)=>B(key).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  string Msg()=>((TextBlock)win.FindName("Hint")).Text;
  Click("BatchTab");Click("Scan");Need(B("Apply").IsEnabled&&B("Apply").Content.ToString().Contains("6 件"),"scan "+Msg());Snap(win,"holes.png");
  Click("SelectNone");Need(!B("Apply").IsEnabled,"empty selection");Click("SelectAll");Click("Apply");Need(model.writes==0,"cancel");
  model.accepted=true;Click("Apply");Need(model.writes==1&&model.lastCount==5,"placement "+Msg());
  Click("Multi");Need(!B("Apply").IsEnabled,"face required");Click("Face");Need(B("Apply").IsEnabled,"plane "+Msg());
  Click("SwapTab");Click("SwapRead");Need(B("Apply").IsEnabled,"swap "+Msg());Snap(win,"swap.png");Click("Apply");Need(model.writes==2,"swap action "+Msg());
  Click("BillTab");Click("BillRead");Snap(win,"bom.png");
  Need(((TextBlock)win.FindName("BillTotal")).Text.Contains("45.768"),"mass grouping "+Msg());
  ((ComboBox)win.FindName("BillScope")).SelectedIndex=1;Need(!B("Apply").IsEnabled,"stale bill");
  Click("BillRead");Click("Clear");Need(!B("Apply").IsEnabled,"target change");win.Close();
  var rows=model.Bill(true);rows.Add(new BomItem{path="A.CATPart",name="=Test,\"quoted\"",config="B"});
  var grouped=BomItem.Group(rows);
  Need(grouped.Count==3&&grouped.Sum(x=>x.qty)==8&&grouped.Count(x=>x.Mass=="")==2,"BOM combine");
  var csv=BomItem.Csv(grouped,"Test","顶层");string file=Path.Combine(db.Root,"demo.csv");BomItem.Save(file,csv);
  Need(csv.Contains("'=Test,")&&csv.Contains("\"\"quoted\"\"")&&File.ReadAllBytes(file)[0]==239,"CSV");
  try{BomItem.Save(file,csv);throw new Exception("overwrite");}catch(IOException){}
  var f=new Frame(Frame.X);try{SwapGuard.Verify(f,new Frame(Frame.Y),"A","A","","");throw new Exception("guard");}catch(Exception e){if(e.Message=="guard")throw;}
  var line=new Datum3(Frame.X,Frame.Z,"孔",6.6);
  Need(HoleSet.Seats(new[]{line,line},new Datum3(Frame.Z,Frame.Z,"面"),true,2).Single().p.Z==-1,"reverse offset");
  Need(HoleSet.Free(new List<Frame>{f},new List<Frame>{f}).Count==0,"duplicate");
  log("Batch scan, multi, subset, cancel, swap, stale data, BOM grouping, mass, CSV, formula guard, no overwrite OK");
 }
}
#endif
