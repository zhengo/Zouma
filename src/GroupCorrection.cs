using System;
using System.Collections.Generic;
using System.Linq;

// Only the current insert-and-pattern transaction may be corrected.
// Keep actual CAD objects and occupied slot indices, never infer membership by name.
sealed class GroupEdit {
 internal Action<Frame> Flip;
 internal Action Delete;
 internal static void Require(bool ok){if(!ok)throw new Exception(Ui.T("FlipStale"));}
 internal void Track(Action bind){
  try{bind();}catch{Flip=null;Delete=null;} // The placement itself already succeeded.
 }
}

partial class Host {
 internal int PlaceGroup(Spec part,Layout layout,string file,List<Frame> wanted,GroupEdit edit){
  Check(part);Verify();HoleSet.Validate(wanted);
  if(cat!=null&&!assembly){
   var job=new HolePattern(layout);
   var f=wanted[0];
   cat.Insert(part,1,0,f.p.X,f.p.Y,f.p.Z,f,null,null,job);
   edit.Track(()=>cat.TrackPattern(part,job,edit));
   return job.count;
  }
  var free=assembly?Vacant(file,wanted):wanted;
  if(free.Count==0)return 0;
  var indices=free.Select(f=>wanted.IndexOf(f)).ToArray();
  List<Frame> Targets(Frame first){
   var all=layout.Plan(first,new Frame[0]);all.Insert(0,first);
   var result=indices.Select(i=>all[i]).ToList();HoleSet.Validate(result);return result;
  }
  var added=new List<object>();
  if(assembly&&Vacant(file,free).Count!=free.Count)throw new Exception(Ui.T("MountingPositionsChangedConfirmAgain"));
  if(cat!=null){
   cat.Insert(part,free.Count,0,0,0,0,null,file,free,null,added);
   edit.Track(()=>cat.TrackInstances(added,free,Targets,edit));
  }else{
   solid.Insert(part,free.Count,0,0,0,0,null,file,free,added);
   edit.Track(()=>solid.TrackGroup(part,added,free,Targets,edit));
  }
  return free.Count;
 }
}

