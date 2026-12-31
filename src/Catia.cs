using System;
using V=System.Windows.Media.Media3D.Vector3D;
using System.IO;
using System.Linq;
using System.Windows;
using System.Collections.Generic;
using System.Runtime.InteropServices;

partial class Catia {
 public dynamic app,doc;
 public string title,kind;
 readonly Store store;
 public static string TypeOf(object x)=>Microsoft.VisualBasic.Information.TypeName(V5.Unwrap(x));
 public Catia(Store data){store=data;app=V5.Connect();}
 public void Target(){
   if(app.Documents.Count<1)throw new Exception(Ui.T("OpenACATProductOrCATPart"));
   branch=null;doc=app.ActiveDocument;kind=TypeOf(doc);title=doc.Name;
   if(kind!="PartDocument"&&kind!="ProductDocument")throw new Exception(Ui.T("SwitchToASupportedPartOr"));
 }
 static void Lines(dynamic f,IList<Point> pts,double dx=0,double dy=0){
  for(int j=0;j<pts.Count;j++){var a=pts[j];var b=pts[(j+1)%pts.Count];f.CreateLine(a.X+dx,a.Y+dy,b.X+dx,b.Y+dy);}
 }
 static void Outline(dynamic f,string type,double width,double depth,double x,double y){
  if(type=="round")f.CreateClosedCircle(x,y,width/2);
  else if(type=="slot"){
    double r=width/2,h=depth/2-r;
    f.CreateCircle(x,y+h,r,0.0,Math.PI);f.CreateCircle(x,y-h,r,Math.PI,2*Math.PI);
    f.CreateLine(x-r,y+h,x-r,y-h);f.CreateLine(x+r,y-h,x+r,y+h);
  }
  else Lines(f,Layer.Ring(type,width,depth),x,y);
 }
 static dynamic Sketch(dynamic p,dynamic b,double z,bool zx=false){
   dynamic support=p.CreateReferenceFromObject(zx?p.OriginElements.PlaneZX:p.OriginElements.PlaneXY);
   if(z!=0){
    dynamic plane=p.HybridShapeFactory.AddNewPlaneOffset(support,z,false);
    b.InsertHybridShape(plane);p.UpdateObject(plane);
    p.HybridShapeFactory.GSMVisibility(p.CreateReferenceFromObject(plane),0);
    support=p.CreateReferenceFromObject(plane);
   }
   p.InWorkObject=b;return b.Sketches.Add(support);
 }
 public static dynamic Build(dynamic dest,Spec s){
   s.Validate();dynamic p=dest.Part,b=p.MainBody;
   dest.Product.PartNumber=s.Title();b.Name=s.name;
   dest.Product.UserRefProperties.CreateString("构件名称",s.name);
   dest.Product.UserRefProperties.CreateString("构件代号",s.code);
   dest.Product.UserRefProperties.CreateString("标准或型号",s.standard??"");
   foreach(var prop in s.Props())dest.Product.UserRefProperties.CreateString(prop.Key,prop.Value);
   return Geometry(p,b,s);
 }
 static dynamic Geometry(dynamic p,dynamic b,Spec s){
   dynamic sf=p.ShapeFactory,last=null;
   foreach(var t in s.layers){
    try{
     bool cone=t.top>0;
     dynamic sk=Sketch(p,b,cone?0:t.z,cone), f=sk.OpenEdition();
     try {
      if(cone){
       dynamic axis=f.CreateLine(t.z-5,0.0,t.z+t.height+5,0.0);axis.Construction=true;sk.CenterLine=axis;
       Lines(f,new[]{new Point(t.z,0),new Point(t.z,t.width/2),new Point(t.z+t.height,t.top/2),new Point(t.z+t.height,0)});
      }else{
       Outline(f,t.shape,t.width,t.depth,t.x,t.y);
       if(t.hole>0&&t.cut==0)Outline(f,t.bore,t.hole,0,t.x,t.y);
      }
     } finally {sk.CloseEdition();}
     p.UpdateObject(sk);
     last=cone?sf.AddNewShaft(sk):sf.AddNewPad(sk,t.height);
     last.Name=t.label;p.UpdateObject(last);
     if(t.cut>0){
      dynamic cut=Sketch(p,b,t.z+t.height),fc=cut.OpenEdition();
      try{Outline(fc,t.bore,t.hole,0,t.x,t.y);}finally{cut.CloseEdition();}
      p.UpdateObject(cut);last=sf.AddNewPocket(cut,t.cut);
      last.Name=t.bore=="star"?"内六角花形":"内六角";p.UpdateObject(last);
     }
    } catch(Exception e){throw new Exception(t.label+" → "+e.Message,e);}
   }
   p.Update();return last;
 }
 dynamic OpenFile(string file,out bool owned){
   owned=false;for(int i=1;i<=app.Documents.Count;i++){
    dynamic open=app.Documents.Item(i);
    if(!string.Equals((string)open.Name,Path.GetFileName(file),StringComparison.OrdinalIgnoreCase))continue;
    if(!string.Equals((string)open.FullName,file,StringComparison.OrdinalIgnoreCase)||!open.Saved)throw new Exception(Ui.T("CloseTheUnsavedSourceFileOr"));
    return open;
   }
   dynamic d=app.Documents.Open(file);owned=true;return d;
 }
 public string Destination(Spec s,string approved=null){
  string path=null;
  try{path=doc.FullName;}catch{}
  return store.Destination(s,false,path,approved);
 }
 string Prepare(Spec s,string dest=null){
  string file=dest??store.CatalogPath(s,false);
  Directory.CreateDirectory(Path.GetDirectoryName(file));
  if(File.Exists(file)){
    if(!File.Exists(file+".sha256")||File.ReadAllText(file+".sha256")!=Store.Hash(File.ReadAllBytes(file)))throw new Exception(Ui.T("TheCatalogFileChangedOrLacks"));
    return file;
  }
  Store.CheckVacant(file);
  if(s.asset!=null){
    var bytes=File.ReadAllBytes(store.Asset(s.asset));if(Store.Hash(bytes)!=s.asset)throw new Exception(Ui.T("SourceChecksumFailed"));
    using(var st=new FileStream(file,FileMode.CreateNew))st.Write(bytes,0,bytes.Length);
  }else{
    dynamic part=app.Documents.Add("Part");
    try{Build(part,s);part.SaveAs(file);}finally{part.Close();}
  }
  Store.Stamp(file);
  return file;
 }
 public string Generate(Spec s){s.Validate();return Prepare(s);}
 public static void Move(dynamic obj,double x,double y,double z){
    object[] m={1d,0d,0d,0d,1d,0d,0d,0d,1d,x,y,z};obj.Position.SetComponents((object)m);
 }
 static dynamic Datum(dynamic p,dynamic g,dynamic item,string name){
    var h=p.HybridShapeFactory;
    dynamic v=h.AddNewVolumeDatum(p.CreateReferenceFromObject(item));g.AppendHybridShape(v);p.UpdateObject(v);
    if(TypeOf(v)!="HybridShapeVolumeExplicit")throw new Exception(Ui.T("NoExplicitVolumeWasCreated"));
    v.Name=name;return v;
 }
 // A PartDesign feature can represent only its own operation (e.g. a socket cut).
 // Transform the complete body, then freeze the result as an independent volume.
 static dynamic Shift(dynamic doc,dynamic p,dynamic group,dynamic source,V delta,string label){
   dynamic h=p.HybridShapeFactory;
   double length=delta.Length;
   V u=delta/length;
   dynamic t=h.AddNewTranslate(p.CreateReferenceFromObject(source),h.AddNewDirectionByCoord(u.X,u.Y,u.Z),length);
   t.VolumeResult=true;group.AppendHybridShape(t);p.UpdateObject(t);
   dynamic result=Datum(p,group,t,label);
   Remove(doc,t);return result;
 }
 static Seed MeasureSolid(dynamic document,dynamic item){
   dynamic m=document.GetWorkbench("SPAWorkbench").GetMeasurable(document.Part.CreateReferenceFromObject(item));
   var center=Frame.Read(((V5)m).Values("GetCOG",3),0);
   double volume=m.Volume*1e9,area=m.Area*1e6;
   if(!(volume>0&&area>0))throw new Exception(Ui.T("CannotReadBodyVolume"));
   return new Seed(item,new Frame(center),item.Name){volume=volume,area=area};
 }
 void PlaceVolumes(Spec s,int count,double pitch,V origin,Frame seat,List<Frame> batch,dynamic external,HolePattern job){
   dynamic p=doc.Part,old=p.InWorkObject,body=null,group=null;
   dynamic root=null,parent=null,mounted=null;bool newRoot=false,newParent=false,newSpec=false;
   int initial=p.Bodies.Count;
   bool refresh=app.RefreshDisplay;
   try{
    if(refresh)app.RefreshDisplay=false;
    if(external==null){
     CheckDoc();
     body=p.Bodies.Add();p.InWorkObject=body;
     Geometry(p,body,s);
    }else{
     // Native library attachments have no procedural definition. Transfer the solid once.
     var existing=new HashSet<object>();
     for(int n=1;n<=initial;n++)existing.Add(V5.Unwrap(p.Bodies.Item(n)));
     external.Activate();
     dynamic main=external.Part.MainBody;
     if(main.Shapes.Count==0)throw new Exception(Ui.T("TheMainBodyHasNoExtractable"));
     Seed original=MeasureSolid(external,main);
     dynamic from=external.Selection;
     from.Clear();try{from.Add(main);from.Copy();}finally{from.Clear();}
     doc.Activate();CheckDoc();
     dynamic dest=doc.Selection;dest.Clear();
     try{dest.Add(p);dest.PasteSpecial("CATPrtResultWithOutLink");}
     finally{
      dest.Clear();
      if(p.Bodies.Count==initial+1){
       for(int n=1;n<=initial+1;n++){
        dynamic candidate=p.Bodies.Item(n);
        if(!existing.Contains(V5.Unwrap(candidate))){body=candidate;break;}
       }
      }
     }
     if(body==null)throw new Exception(Ui.T("NoVolumeWasPasted"));
     p.UpdateObject(body);
     original.CheckCopy(MeasureSolid(doc,body),original.frame);
    }
    CheckDoc();
    Seed solid=MeasureSolid(doc,body);
    string target=MountName(mount);
    root=FindSet(p.HybridBodies,"走马标准件");
    if(root==null){root=AddSet(p.HybridBodies,"走马标准件");newRoot=true;}
    parent=FindSet(root.HybridBodies,target);
    if(parent==null){parent=AddSet(root.HybridBodies,target);newParent=true;}
    mounted=parent;
    Bucket bucket=Matching(mounted,s);
    if(bucket==null){
     parent=mounted.HybridBodies.Add();newSpec=true;
     bucket=new Bucket{set=parent,key=s.Key(),title=s.Title(),volume=solid.volume,area=solid.area};
     parent.Name=bucket.Label(0);
     bucket.tag=Tag(parent,CountTag,bucket.Record(0));
    }else{
     parent=bucket.set;
     CountRequire(CloseMeasure(solid.volume,bucket.volume)&&CloseMeasure(solid.area,bucket.area));
    }
    group=parent.HybridBodies.Add();
    MarkBatch(group,bucket);
    var points=new List<Frame>();
    for(int i=0;i<count;i++){
     CheckDoc();
     Frame pos=batch!=null?batch[i]:seat??new Frame(origin+Frame.X*(pitch*i));
     string label=s.name+"."+(i+1);
     p.InWorkObject=body;
     V center=solid.frame.p;
     dynamic v=Orient(doc,p,group,body,pos,label,ref center);
     bool rotated=!Same(v,body);
     if(pos.p.Length>0){
      dynamic placed=Shift(doc,p,group,v,pos.p,label);
      if(rotated)Remove(doc,v);
      v=placed;
     }else if(!rotated){
      // An identity transform is rejected by some V5 versions.
      dynamic offset=Shift(doc,p,group,body,Frame.X,label);
      v=Shift(doc,p,group,offset,-Frame.X,label);
      Remove(doc,offset);
     }
     points.Add(new Frame(center+pos.p));
    }
    p.InWorkObject=old;Remove(doc,body);body=null;p.Update();
    if(p.Bodies.Count!=initial||group.HybridShapes.Count!=count)throw new Exception(Ui.T("UnexpectedNumberOfExplicitVolumes"));
    for(int i=0;i<count;i++){
     dynamic placed=group.HybridShapes.Item(i+1);
     if(TypeOf(placed)!="HybridShapeVolumeExplicit")throw new Exception(Ui.T("NoExplicitVolumeWasCreated"));
     Seed measured=MeasureSolid(doc,placed);
     solid.CheckCopy(measured,points[i]);Paint(placed,ActiveTint);
     if(job!=null){
      var occupied=new List<Seed>();
      if(!Same(Locate(p.HybridBodies,measured,occupied),group))throw new Exception(Ui.T("FlipStale"));
      var existing=occupied.Where(o=>measured.Similar(o)&&!Same(o.item,measured.item)&&(job.ignore==null||!job.ignore.Any(v=>Same(v,o.item)))).Select(o=>o.frame).ToList();
      if(existing.Any(o=>(o.p-measured.frame.p).Length<.001))throw new Exception(Ui.T("OccupiedFirst"));
      var all=job.layout.Plan(measured.frame,new Frame[0]);
      bool Free(Frame frame)=>!existing.Any(o=>(o.p-frame.p).Length<.001);
      if(job.slots==null)job.slots=Enumerable.Range(0,all.Count).Where(k=>Free(all[k])).ToArray();
      var plan=job.slots.Select(k=>all[k]).ToList();
      if(!plan.All(Free))throw new Exception(Ui.T("MountingPositionsChangedConfirmAgain"));
      job.parent=parent;job.group=group;
      job.count=1+(plan.Count==0?0:BodyCopies(measured,job.layout,plan,job));
     }
    }
    if(job?.ignore==null)SyncCount(parent,job?.count??count);
    if(job==null&&count==1&&seat!=null&&batch==null){
     try{TrackVolume(parent,group,Describe(group.HybridShapes.Item(1)),seat);}catch{correct=null;removeLast=null;}
    }
   }catch(Exception error){
    bool clean=true;
    try{CheckDoc();p.InWorkObject=old;}catch{clean=false;}
    try{if(group!=null){CheckDoc();Remove(doc,group);}}catch{clean=false;}
    try{
     CheckDoc();
     if(newSpec&&EmptySet(parent))Remove(doc,parent);
     if(newParent&&EmptySet(mounted))Remove(doc,mounted);
     if(newRoot&&EmptySet(root))Remove(doc,root);
    }catch{clean=false;}
    try{if(body!=null){CheckDoc();Remove(doc,body);}}catch{clean=false;}
    try{if(p.Bodies.Count!=initial)clean=false;}catch{clean=false;}
    if(!clean)throw new Exception(error.Message+Ui.T("CleanupIncompleteCheckNewItems"),error);
    throw;
   }finally{
    try{p.InWorkObject=old;}finally{if(refresh)app.RefreshDisplay=true;}
   }
 }


