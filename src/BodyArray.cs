using System;
using System.Collections.Generic;
using System.Linq;
using V=System.Windows.Media.Media3D.Vector3D;

partial class Catia {
 Seed Describe(dynamic item){
  return MeasureSolid(doc,item);
 }
 Seed PickBody(){
  dynamic v=SelectionItem().Value;
  // CATIA returns a topological face in the viewer, the feature in the tree.
  // Resolve only its direct owner. Never guess by name or nearest volume.
  if(TypeOf(v).EndsWith("Face",StringComparison.Ordinal))v=v.Parent;
  string kind=TypeOf(v);
  if(kind=="CircPattern"||kind=="RectPattern")throw new Exception(Ui.T("EditPattern"));
  if(kind!="HybridShapeVolumeExplicit")throw new Exception(Ui.T("ExpandTheGeometricalSetInThe"));
  return Describe(v);
 }
 // Resolve by COM identity, including nested geometrical sets. The parent of
 // HybridShapeVolumeExplicit can be Parameters rather than its container.
 object Locate(object groups,Seed seed,List<Seed> list){
  dynamic gs=groups;
  object result=null;
  for(int i=1;i<=gs.Count;i++){
   dynamic group=gs.Item(i),shapes=group.HybridShapes;
   for(int j=1;j<=shapes.Count;j++){
    dynamic item=shapes.Item(j);
    string kind=TypeOf(item);
    if(kind=="HybridShapeVolumeExplicit"){
     if(Same(item,seed.item))result=group;
     if(list!=null)list.Add(Describe(item));
    }else if(kind=="RectPattern"||kind=="CircPattern"){
     object source=null;
     try{source=item.ItemToCopy;}catch{} // Other pattern types can lack a single input.
     if(source!=null&&Same(source,seed.item))throw new Exception(Ui.T("EditPattern"));
    }
   }
   object nested=Locate(group.HybridBodies,seed,list);
   if(nested!=null)result=nested;
  }
  return result;
 }
 List<Frame> BodyPlan(Seed seed,Layout layout){
  CheckDoc();
  var list=new List<Seed>();
  Locate(doc.Part.HybridBodies,seed,list);
  seed.Verify(list.FirstOrDefault(s=>Same(s.item,seed.item)));
  return layout.Plan(seed.frame,list.Where(seed.Similar).Select(x=>x.frame));
 }
 void HidePatternInputs(IEnumerable<object> inputs){
  CheckDoc();
  dynamic s=doc.Selection;s.Clear();
  try{
   foreach(object item in inputs)s.Add(item);
   if((int)s.Count2!=inputs.Count())throw new Exception(Ui.T("PatternInputs"));
   s.VisProperties.SetShow(1);
  }finally{s.Clear();}
 }
 int BodyCopies(Seed seed,Layout layout,List<Frame> plan,HolePattern job=null){
  CheckDoc();
  dynamic p=doc.Part,h=p.HybridShapeFactory,old=p.InWorkObject;
  object owner=Locate(p.HybridBodies,seed,null);
  if(owner==null)throw new Exception(Ui.T("SeedChangedOrRemovedReadIt"));
  dynamic group=owner;
  int before=group.HybridShapes.Count;
  bool linked=layout.Linked(plan.Count);
  var added=new List<object>();
  dynamic Append(dynamic obj,bool volume=false){
   if(volume)obj.VolumeResult=true;
   added.Add(obj);group.AppendHybridShape(obj);p.UpdateObject(obj);return obj;
  }
  void Drop(dynamic obj){CheckDoc();Remove(doc,obj);added.Remove((object)obj);}
  dynamic Ref(dynamic obj)=>p.CreateReferenceFromObject(obj);
  dynamic origin=null;
  dynamic Line(V u){
   u.Normalize();
   return Append(h.AddNewLinePtDir(Ref(origin),h.AddNewDirectionByCoord(u.X,u.Y,u.Z),0d,10d,false));
  }
  try{
   p.InWorkObject=group;
   dynamic axis=null;
   if(layout.circle||linked){
    V pt=layout.circle?layout.axis.point:seed.frame.p;
    origin=Append(h.AddNewPointCoord(pt.X,pt.Y,pt.Z));
    axis=Line(layout.circle?layout.axis.axis:layout.a);
   }
   if(linked){
    CheckDoc();
    dynamic pat;
    if(layout.circle){
     pat=p.ShapeFactory.AddNewSurfacicCircPattern(seed.item,1,layout.total,10d,360d/layout.total,1,1,Ref(origin),Ref(axis),!layout.reverse,0d,true,true);
    }else{
     V u=layout.a;u.Normalize();
     V v=layout.rows>1?layout.b:V.CrossProduct(u,Math.Abs(u.Z)<.9?Frame.Z:Frame.X);
     dynamic second=Line(v);
     pat=p.ShapeFactory.AddNewSurfacicRectPattern(seed.item,layout.columns,layout.rows,layout.a.Length,layout.rows>1?layout.b.Length:10d,1,1,Ref(axis),Ref(second),true,true,0d);
    }
    int supportCount=added.Count;
    added.Add(pat);pat.Name=layout.Label+" · "+seed.name;
    p.UpdateObject(pat);
    if(layout.circle){
     // Like Frame.Spin: rotate the orientation as well as the position.
     // Axial bolts remain axial. Radial and angled fasteners follow the seed.
     pat.RadialAlignment=true;
     // B31 GSD can retain the old angle after a count edit, even with CompleteCrown.
     dynamic angular=pat.AngularRepartition;
     string name=p.Parameters.GetNameToUseInRelation(angular.InstancesCount);
     dynamic rule=p.Relations.CreateFormula("Zouma360","",angular.AngularSpacing,"360deg / "+name);
     added.Add(rule);if(job!=null)job.formula=rule;
    }
    p.Update();
    if((layout.circle&&!(bool)pat.RadialAlignment)||group.HybridShapes.Count!=before+supportCount+1||!Same(pat.ItemToCopy,seed.item))
     throw new Exception(Ui.T("PatternInputs"));
    Seed shape=Describe(pat);
    V center=plan.Aggregate(seed.frame.p,(sum,f)=>sum+f.p)/layout.total;
    if(Math.Abs(shape.volume-seed.volume*layout.total)>Math.Max(.0001,seed.volume*layout.total*1e-6)||(center-shape.frame.p).Length>.001)
     throw new Exception(Ui.T("CopyVolumeOrPositionCheckFailed"));
    p.InWorkObject=old;
    // The GSD pattern contains the original position. Hide construction geometry and the seed.
    HidePatternInputs(added.Take(supportCount).Concat(new object[]{seed.item}));
    Paint(pat,ActiveTint);
    return plan.Count;
   }
   int i=0;
   foreach(Frame dest in plan){
    CheckDoc();p.InWorkObject=group;
    dynamic tr;
    if(layout.circle)tr=Append(h.AddNewRotate(Ref(seed.item),Ref(axis),layout.Degrees(seed.frame,dest)),true);
    else{
     V delta=dest.p-seed.frame.p;var len=delta.Length;delta.Normalize();
     tr=Append(h.AddNewTranslate(Ref(seed.item),h.AddNewDirectionByCoord(delta.X,delta.Y,delta.Z),len),true);
    }
    dynamic v=Append(h.AddNewVolumeDatum(Ref(tr)));
    if(TypeOf(v)!="HybridShapeVolumeExplicit")throw new Exception(Ui.T("NoExplicitVolumeWasCreated"));
    v.Name=seed.name+" · "+(++i);
    Drop(tr);seed.CheckCopy(Describe(v),dest);
   }
   if(axis!=null){Drop(axis);Drop(origin);}
   p.Update();
   if(group.HybridShapes.Count!=before+plan.Count)throw new Exception(Ui.T("UnexpectedNumberOfExplicitVolumes"));
   foreach(object v in added)Paint(v,ActiveTint);
   return plan.Count;
  }catch(Exception e){
   // Only this attempt's objects, in reverse dependency order. Never delete the source set.
   bool clean=true;
   try{
    CheckDoc();p.InWorkObject=old;
    foreach(object item in added.AsEnumerable().Reverse()){CheckDoc();Remove(doc,item);}
    p.Update();clean=group.HybridShapes.Count==before;
   }catch{clean=false;}
   throw new Exception(e.Message+Ui.T(!clean?"InspectSet":linked?"TryIndependent":"PatternUndone"),e);
  }finally{try{p.InWorkObject=old;}catch{}}
 }

}
partial class Solid {
 static Seed Describe(dynamic body){
  if(body==null||body.Kind()!=0)throw Fail(Ui.T("SelectASolidBodyNotA"));
  double[] p=body.GetMassProperties(1d);
  if(p==null||p.Length<5||!(p[3]>0&&p[4]>0))throw Fail(Ui.T("CannotReadBodyVolume"));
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
    foreach(dynamic f in faces)if(!SwObject.Same(f.GetBody(),b))throw Fail(Ui.T("SelectOnlyOneSolidBody"));
    return Describe(b);
   }
  }catch{}
  throw Fail(Ui.T("SelectABodyInTheSolid"));
 }
 List<Frame> BodyPlan(Seed seed,Layout layout){
  CheckDoc();
  var list=((object[])target.GetBodies2(0,false)??new object[0]).Select(x=>Describe((dynamic)x)).Cast<Seed>().ToList();
  seed.Verify(list.FirstOrDefault(s=>SwObject.Same(s.item,seed.item)));
  return layout.Plan(seed.frame,list.Where(seed.Similar).Select(s=>s.frame));
 }
 int BodyCopies(Seed seed,Layout layout,List<Frame> plan,HolePattern job=null){
   var made=new List<object>();
   try{
    dynamic original=seed.item.Copy();
    target.ClearSelection2(true);
    foreach(var dest in plan){
     CheckDoc();
     var move=new Frame(dest.p-dest.Rotate(seed.frame.p)){x=dest.x,y=dest.y,z=dest.z};
     var copy=One(original.Copy(),Ui.T("PatternCopy"));
     if(!copy.ApplyTransform(math.CreateTransform(move.Matrix(true))))throw Fail(Ui.T("PatternTransformFailed"));
     var feat=AddBody(target,copy,layout.Label+" "+seed.name+" "+(made.Count+1));made.Add(feat);
     var faces=(object[])feat.GetFaces();
     if(faces==null||faces.Length==0)throw Fail(Ui.T("NewBodyNotFound"));
     seed.CheckCopy(Describe(((dynamic)faces[0]).GetBody()),dest);
    }
    foreach(object v in made)Paint(v,false);
    target.GraphicsRedraw2();return made.Count;
   }catch(Exception ex){
    bool clean=true;
    try{CheckDoc();foreach(dynamic feat in made.AsEnumerable().Reverse()){
      target.ClearSelection2(true);if(!feat.Select2(false,0)||!target.Extension.DeleteSelection2(0))clean=false;
    }}catch{clean=false;}
    throw Fail(ex.Message+(clean?"":Ui.T("CheckTheNewlyAddedBodies")));
   }
 }
}
