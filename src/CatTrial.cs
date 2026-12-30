#if CHECKS
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using V=System.Windows.Media.Media3D.Vector3D;
static partial class ToolTrial {
 static partial void CatDemo(Store store,string key){
  V5.session=PanelSession.Accept(key);
  var c=new Catia(store);dynamic a=c.app;
  Need(a.Documents.Count==0,"empty isolated CATIA");
  bool alerts=a.DisplayFileAlerts;
  dynamic d=null,source=null;
  try{
   a.DisplayFileAlerts=false;
   d=a.Documents.Add("Product");
   c.Target();Need(ReferenceEquals(V5.Unwrap(c.doc),V5.Unwrap(d)),"test doc");
   source=a.Documents.Add("Part");
   dynamic part=source.Part,b=part.MainBody,sk=b.Sketches.Add(part.CreateReferenceFromObject(part.OriginElements.PlaneXY)),fac=sk.OpenEdition();
   fac.CreateClosedCircle(0d,0d,50d);fac.CreateClosedCircle(0d,0d,10d);
   for(int i=0;i<6;i++)fac.CreateClosedCircle(36*Math.Cos(i*Math.PI/3),36*Math.Sin(i*Math.PI/3),3.3);
   sk.CloseEdition();part.Update();part.ShapeFactory.AddNewPad(sk,12d);part.Update();
   source.Product.PartNumber="Flange011";source.SaveAs(Path.Combine(root,"Flange011.CATPart"));
   d.Activate();dynamic flange=d.Product.Products.AddExternalComponent(source);
   flange.Position.SetComponents((object)new object[]{0d,1d,0d,0d,0d,1d,1d,0d,0d,60d,30d,40d});d.Product.Update();
   source.Activate();var sel=source.Selection;sel.Clear();sel.Search("Topology.CGMFace,all");
   object[] faces=new object[(int)sel.Count2];for(int i=0;i<faces.Length;i++)faces[i]=sel.Item2(i+1).Value;
   sel.Clear();d.Activate();var walls=new List<object>();object plate=null;
   foreach(dynamic face in faces){
    d.Selection.Clear();d.Selection.Add(face);bool planar=Catia.TypeOf(face)=="PlanarFace";
    Datum3 x=c.Pick(planar);
    if(planar&&x.point.X>71)plate=face;
    if(!planar&&Math.Abs(x.dia-6.6)<.01)walls.Add(face);
   }
   d.Selection.Clear();foreach(dynamic wall in walls)d.Selection.Add(wall);
   var multi=c.Holes(false,out _);Need(multi.Count==6,"six selected holes");
   d.Selection.Clear();d.Selection.Add((dynamic)plate);var plane=c.Pick(true);
   var found=c.Holes(true,out var flat);Log("auto "+string.Join(";",found.Select(h=>h.Text)));
   Need(found.Count(h=>Math.Abs(h.dia-6.6)<.01)==6,"scanned face");
   multi=found;plane=flat;
   var frames=Make(multi,plane);
   var one=Family.All()[0].Make(3,20);one.Defaults();
   var two=Family.All()[0].Make(3,30);two.Defaults();
   string first=c.Batch(one,frames,c.Destination(one));
   Need(c.Vacant(first,frames).Count==0,"no repeated holes");
   d.Selection.Clear();d.Selection.Add(d.Product.Products.Item(2));
   var seed=c.PickSeed();
   string second=c.Swap(seed,two,c.Destination(two));
   CheckBill(c,first,second);
   dynamic target=a.Documents.Add("Part");
   try{c.Target();c.Batch(one,frames.Take(2).ToList(),null);Need(target.Part.HybridBodies.Item("走马标准件").HybridBodies.Item("未指定").HybridBodies.Item(1).HybridShapes.Count==2,"2 volumes");}
   finally{target.Close();}
   Log("PASS CAT");
  }finally{
   try{if(d!=null)d.Close();}catch{}
   try{if(source!=null)source.Close();}catch{}
   a.DisplayFileAlerts=alerts;
   if(a.Documents.Count==0)a.Quit();
  }
 }
}
#endif