partial class Catia {
 void DeleteObjects(List<object> items){
  CheckDoc();
  dynamic s=doc.Selection;s.Clear();
  try{
   foreach(var item in items)s.Add(item);
   GroupEdit.Require(items.Count>0&&s.Count2==items.Count);
   for(int i=0;i<items.Count;i++)GroupEdit.Require(Same(s.Item2(i+1).Value,items[i]));
   CheckDoc();s.Delete();
  }finally{s.Clear();}
 }
 internal void TrackInstances(List<object> items,List<Frame> current,Func<Frame,List<Frame>> targets,GroupEdit edit){
  dynamic product=ParentOf((dynamic)items[0]);
  var refs=items.Select(o=>(object)((dynamic)o).ReferenceProduct).ToList();
  var names=items.Select(o=>(string)((dynamic)o).Name).ToList();
  int size=product.Products.Count, constraints=product.Connections("CATIAConstraints").Count, pubs=product.Publications.Count;
  void Guard(){
   CheckDoc();
   GroupEdit.Require(items.Count==current.Count&&product.Products.Count==size&&
    constraints==product.Connections("CATIAConstraints").Count&&pubs==product.Publications.Count);
   for(int i=0;i<items.Count;i++){
    dynamic o=items[i];
    GroupEdit.Require(IsDirect(o)&&o.Name==names[i]&&Same(o.ReferenceProduct,refs[i])&&current[i].Same(Pose(o)));
   }
  }
  Guard();
  edit.Delete=()=>{
   Guard();DeleteObjects(items);product.Update();
   if(product.Products.Count!=size-items.Count)throw new Exception(Ui.T("InspectRemoval"));
  };
  void MoveTo(List<Frame> frames){
   CheckDoc();
   for(int i=0;i<items.Count;i++)Put((dynamic)items[i],frames[i]);
   product.Update();
   for(int i=0;i<items.Count;i++)if(!frames[i].Same(Pose((dynamic)items[i])))throw new Exception(Ui.T("PoseChangedAfterUpdate"));
  }
  edit.Flip=next=>{
   var frames=targets(next);
   Guard();
   for(int j=1;j<=size;j++){
    dynamic o=product.Products.Item(j);
    if(items.Any(it=>Same(it,o))||!Same(o.ReferenceProduct,refs[0]))continue;
    Frame used=Pose(o);
    GroupEdit.Require(frames.All(f=>(f.p-used.p).Length>=.001));
   }
   try{MoveTo(frames);}catch{MoveTo(current);throw;}
   current=frames;
  };
 }
 internal void TrackPattern(Spec part,HolePattern job,GroupEdit edit){
  dynamic p=doc.Part,g=job.group,parent=job.parent;
  string name=g.Name,category=parent.Name,owner=mount;
  int[] Snapshot()=>new int[]{p.Parameters.Count,p.Relations.Count,p.HybridBodies.Count,p.Bodies.Count,
   parent.HybridBodies.Count,doc.Product.Publications.Count};
  var before=Snapshot();
  var shapes=new List<object>();
  var labels=new List<string>();
  var volumes=new List<Seed>();
  for(int i=1;i<=g.HybridShapes.Count;i++){
   dynamic shape=g.HybridShapes.Item(i);
   shapes.Add(shape);labels.Add(shape.Name);
   string kind=TypeOf(shape);
   if(kind=="HybridShapeVolumeExplicit"||kind=="CircPattern"||kind=="RectPattern")volumes.Add(Describe(shape));
  }
  bool Contains(dynamic list,object obj){
   for(int i=1;i<=list.Count;i++)if(Same(list.Item(i),obj))return true;
   return false;
  }
  // The local formula is owned by the angular spacing. V5 can return
  // different COM proxies for it via Relations and OptionalRelation.
  string Formula(){
   if(job.formula==null)return null;
   dynamic f=g.HybridShapes.Item(shapes.Count).AngularRepartition.AngularSpacing.OptionalRelation;
   return (string)f.Name+"|"+(string)f.Value;
  }
  string rule=Formula();
  void Guard(bool staged=false){
   CheckDoc();
   GroupEdit.Require((staged||before.SequenceEqual(Snapshot()))&&parent.Name==category&&g.Name==name&&
    Contains(parent.HybridBodies,job.group)&&g.Bodies.Count==0&&g.HybridBodies.Count==0&&g.HybridSketches.Count==0&&
    shapes.Count==g.HybridShapes.Count&&Formula()==rule);
   for(int i=0;i<shapes.Count;i++){
    dynamic shape=g.HybridShapes.Item(i+1);
    GroupEdit.Require(Same(shape,shapes[i])&&shape.Name==labels[i]);
   }
   foreach(var seed in volumes)seed.Verify(Describe(seed.item));
  }
  void Drop(){
   int size=parent.HybridBodies.Count,relations=p.Relations.Count;
   // Removing the exact set also removes its owned angular expression.
   RemoveTracked(job.group);p.Update();
   if(parent.HybridBodies.Count!=size-1||p.Relations.Count!=relations-(job.formula==null?0:1))throw new Exception(Ui.T("InspectRemoval"));
  }
  Guard();
  edit.Delete=()=>{Guard();Drop();SyncCount(job.parent,-job.count);};
  edit.Flip=next=>{
   Guard();
   int originalId=GroupId(job.group,ReadBucket(job.parent));
   var fresh=new HolePattern(job.layout){slots=job.slots,ignore=shapes};
   // Build and measure first. Never discard the original on a generation error.
   var previous=mount;
   try{
    mount=owner;
    Insert(part,1,0,next.p.X,next.p.Y,next.p.Z,next,null,null,fresh);
   }finally{mount=previous;}
   try{
    GroupEdit.Require(fresh.count==job.count&&Same(fresh.parent,job.parent)&&!Same(fresh.group,job.group));
    Guard(true);Drop();
    Bucket bucket=ReadBucket(job.parent);
    dynamic mark=Tag(fresh.group,BatchTag);
    mark.Value=bucket.key+"|"+originalId.ToString(InvCount);
    SyncCount(job.parent,0);
    TrackPattern(part,fresh,edit);
   }catch(Exception e){throw new Exception(e.Message+Ui.T("CleanupIncompleteCheckNewItems"),e);}
  };
 }
}

