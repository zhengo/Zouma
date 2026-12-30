using System;
using System.Collections.Generic;
using System.Linq;
using V=System.Windows.Media.Media3D.Vector3D;

partial class Catia {
 static bool Same(object a,object b)=>ReferenceEquals(V5.Unwrap(a),V5.Unwrap(b));
 public void CheckDoc(){
  if(doc==null||!Same(doc,app.ActiveDocument))throw new Exception(Ui.T("TheActiveDocumentChangedResetPicks"));
 }
 dynamic SelectionItem(){
  CheckDoc();dynamic s=doc.Selection;
  if(s.Count2!=1)throw new Exception(Ui.T("SelectOneItemInCATIABefore"));
  return s.Item2(1);
 }
 static Frame Pose(dynamic obj)=>Frame.From(((V5)obj.Position).Values("GetComponents",12),false);
 static void Put(dynamic obj,Frame f){
  obj.Position.SetComponents((object)f.Matrix(false).Cast<object>().ToArray());
  if(!f.Same(Pose(obj)))throw new Exception(Ui.T("InstancePositionOrAngleMismatch"));
 }
 public Datum3 Pick(bool plane){
   return MeasureItem(SelectionItem(),plane);
 }
 Datum3 MeasureItem(dynamic item,bool plane){
   var spa=doc.GetWorkbench("SPAWorkbench");
   dynamic m;
   if(kind=="ProductDocument"){
     dynamic leaf=item.LeafProduct;
     if(leaf==null||leaf.Name=="InvalidLeafProduct")throw new Exception(Ui.T("SelectGeometryOnAPartIn"));
     try{m=spa.GetMeasurableInContext(item.Reference,leaf);}
     catch{
       if(!IsDirect(leaf))throw new Exception(Ui.T("ThisVersionCannotReadNestedAssembly"));
       return Pose(leaf).Map(Measure((V5)spa.GetMeasurable(item.Reference),plane));
     }
   }else m=spa.GetMeasurable(item.Reference);
   var result=Measure((V5)m,plane);
   if(kind=="PartDocument")result.mount=MountOf(item.Value);
   return result;
 }
 static Datum3 Measure(V5 m,bool plane){
   dynamic d=m;
   if(plane){
    try{
     var a=m.Values("GetPlane",9);
     return new Datum3(Frame.Read(a,0),V.CrossProduct(Frame.Read(a,3),Frame.Read(a,6)),"平面");
    }catch{throw new Exception(Ui.T("SelectAFlatFaceOrDatum"));}
   }
   V Dir()=>Frame.Read(m.Values("GetAxis",3),0);
   try{
    var ends=m.Values("GetPointsOnAxis",9);
    return new Datum3(Frame.Read(ends,0),Dir(),"圆柱",2*(double)d.Radius){end1=Frame.Read(ends,3),end2=Frame.Read(ends,6)};
   }catch{}
   try{return new Datum3(Frame.Read(m.Values("GetCenter",3),0),Dir(),"圆边",2*(double)d.Radius);}catch{}
   try{
     var pts=m.Values("GetPointsOnCurve",9);return new Datum3(Frame.Read(pts,0),Frame.Read(m.Values("GetDirection",3),0),"直线");
   }catch{throw new Exception(Ui.T("PickACylinderCircularEdgeOr"));}
 }
 bool IsDirect(dynamic item){
   dynamic parts=doc.Product.Products;
   for(int i=1;i<=parts.Count;i++)if(Same(parts.Item(i),item))return true;
   return false;
 }
 public Seed PickSeed(){
   if(kind=="PartDocument")return PickBody();
   dynamic elem=SelectionItem(),obj=elem.Value;
   if(TypeOf(obj)!="Product")obj=elem.LeafProduct;
   if(obj==null||!IsDirect(obj)||obj.Products.Count!=0)throw new Exception(Ui.T("SelectOnePartDirectlyUnderThe"));
   return new Seed(obj,Pose(obj),obj.Name){path=BomItem.Try(()=>obj.ReferenceProduct.Parent.FullName)};
 }
 public List<Frame> Plan(Seed seed,Datum3 line,int count,bool flip)=>Plan(seed,new Layout(line,count,flip));
 public List<Frame> Plan(Seed seed,Layout layout){
   if(kind=="PartDocument")return BodyPlan(seed,layout);
  CheckDoc();
  if(!IsDirect(seed.item)||!seed.frame.Same(Pose(seed.item)))throw new Exception(Ui.T("TheSeedMovedOrWasRemoved"));
  var occupied=new List<Frame>();dynamic list=doc.Product.Products;
  for(int i=1;i<=list.Count;i++){dynamic c=list.Item(i);if(Same(c.ReferenceProduct,seed.item.ReferenceProduct))occupied.Add(Pose(c));}
   return layout.Plan(seed.frame,occupied);
 }
 public int ArrayCopies(Seed seed,Datum3 axis,int n,bool flip)=>ArrayCopies(seed,new Layout(axis,n,flip));
 public int ArrayCopies(Seed seed,Layout layout){
   var plan=Plan(seed,layout);if(plan.Count==0)return 0;
   if(kind=="PartDocument")return BodyCopies(seed,layout,plan);
   var added=new List<object>();
   try{
    foreach(var f in plan){
     dynamic ins=doc.Product.Products.AddComponent(seed.item.ReferenceProduct);
     added.Add(ins);Put(ins,f);
    }
    if(added.Count>0)doc.Product.Update();
    for(int i=0;i<added.Count;i++)if(!plan[i].Same(Pose((dynamic)added[i])))throw new Exception(Ui.T("PoseChangedAfterUpdate"));
    foreach(object v in added)Paint(v,ActiveTint);
    return added.Count;
   }catch(Exception e){
    try{for(int i=added.Count-1;i>=0;i--)Remove(doc,added[i]);}catch{throw new Exception(e.Message+Ui.T("RollbackIncompleteInspectNewInstances"));}throw;
   }
 }
 static dynamic Orient(dynamic doc,dynamic p,dynamic group,dynamic v,Frame f,string label,ref V center){
    if((f.z-Frame.Z).Length<1e-9)return v;
    var r=V.CrossProduct(Frame.Z,f.z);double degrees=Math.Atan2(r.Length,f.z.Z)*180/Math.PI;
    if(r.Length<1e-9)r=Frame.X;else r.Normalize();
    center=Frame.Turn(center,r,degrees*Math.PI/180);
    dynamic h=p.HybridShapeFactory;
    dynamic origin=h.AddNewPointCoord(0d,0d,0d);
    group.AppendHybridShape(origin);p.UpdateObject(origin);
    dynamic line=h.AddNewLinePtDir(p.CreateReferenceFromObject(origin),h.AddNewDirectionByCoord(r.X,r.Y,r.Z),0d,10d,false);
    group.AppendHybridShape(line);p.UpdateObject(line);
    dynamic rot=h.AddNewRotate(p.CreateReferenceFromObject(v),p.CreateReferenceFromObject(line),degrees);
    rot.VolumeResult=true;group.AppendHybridShape(rot);p.UpdateObject(rot);
    dynamic result=Datum(p,group,rot,label);Remove(doc,rot);Remove(doc,line);Remove(doc,origin);return result;
 }
}
