using System;
using System.Collections.Generic;
using System.Linq;
using V=System.Windows.Media.Media3D.Vector3D;

partial class Catia {
 Seed Describe(dynamic item){
  dynamic p=doc.Part,spa=doc.GetWorkbench("SPAWorkbench");
  dynamic m=spa.GetMeasurable(p.CreateReferenceFromObject(item));
  var center=Frame.Read(((V5)m).Values("GetCOG",3),0);
  double volume=m.Volume*1e9,area=m.Area*1e6;
  if(!(volume>0&&area>0))throw new Exception("请选择已更新的显式体积。");
  return new Seed(item,new Frame(center),item.Name){volume=volume,area=area};
 }
 Seed PickBody(){
  dynamic v=SelectionItem().Value;
  if(TypeOf(v)!="HybridShapeVolumeExplicit")throw new Exception("请在 CATPart 树的几何集中单选一个显式体积，展开组后选具体体积。");
  return Describe(v);
 }
 void Collect(object groups,List<Seed> list){
  dynamic gs=groups;
  for(int i=1;i<=gs.Count;i++){
   dynamic group=gs.Item(i),shapes=group.HybridShapes;
   for(int j=1;j<=shapes.Count;j++){
    dynamic item=shapes.Item(j);
    if(TypeOf(item)=="HybridShapeVolumeExplicit")list.Add(Describe(item));
   }
   Collect(group.HybridBodies,list);
  }
 }
 List<Frame> BodyPlan(Seed seed,Layout layout){
  CheckDoc();
  var list=new List<Seed>();Collect(doc.Part.HybridBodies,list);
  seed.Verify(list.FirstOrDefault(s=>Same(s.item,seed.item)));
  return layout.Plan(seed.frame,list.Where(seed.Similar).Select(x=>x.frame));
 }
 int BodyCopies(Seed seed,Layout layout,List<Frame> plan){
  dynamic p=doc.Part,h=p.HybridShapeFactory,old=p.InWorkObject,group=null;
  try{
   group=p.HybridBodies.Add();group.Name=layout.Label+" · "+seed.name;p.InWorkObject=group;
   dynamic line=null,origin=null;
   if(layout.circle){
    var pt=layout.axis.point;var u=layout.axis.axis;
    origin=h.AddNewPointCoord(pt.X,pt.Y,pt.Z);group.AppendHybridShape(origin);p.UpdateObject(origin);
    line=h.AddNewLinePtDir(p.CreateReferenceFromObject(origin),h.AddNewDirectionByCoord(u.X,u.Y,u.Z),0d,10d,false);
    group.AppendHybridShape(line);p.UpdateObject(line);
   }
   int i=0;
   foreach(Frame dest in plan){
    CheckDoc();p.InWorkObject=group;
    dynamic tr;
    var source=p.CreateReferenceFromObject(seed.item);
    if(layout.circle)tr=h.AddNewRotate(source,p.CreateReferenceFromObject(line),layout.Degrees(seed.frame,dest));
    else {
     V delta=dest.p-seed.frame.p;var len=delta.Length;delta.Normalize();
     tr=h.AddNewTranslate(source,h.AddNewDirectionByCoord(delta.X,delta.Y,delta.Z),len);
    }
    tr.VolumeResult=true;group.AppendHybridShape(tr);p.UpdateObject(tr);
    dynamic v=Datum(p,group,tr,seed.name+" · "+(++i));
    Remove(doc,tr);seed.CheckCopy(Describe(v),dest);
   }
   if(line!=null){Remove(doc,line);Remove(doc,origin);}
   p.Update();
   if(group.HybridShapes.Count!=plan.Count)throw new Exception("显式体积数量不符。");
   return plan.Count;
  }catch(Exception e){
   try{CheckDoc();if(group!=null)Remove(doc,group);}catch{throw new Exception(e.Message+" 请核对新建的阵列几何集。");}
   throw;
  }finally{try{p.InWorkObject=old;}catch{}}
 }
}
partial class Solid {
 static Seed Describe(dynamic body){
  if(body==null||body.Kind()!=0)throw Fail("只支持实体，不能选曲面或草图。");
  double[] p=body.GetMassProperties(1d);
  if(p==null||p.Length<5||!(p[3]>0&&p[4]>0))throw Fail("无法读取实体体积。");
  return new Seed(body,new Frame(Frame.Read(p,0,1000)),body.Name){volume=p[3]*1e9,area=p[4]*1e6};
 }
 Seed PickBody(){
  dynamic sel=Selection(),x=sel.GetSelectedObject6(1,-1);
  int t=sel.GetSelectedObjectType3(1,-1);
  if(t==76)return Describe(x);
  if(t==2)return Describe(x.GetBody());
  try{
   object[] faces=x.GetFaces();
   if(faces!=null&&faces.Length>0){
    var b=((dynamic)faces[0]).GetBody();
    foreach(dynamic f in faces)if(!SwObject.Same(f.GetBody(),b))throw Fail("请选择单个实体。");
    return Describe(b);
   }
  }catch{}
  throw Fail("请单选实体文件夹内的一个实体，或点选该实体上的面。");
 }
 List<Frame> BodyPlan(Seed seed,Layout layout){
  CheckDoc();
  var list=((object[])target.GetBodies2(0,false)??new object[0]).Select(x=>Describe((dynamic)x)).Cast<Seed>().ToList();
  seed.Verify(list.FirstOrDefault(s=>SwObject.Same(s.item,seed.item)));
  return layout.Plan(seed.frame,list.Where(seed.Similar).Select(s=>s.frame));
 }
 int BodyCopies(Seed seed,Layout layout,List<Frame> plan){
   var made=new List<object>();
   try{
    dynamic original=seed.item.Copy();
    target.ClearSelection2(true);
    foreach(var dest in plan){
     CheckDoc();
     var move=new Frame(dest.p-dest.Rotate(seed.frame.p)){x=dest.x,y=dest.y,z=dest.z};
     var copy=One(original.Copy(),"阵列副本");
     if(!copy.ApplyTransform(math.CreateTransform(move.Matrix(true))))throw Fail("阵列变换失败。");
     var feat=AddBody(target,copy,layout.Label+" "+seed.name+" "+(made.Count+1));made.Add(feat);
     var faces=(object[])feat.GetFaces();
     if(faces==null||faces.Length==0)throw Fail("未找到新建实体。");
     seed.CheckCopy(Describe(((dynamic)faces[0]).GetBody()),dest);
    }
    target.GraphicsRedraw2();return made.Count;
   }catch(Exception ex){
    bool clean=true;
    try{CheckDoc();foreach(dynamic feat in made.AsEnumerable().Reverse()){
      target.ClearSelection2(true);if(!feat.Select2(false,0)||!target.Extension.DeleteSelection2(0))clean=false;
    }}catch{clean=false;}
    throw Fail(ex.Message+(clean?"":" 请检查本次新增的实体。"));
   }
 }
}
