using System;
using System.Collections.Generic;
using System.Linq;
using V=System.Windows.Media.Media3D.Vector3D;

partial class Host {
 internal Action<Frame> Correction=>cat?.correct;
 internal Action RemoveLast=>cat?.removeLast;
}
partial class Catia {
 internal Action<Frame> correct;
 internal Action removeLast;
 // Only the recorded COM identity may be removed, never the user's selection.
 void RemoveTracked(object expected){
  CheckDoc();
  dynamic sel=doc.Selection;sel.Clear();
  try{
   sel.Add(expected);
   if(sel.Count2!=1||!Same(sel.Item2(1).Value,expected))throw new Exception(Ui.T("FlipStale"));
   CheckDoc();sel.Delete();
  }finally{sel.Clear();}
 }
 void TrackVolume(object container,object owner,Seed last,Frame start){
  // Only offer correction for the immediately inserted, standalone datum.
  dynamic p=doc.Part,g=owner,parent=container;
  int? originalColor=ActiveTint;
  string category=parent.Name;
  Func<int[]> snapshot=()=>new int[]{p.Parameters.Count,p.Relations.Count,p.Bodies.Count,p.HybridBodies.Count,
   parent.HybridBodies.Count,g.HybridBodies.Count,g.HybridShapes.Count,doc.Product.Publications.Count};
  int[] before=snapshot();
  string name=g.Name;
  void Guard(){
   CheckDoc();
   if(!before.SequenceEqual(snapshot())||parent.Name!=category||g.Name!=name||!Same(g.HybridShapes.Item(1),last.item)
     ||!Same(Locate(p.HybridBodies,last,null),g)||last.item.Name!=last.name)
    throw new Exception(Ui.T("FlipStale"));
   last.Verify(Describe(last.item));
  }
  removeLast=()=>{
   Guard();
   // This standalone group was created by PlaceVolumes only for this one placement.
   if(g.HybridShapes.Count!=1||g.HybridBodies.Count!=0||g.Bodies.Count!=0||g.HybridSketches.Count!=0)
    throw new Exception(Ui.T("FlipStale"));
   int size=parent.HybridBodies.Count;
   bool found=false;
   for(int i=1;i<=size;i++)if(Same(parent.HybridBodies.Item(i),owner)){found=true;break;}
   if(!found)throw new Exception(Ui.T("FlipStale"));
   removeLast=null;correct=null;RemoveTracked(owner);p.Update();
   if(parent.HybridBodies.Count!=size-1)throw new Exception(Ui.T("InspectRemoval"));
   SyncCount(container,-1);
  };
  correct=next=>{
   Guard();
   // Frames have opposite normals. Their relative rotation is a half turn
   // about the bisector of either pair of transverse basis vectors.
   V a=start.x+next.x,b=start.y+next.y,u=a.Length>b.Length?a:b;
   u.Normalize();
   V center=(start.p+next.p)/2;
   V Turn(V v)=>Frame.Turn(v,u,Math.PI);
   if((next.z+start.z).Length>1e-7||(Turn(start.x)-next.x).Length>1e-7||
      (Turn(start.y)-next.y).Length>1e-7||(center+Turn(start.p-center)-next.p).Length>.0001)
    throw new Exception(Ui.T("FlipStale"));
   dynamic old=p.InWorkObject,h=p.HybridShapeFactory;
   var temp=new List<object>();
   dynamic Add(dynamic item){
    temp.Add(item);g.AppendHybridShape(item);p.UpdateObject(item);return item;
   }
   dynamic Ref(dynamic item)=>p.CreateReferenceFromObject(item);
   void Drop(object item){CheckDoc();Remove(doc,item);temp.Remove(item);}
   try{
    p.InWorkObject=g;
    dynamic pt=Add(h.AddNewPointCoord(center.X,center.Y,center.Z));
    dynamic line=Add(h.AddNewLinePtDir(Ref(pt),h.AddNewDirectionByCoord(u.X,u.Y,u.Z),0d,10d,false));
    dynamic rot=h.AddNewRotate(Ref(last.item),Ref(line),180d);
    rot.VolumeResult=true;Add(rot);
    dynamic result=Add(h.AddNewVolumeDatum(Ref(rot)));
    Drop(rot);Drop(line);Drop(pt);
    p.InWorkObject=old;p.Update();CheckDoc();
    Seed replacement=Describe(result);
    last.CheckCopy(replacement,new Frame(center+Turn(last.frame.p-center)));
    if(TypeOf(result)!="HybridShapeVolumeExplicit"||g.HybridShapes.Count!=2||
       !Same(g.HybridShapes.Item(1),last.item)||!Same(g.HybridShapes.Item(2),result))
      throw new Exception(Ui.T("FlipStale"));
    result.Name=last.name;replacement.name=last.name;
    // Never delete by index or group, and never delete the checked replacement after commit.
    CheckDoc();Remove(doc,last.item);temp.Clear();p.Update();
    replacement.Verify(Describe(result));
    if(g.HybridShapes.Count!=1||!Same(g.HybridShapes.Item(1),result))throw new Exception(Ui.T("InspectSet"));
    Paint(result,originalColor);
    SyncCount(container,0);last=replacement;start=next;before=snapshot();
   }catch(Exception e){
    correct=null;
    try{CheckDoc();p.InWorkObject=old;
     if(g.HybridShapes.Count>0&&Same(g.HybridShapes.Item(1),last.item))
      foreach(object item in temp.AsEnumerable().Reverse()){CheckDoc();Remove(doc,item);}
    }catch{}
    throw new Exception(e.Message+Ui.T("InspectSet"),e);
   }finally{try{p.InWorkObject=old;}catch{}}
  };
 }
 void TrackComponent(object item,Frame start){
  dynamic obj=item;
  object reference=obj.ReferenceProduct;
  string name=obj.Name;
  void Guard(){
   CheckDoc();
   if(obj.Name!=name||!IsDirect(obj)||!Same(reference,obj.ReferenceProduct)||!start.Same(Pose(obj)))
    throw new Exception(Ui.T("FlipStale"));
  }
  dynamic owner=ParentOf(obj);
  int size=owner.Products.Count;
  try{
   int constraints=doc.Product.Connections("CATIAConstraints").Count;
   int publications=doc.Product.Publications.Count;
   removeLast=()=>{
    Guard();
    if(owner.Products.Count!=size||doc.Product.Connections("CATIAConstraints").Count!=constraints||
       doc.Product.Publications.Count!=publications)throw new Exception(Ui.T("FlipStale"));
    removeLast=null;correct=null;RemoveTracked(item);doc.Product.Update();
    if(owner.Products.Count!=size-1||ContainsNode(owner,obj))throw new Exception(Ui.T("InspectRemoval"));
   };
  }catch{removeLast=null;}
  correct=next=>{
   Guard();
   try{
    Put(obj,next);doc.Product.Update();
    if(!next.Same(Pose(obj)))throw new Exception(Ui.T("PoseChangedAfterUpdate"));
    start=next;
   }catch{CheckDoc();Put(obj,start);doc.Product.Update();throw;}
  };
 }
}
