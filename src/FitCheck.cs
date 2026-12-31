#if CHECKS
using System;
using System.IO;
using System.Linq;
using V=System.Windows.Media.Media3D.Vector3D;
partial class FitCheck{
 public static int Run(string[] args){
   var root=Path.GetFullPath("trial"+DateTime.Now.ToString("HHmmssfff"));var store=new Store(root);store.Beside=false;
   string path=Path.GetFullPath(args.Length>1?"sfit.log":"fit.log");File.WriteAllText(path,root+"\r\n");
   void Log(string text)=>File.AppendAllText(path,text+"\r\n");
   try{
    var s=Family.All()[0].Make(5,20);s.Defaults();
    Log(s.Title()+" "+s.Volume()+" mm3 "+s.Weight()+" g");
    if(args.Length>1){SwDemo(store,s,Log);return 0;}
    var c=new Catia(store);dynamic a=c.app,old=a.Documents.Count>0?a.ActiveDocument:null;
    dynamic d=a.Documents.Add("Product"),source=null;
    try{
     c.Target();if(!ReferenceEquals(V5.Unwrap(c.doc),V5.Unwrap(d)))throw new Exception("target");
     source=a.Documents.Add("Part");
     dynamic part=source.Part,b=part.MainBody,sk=b.Sketches.Add(part.CreateReferenceFromObject(part.OriginElements.PlaneXY)),fac=sk.OpenEdition();
     fac.CreateClosedCircle(0d,0d,50d);fac.CreateClosedCircle(0d,0d,10d);
     for(int i=0;i<6;i++)fac.CreateClosedCircle(36*Math.Cos(i*Math.PI/3),36*Math.Sin(i*Math.PI/3),3.3);
     sk.CloseEdition();part.Update();var pad=part.ShapeFactory.AddNewPad(sk,12d);part.Update();
     source.Product.PartNumber="Flange04";source.SaveAs(Path.Combine(root,"Flange.CATPart"));
     d.Activate();dynamic flange=d.Product.Products.AddExternalComponent(source);
     flange.Position.SetComponents((object)new object[]{0d,1d,0d,0d,0d,1d,1d,0d,0d,60d,30d,40d});d.Product.Update();
     source.Activate();var sel=source.Selection;sel.Clear();sel.Search("Topology.CGMFace,all");
     object[] faces=new object[(int)sel.Count2];for(int i=0;i<faces.Length;i++)faces[i]=sel.Item2(i+1).Value;
     sel.Clear();d.Activate();Datum3 line=null,hole=null,plane=null;
     foreach(dynamic face in faces){
       d.Selection.Clear();d.Selection.Add(face);bool planar=Catia.TypeOf(face)=="PlanarFace";
       var basis=c.Pick(planar);Log(basis.Text+" axis "+Frame.Fmt(basis.axis));
       if(planar&&basis.point.X>71)plane=basis;
       if(!planar&&Math.Abs(basis.dia-20)<.01)line=basis;
       if(!planar&&basis.point.Y>65)hole=basis;
     }
     var seat=Frame.Seat(hole,plane,false,0);
     if((seat.p-new V(72,66,40)).Length>.001)throw new Exception("wrong seat");
     c.Insert(s,1,0,seat.p.X,seat.p.Y,seat.p.Z,seat);
     var list=d.Product.Products;d.Selection.Clear();d.Selection.Add(list.Item(2));
     var seed=c.PickSeed();Log("seed "+seed.name+" "+Frame.Fmt(seed.frame.p));
     var n=c.ArrayCopies(seed,line,6,false);Log("added "+n+" total children "+list.Count);
     if(n!=5||list.Count!=7||c.Plan(seed,line,6,false).Count!=0)throw new Exception("pattern or duplicate");
     for(int i=2;i<=list.Count;i++){
       var item=list.Item(i);var f=Frame.From(((V5)item.Position).Values("GetComponents",12),false);
       Log("bolt "+Frame.Fmt(f.p)+" axis "+Frame.Fmt(f.z));
       if(Math.Abs(f.Radius(line)-36)>.001||Math.Abs(f.p.X-72)>.001||!ReferenceEquals(V5.Unwrap(item.ReferenceProduct),V5.Unwrap(seed.item.ReferenceProduct)))throw new Exception("wrong bolt");
     }
     a.ActiveWindow.ActiveViewer.Reframe();d.SaveAs(Path.Combine(root,"Ring.CATProduct"));
     dynamic target=a.Documents.Add("Part");
     try{
       var adapter=new Catia(store);adapter.Target();adapter.Insert(s,1,0,72,66,40,seat);
       dynamic group=target.Part.HybridBodies.Item("走马标准件").HybridBodies.Item("未指定").HybridBodies.Item(1).HybridBodies.Item(1),v=group.HybridShapes.Item(1);
       var m=target.GetWorkbench("SPAWorkbench").GetMeasurable(target.Part.CreateReferenceFromObject(v));
       double[] cg=((V5)m).Values("GetCOG",3);Log("volume "+Catia.TypeOf(v)+" "+m.Volume*1e9+" COG "+string.Join(",",cg));
       if(Math.Abs(cg[2]-40)>.001||Math.Abs(cg[1]-66)>.001||cg[0]>=72)throw new Exception("wrong volume origin");
       target.SaveAs(Path.Combine(root,"Placed.CATPart"));
     }finally{target.Close();}
    }finally{if(source!=null)source.Close();d.Close();if(old!=null)old.Activate();}
    Log("PASS");return 0;
   }catch(Exception ex){Log(ex.ToString());return 1;}
 }
}
#endif




