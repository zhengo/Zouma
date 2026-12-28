using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using V=System.Windows.Media.Media3D.Vector3D;
partial class Solid {
 public void CheckDoc(){
  if(target==null||!SwObject.Same(app.ActiveDoc,target))throw Fail("目标已切换，请清空后重新读取。");
  if(target.SketchManager.ActiveSketch!=null||assembly&&!SwObject.Same(target.GetEditTarget(),target))throw Fail("请退出编辑状态。");
 }
 dynamic Selection(){
  CheckDoc();var mgr=target.SelectionManager;
  if(mgr.GetSelectedObjectCount2(-1)!=1)throw Fail("请在 SOLIDWORKS 中单选一个对象，再点读取。");
  return mgr;
 }
 static Frame Pose(dynamic component)=>Frame.From((double[])component.Transform2.ArrayData,true);
 void Put(dynamic component,Frame f){
  component.Transform2=math.CreateTransform(f.Matrix(true));
  if(!f.Same(Pose(component)))throw Fail("实例姿态有误，请检查约束。");
 }
 public Datum3 Pick(bool plane){
  var mgr=Selection();dynamic picked=mgr.GetSelectedObject6(1,-1);
  dynamic component=assembly?mgr.GetSelectedObjectsComponent4(1,-1):null;
  Datum3 basis=Measure(picked,plane);
  return component==null?basis:Pose(component).Map(basis);
 }
 static Datum3 Measure(dynamic x,bool plane){
  if(plane){
   try{
    var s=x.GetSurface();
    if(s.IsPlane()){
     double[] a=s.PlaneParams;
     return new Datum3(Frame.Read(a,3,1000),Frame.Read(a,0),"平面");
    }
   }catch{}
   try{
    var obj=x;try{obj=x.GetSpecificFeature2();}catch{}
    double[] a=obj.Transform.ArrayData;return new Datum3(Frame.Read(a,9,1000),Frame.Read(a,6),"基准面");
   }catch{throw Fail("请选择平面或参考基准面。");}
  }
  try{
    var s=x.GetSurface();if(s.IsCylinder()){
      double[] a=s.CylinderParams;return new Datum3(Frame.Read(a,0,1000),Frame.Read(a,3),"圆柱",Math.Abs(a[6])*2000);
    }
  }catch{}
  try{
    var c=x.GetCurve();if(c.IsCircle()){double[] a=c.CircleParams;return new Datum3(Frame.Read(a,0,1000),Frame.Read(a,3),"圆边",a[6]*2000);}
    if(c.IsLine()){double[] a=c.LineParams;return new Datum3(Frame.Read(a,0,1000),Frame.Read(a,3),"直线");}
  }catch{}
  try{
    var obj=x;try{obj=x.GetSpecificFeature2();}catch{}
    double[] a=obj.GetRefAxisParams();return new Datum3(Frame.Read(a,0,1000),Frame.Read(a,3)-Frame.Read(a,0),"基准轴");
  }catch{throw Fail("请选择圆柱面、圆形边线、直边或基准轴。");}
 }
 public Seed PickSeed(){
  if(!assembly)return PickBody();
   var m=Selection();var ins=m.GetSelectedObjectsComponent4(1,-1)??m.GetSelectedObject6(1,-1);
   if(ins==null||ins.GetParent()!=null||ins.GetModelDoc2()==null||ins.GetModelDoc2().Kind()!=1)throw Fail("请选择已解析的顶层零件。");
   string file=ins.GetPathName();
   if(!File.Exists(file))throw Fail("请先保存原件，虚拟零件暂不支持。");
   return new Seed(ins,Pose(ins),ins.Name2){path=file,config=ins.ReferencedConfiguration};
 }
 public List<Frame> Plan(Seed seed,Datum3 line,int count,bool flip)=>Plan(seed,new Layout(line,count,flip));
 public List<Frame> Plan(Seed seed,Layout layout){
   if(!assembly)return BodyPlan(seed,layout);
   CheckDoc();var occupied=new List<Frame>();bool found=false;
   foreach(dynamic ins in (object[])target.GetComponents(true)){
     if(!string.Equals(ins.GetPathName(),seed.path,StringComparison.OrdinalIgnoreCase)||ins.ReferencedConfiguration!=seed.config)continue;
     Frame pos=Pose(ins);occupied.Add(pos);if(SwObject.Same(ins,seed.item)&&pos.Same(seed.frame)&&ins.GetModelDoc2()!=null)found=true;
   }
   if(!found)throw Fail("原件或配置已变化，请重新读取。");
  return layout.Plan(seed.frame,occupied);
 }
 public int ArrayCopies(Seed seed,Datum3 axis,int n,bool flip)=>ArrayCopies(seed,new Layout(axis,n,flip));
 public int ArrayCopies(Seed seed,Layout layout){
   var plan=Plan(seed,layout);if(plan.Count==0)return 0;
   if(!assembly)return BodyCopies(seed,layout,plan);
   var added=new List<object>();
   try{
    target.ClearSelection2(true);
    foreach(var f in plan){
     var ins=target.AddComponent5(seed.path,0,"",false,"",f.p.X/1000,f.p.Y/1000,f.p.Z/1000);
     if(ins==null)throw Fail("无法添加实例，请先解析源零件。");
     added.Add(ins);if(ins.ReferencedConfiguration!=seed.config)ins.ReferencedConfiguration=seed.config;
     Put(ins,f);
    }
    target.GraphicsRedraw2();
    for(int i=0;i<added.Count;i++)if(!plan[i].Same(Pose((dynamic)added[i]))||((dynamic)added[i]).ReferencedConfiguration!=seed.config)throw Fail("位置或配置发生变化。");
    return added.Count;
   }catch(Exception e){
    bool clean=true;
    try{CheckDoc();foreach(dynamic obj in added.AsEnumerable().Reverse()){target.ClearSelection2(true);if(!obj.Select4(false,target.SelectionManager.CreateSelectData(),false)||!target.Extension.DeleteSelection2(0))clean=false;}}catch{clean=false;}
    throw Fail(e.Message+(clean?"":" 请检查本次新增内容。"));
   }
 }
}

