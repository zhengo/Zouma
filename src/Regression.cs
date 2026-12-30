#if CHECKS
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using V=System.Windows.Media.Media3D.Vector3D;
static partial class ToolTrial {
 static void CatRegression(Store store,string key){
  V5.session=PanelSession.Accept(key);
  System.Threading.Thread.Sleep(3600);
  var c=new Catia(store);dynamic a=c.app;
  Need(a.Documents.Count==0,"empty isolated CATIA");
  bool alerts=a.DisplayFileAlerts,refresh=a.RefreshDisplay;
  void Note(string s)=>Log(DateTime.Now.ToString("HH:mm:ss.fff")+" "+s);
  dynamic d=null,product=null;
  try{
   a.DisplayFileAlerts=false;
   a.Visible=false;
   a.RefreshDisplay=false;
   var one=Family.All()[0].Make(3,20);one.Defaults();
   var two=Family.All()[0].Make(3,30);two.Defaults();
   var frames=new[]{new Frame(new V(72,-6,40)){x=-Frame.Z,y=Frame.Y,z=Frame.X},new Frame(new V(72,12,8.823)){x=-Frame.Z,y=Frame.Y,z=Frame.X}}.ToList();
   Note("start CATPart");
   d=a.Documents.Add("Part");
   c.Target();
   dynamic p=d.Part;
   Catia.Build(d,Family.All()[5].Make(1,30));
   string oldName=d.Product.PartNumber;
   int featureCount=p.MainBody.Shapes.Count;
   double BaseVolume()=>d.GetWorkbench("SPAWorkbench").GetMeasurable(p.CreateReferenceFromObject(p.MainBody)).Volume*1e9;
   double baseVolume=BaseVolume();
   a.RefreshDisplay=true;
   int bodies=p.Bodies.Count;
   int count=p.HybridBodies.Count;
   dynamic Groups()=>p.HybridBodies.Item("走马标准件").HybridBodies.Item("未指定").HybridBodies;
   dynamic old=p.InWorkObject;
   for(int i=1;i<=3;i++){
    Note("batch "+i);
    c.Batch(one,frames,null);
    Need(p.Bodies.Count==bodies&&p.MainBody.Shapes.Count==featureCount&&Math.Abs(BaseVolume()-baseVolume)<1e-6&&d.Product.PartNumber==oldName,"main body + number unchanged");
    Need(ReferenceEquals(V5.Unwrap(old),V5.Unwrap(p.InWorkObject)),"work object restored");
    Need(a.RefreshDisplay,"display restored");
    Need(p.HybridBodies.Count==count+1&&Groups().Count==i,"single root and new specification");
    dynamic g=Groups().Item(i);
    Need(g.HybridShapes.Count==2,"two explicit results");
    for(int j=1;j<=2;j++){
     dynamic v=g.HybridShapes.Item(j);
     Need(Catia.TypeOf(v)=="HybridShapeVolumeExplicit","explicit "+j);
     dynamic m=d.GetWorkbench("SPAWorkbench").GetMeasurable(p.CreateReferenceFromObject(v));
     var pt=Frame.Read(((V5)m).Values("GetCOG",3),0);
     double volume=m.Volume*1e9;
     Note(v.Name+" volume "+volume+" cog "+Frame.Fmt(pt));
     Need(Math.Abs(volume-one.Volume())<.0001&&(pt-(frames[j-1].p-Frame.X*4.66511266)).Length<.001,"full solid / COG "+j);
    }
   }
   a.RefreshDisplay=false;
   Note("origin and pitch");
   c.Insert(one,2,25,0,0,0);
   Need(Groups().Item(4).HybridShapes.Count==2&&p.Bodies.Count==bodies,"origin and pitch");
   string target=Path.Combine(root,"Explicit.CATPart");
   d.SaveAs(target);
   d.Close();d=a.Documents.Open(target);c.Target();p=d.Part;
   Need(p.Bodies.Count==bodies&&p.HybridBodies.Count==count+1&&Groups().Count==4&&Math.Abs(BaseVolume()-baseVolume)<1e-6,"reopened original geometry");
   for(int i=1;i<=4;i++){
    dynamic g=Groups().Item(i);
    Need(g.HybridShapes.Count==2,"reopen pair "+i);
    for(int j=1;j<=2;j++){
     dynamic v=g.HybridShapes.Item(j);
     double volume=d.GetWorkbench("SPAWorkbench").GetMeasurable(p.CreateReferenceFromObject(v)).Volume*1e9;
     Need(Catia.TypeOf(v)=="HybridShapeVolumeExplicit"&&Math.Abs(volume-one.Volume())<.0001,"reopen solid "+i+"."+j);
    }
   }
   bool failed=false;
   try{c.Insert(one,2,0,0,0,0,null,null,new List<Frame>{frames[0]});}catch(ArgumentOutOfRangeException){failed=true;}catch(Exception ex){Note("forced error "+ex.Message);failed=true;}
   Need(failed&&p.Bodies.Count==bodies&&p.HybridBodies.Count==count+1&&Groups().Count==4&&Math.Abs(BaseVolume()-baseVolume)<1e-6,"rollback on incomplete batch");
   Note("PASS VOLUMES");
   var data=File.ReadAllBytes(c.Generate(one));var external=one.Clone();external.asset=Store.Hash(data);
   File.WriteAllBytes(store.Asset(external.asset),data);
   Note("start local file");
   c.Batch(external,frames,null);
    Need(p.Bodies.Count==bodies&&Groups().Item(5).HybridShapes.Count==2&&Math.Abs(BaseVolume()-baseVolume)<1e-6,"native asset, two positions");

   product=a.Documents.Add("Product");c.Target();
   Note("assembly");
   string first=c.Batch(one,frames,c.Destination(one));
   dynamic ps=product.Product.Products;
   c.Insert(two,1,0,100,120,150);
   product.Selection.Clear();product.Selection.Add(ps.Item(1));var seed=c.PickSeed();
   Note("before "+seed.name+" number "+ps.Item(1).PartNumber);
   string second=c.Swap(seed,two,c.Destination(two));
   for(int i=1;i<=2;i++)Note("post "+ps.Item(i).Name+" number "+ps.Item(i).PartNumber);
   Need(ps.Item(1).Name!=ps.Item(3).Name,"sibling conflict");
   Need(((string)ps.Item(1).Name).StartsWith(two.Title()+".")&&((string)ps.Item(2).Name).StartsWith(one.Title()+"."),"new occurrence only");
   product.Selection.Clear();product.Selection.Add(ps.Item(1));var swapped=c.PickSeed();
   Need(swapped.frame.Same(seed.frame),"pose maintained");
   ps.Item(2).Name="Custom02";
   product.Selection.Clear();product.Selection.Add(ps.Item(2));var alias=c.PickSeed();
   c.Swap(alias,two,second);
   Need(ps.Item(2).Name=="Custom02","custom alias");
   Note("PASS SWAP");
   product.SaveAs(Path.Combine(root,"Test.CATProduct"));
   Note("closing test docs");
  }catch(Exception e){Note("FAIL "+e);throw;}
  finally{
   try{if(product!=null)product.Close();}catch{}
   try{if(d!=null)d.Close();}catch{}
   a.DisplayFileAlerts=alerts;a.RefreshDisplay=refresh;a.Visible=true;
   Note("closed");
   if(a.Documents.Count==0)a.Quit();
  }
 }
}
#endif