partial class Solid {
 internal void TrackGroup(Spec part,List<object> items,List<Frame> current,Func<Frame,List<Frame>> targets,GroupEdit edit){
  int stamp=target.GetUpdateStamp();
  string config=target.ConfigurationManager.ActiveConfiguration.Name;
  var names=items.Select(o=>assembly?(string)((dynamic)o).Name2:(string)((dynamic)o).Name).ToArray();
  string path=assembly?(string)((dynamic)items[0]).GetPathName():null;
  void Guard(){
   CheckDoc();
   GroupEdit.Require(items.Count>0&&stamp==target.GetUpdateStamp()&&config==target.ConfigurationManager.ActiveConfiguration.Name);
   var top=assembly?Top():null;
   for(int i=0;i<items.Count;i++){
    dynamic o=items[i];
    if(assembly)GroupEdit.Require(top.Any(it=>SwObject.Same(it,o))&&o.Name2==names[i]&&!o.IsSuppressed()&&
       SwapGuard.Equal(path,o.GetPathName())&&current[i].Same(Pose(o)));
    else GroupEdit.Require(o.Name==names[i]&&SwObject.Same(o,target.FeatureByName(names[i])));
   }
  }
  void Drop(){
   CheckDoc();
   dynamic mgr=target.SelectionManager;
   target.ClearSelection2(true);
   try{
    foreach(dynamic o in items){
     bool ok=assembly?o.Select4(true,mgr.CreateSelectData(),false):o.Select2(true,0);
     GroupEdit.Require(ok);
    }
    GroupEdit.Require(mgr.GetSelectedObjectCount2(-1)==items.Count);
    for(int i=0;i<items.Count;i++)GroupEdit.Require(SwObject.Same(items[i],mgr.GetSelectedObject6(i+1,-1)));
    CheckDoc();
    if(!target.Extension.DeleteSelection2(0))throw Fail(Ui.T("InspectRemoval"));
    target.GraphicsRedraw2();
   }finally{target.ClearSelection2(true);}
  }
  void MoveAll(List<Frame> frames){
   CheckDoc();
   for(int i=0;i<items.Count;i++)Put((dynamic)items[i],frames[i]);
   target.EditRebuild3();target.GraphicsRedraw2();
   for(int i=0;i<items.Count;i++)GroupEdit.Require(frames[i].Same(Pose((dynamic)items[i])));
  }
  Guard();
  edit.Delete=()=>{Guard();Drop();};
  edit.Flip=next=>{
   var frames=targets(next);Guard();
   if(assembly){
    foreach(dynamic o in Top()){
     if(items.Any(it=>SwObject.Same(it,o))||o.IsSuppressed()||!SwapGuard.Equal(path,o.GetPathName()))continue;
     Frame used=Pose(o);
     GroupEdit.Require(frames.All(f=>(f.p-used.p).Length>=.001));
    }
    try{MoveAll(frames);}catch{MoveAll(current);throw;}
    current=frames;stamp=target.GetUpdateStamp();
   }else{
    var fresh=new List<object>();
    Insert(part,frames.Count,0,0,0,0,null,null,frames,fresh);
    try{
     GroupEdit.Require(fresh.Count==items.Count&&!fresh.Any(f=>items.Any(o=>SwObject.Same(f,o))));
     Drop();TrackGroup(part,fresh,frames,targets,edit);
    }catch(Exception e){throw Fail(e.Message+Ui.T("CleanupIncompleteCheckNewItems"));}
   }
  };
 }
}