 static void Remove(dynamic doc,dynamic o){
   var sel=doc.Selection;sel.Clear();try{sel.Add(o);sel.Delete();}finally{sel.Clear();}
 }
 public string Insert(Spec s,int count,double pitch,double x,double y,double z,Frame seat=null,string approved=null,List<Frame> batch=null,HolePattern job=null,List<object> tracked=null){
   correct=null;removeLast=null;
   s.Validate();
   if(count<1||count>100||!(pitch>=0&&pitch<=100000)||count>1&&pitch==0&&batch==null||new[]{x,y,z}.Any(v=>!(Math.Abs(v)<=100000)))throw new Exception(Ui.T("CheckQuantity1100PitchAnd"));
   if(doc==null||!ReferenceEquals(V5.Unwrap(app.ActiveDocument),V5.Unwrap(doc)))throw new Exception(Ui.T("ActiveWindowChangedConfirmTheTarget"));
   bool product=kind=="ProductDocument";
   dynamic src=null;
   var instances=new List<object>();bool owned=false;
   try {
    if(product){
      World(Owner,true);
      string file=Prepare(s,Destination(s,approved));src=OpenFile(file,out owned);
      doc.Activate();dynamic ps=Owner.Products,reference=null;
      for(int i=0;i<count;i++){
       dynamic ins=i==0?ps.AddExternalComponent(src):ps.AddComponent(reference);
       instances.Add(ins);if(i==0){
         reference=ins.ReferenceProduct;
         if(!string.Equals((string)reference.Parent.FullName,file,StringComparison.OrdinalIgnoreCase))throw new IOException(Ui.T("CATIAReferencePathMismatchInsertionStopped"));
       }
       if(batch!=null)seat=batch[i];
       if(!Same(ParentOf(ins),Owner))throw new Exception(Ui.T("NoBranch"));
       if(seat==null)PutLocal(ins,new Frame(new V(x+pitch*i,y,z)));else Put(ins,seat);
      }
      doc.Product.Update();
      if(batch!=null)for(int j=0;j<count;j++)if(!batch[j].Same(Pose((dynamic)instances[j])))throw new Exception(Ui.T("PartMovedAfterUpdate"));
      foreach(object inserted in instances)DisplayComponent(inserted);
      tracked?.AddRange(instances);
      if(count==1&&seat!=null&&batch==null)TrackComponent(instances[0],seat);
      return file;
    }
    if(s.asset!=null){
      var original=store.Asset(s.asset);
      if(Store.Hash(File.ReadAllBytes(original))!=s.asset)throw new Exception(Ui.T("SourceChecksumFailed"));
      src=OpenFile(original,out owned);if(!owned)throw new Exception(Ui.T("CloseTheCatalogSourceBeforeRetrying"));
    }
    PlaceVolumes(s,count,pitch,new V(x,y,z),seat,batch,src,job);
    return s.Title();
   } catch(Exception ex){
     string error=ex.Message;
     try {
      if(!Same(doc,app.ActiveDocument))doc.Activate();
      for(int j=instances.Count-1;j>=0;j--)Remove(doc,instances[j]);
     }catch(Exception undo){error+=Ui.T("CleanupIncompleteCheckNewItems")+undo.Message;}
     throw new Exception(error);
   } finally {
     if(owned&&src!=null)try{src.Close();}catch{}
     try{if(!Same(doc,app.ActiveDocument))doc.Activate();}catch{}
   }
 }
}
