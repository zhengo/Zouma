using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
partial class Solid:ITools {
 public List<Datum3> Holes(bool scan,out Datum3 plane){
  CheckDoc();plane=null;
  dynamic mgr=target.SelectionManager;
  int n=mgr.GetSelectedObjectCount2(-1);
  var axes=new List<Datum3>();
  if(n>2500)throw Fail(Ui.T("TooManySelections"));
  if(scan){
   plane=Pick(true);
   dynamic face=mgr.GetSelectedObject6(1,-1);
   dynamic comp=assembly?mgr.GetSelectedObjectsComponent4(1,-1):null;
   Frame space=comp==null?null:Pose(comp);
   object[] loops;
   try{loops=(object[])face.GetLoops();}
   catch{throw Fail(Ui.T("ChooseAFlatPartFaceRather"));}
   foreach(dynamic loop in loops??new object[0]){
    if(loop.IsOuter())continue;
    var edges=(object[])loop.GetEdges();
    if(edges==null||edges.Length==0)continue;
    Datum3 a=null;bool valid=true;
    foreach(dynamic edge in edges){
     try{
      Datum3 e=Measure(edge,false);
      if(e.dia<=0||a!=null&&((a.point-e.point).Length>.001||Math.Abs(e.dia-a.dia)>.001)){valid=false;break;}
      a=e;
     }catch{valid=false;break;}
    }
    if(valid&&a!=null)axes.Add(space==null?a:space.Map(a));
   }
  }else for(int i=1;i<=n;i++){
   dynamic comp=assembly?mgr.GetSelectedObjectsComponent4(i,-1):null;
   Datum3 a=Measure(mgr.GetSelectedObject6(i,-1),false);
   if(a.dia<=0)throw Fail(Ui.T("Item")+i+Ui.T("IsNotACircleOrCylinder"));
   axes.Add(comp==null?a:((Frame)Pose(comp)).Map(a));
  }
  return HoleSet.Unique(axes,plane);
 }
 object[] Top()=>((object[])target.GetComponents(true))??new object[0];
 public List<Frame> Vacant(string file,List<Frame> desired){
  CheckDoc();if(!assembly)return desired;
  var used=new List<Frame>();
  foreach(dynamic item in Top())if(!item.IsSuppressed()&&SwapGuard.Equal(item.GetPathName(),file))used.Add(Pose(item));
  return HoleSet.Free(desired,used);
 }
 public string Batch(Spec spec,List<Frame> frames,string file){
  HoleSet.Validate(frames);return Insert(spec,frames.Count,0,0,0,0,null,file,frames);
 }
 public string Swap(Seed old,Spec spec,string file){
  CheckDoc();SwapGuard.Validate(old,file);
  if(!assembly)throw Fail(Ui.T("ActivateAnSLDASMAssembly"));
  void Guard(){
   CheckDoc();if(!Top().Any(o=>SwObject.Same(o,old.item)))throw Fail(Ui.T("OriginalPartChangedSelectItAgain"));
   SwapGuard.Verify(old.frame,Pose(old.item),old.path,old.item.GetPathName(),old.config,old.item.ReferencedConfiguration);
   if(old.item.GetModelDoc2()==null||old.item.GetModelDoc2().GetSaveFlag())throw Fail(Ui.T("FullyResolveAndSaveTheOriginal"));
  }
  Guard();
  try{Generate(spec,Destination(spec,file));}finally{Activate();}
  Guard();
  var before=Top();
  dynamic open=app.GetOpenDocumentByName(file);
  if(open!=null&&(open.GetSaveFlag()||!SwapGuard.Equal(open.GetPathName(),file)))throw Fail(Ui.T("TheTargetHasUnsavedChangesOr"));
  var prior=before.Where(c=>!SwObject.Same(c,old.item)).ToDictionary(c=>(int)((dynamic)c).GetID(),c=>(string)((dynamic)c).GetPathName());
  bool Change(dynamic selected,string path,string cfg){
   target.ClearSelection2(true);
   if(!selected.Select4(false,target.SelectionManager.CreateSelectData(),false)||target.SelectionManager.GetSelectedObjectCount2(-1)!=1)throw Fail(Ui.T("CouldNotIsolateTheTargetInstance"));
   return target.ReplaceComponents(path,cfg,false,true);
  }
  dynamic replacement=null;
  try{
   if(!Change(old.item,file,""))throw Fail(Ui.T("SOLIDWORKSDeclinedReplacementCheckTheFile"));
   CheckDoc();
   var after=Top();
   var matches=after.Where(c=>!prior.ContainsKey((int)((dynamic)c).GetID())&&SwapGuard.Equal((string)((dynamic)c).GetPathName(),file)).ToArray();
   if(matches.Length!=1||after.Length!=before.Length)throw Fail(Ui.T("CouldNotIdentifyOneNewInstance"));
   replacement=matches[0];
   if(!old.frame.Same(Pose(replacement)))Put(replacement,old.frame);
   target.EditRebuild3();
   if(!old.frame.Same(Pose(replacement))||after.Any(c=>prior.TryGetValue((int)((dynamic)c).GetID(),out var prev)&&!SwapGuard.Equal(prev,(string)((dynamic)c).GetPathName())))throw Fail(Ui.T("PositionOrOtherReferencesChanged"));
   Paint(replacement,true);
   return file;
  }catch(Exception ex){
   string note=Ui.T("CheckTheAssemblyAndUndoIf");
   if(replacement!=null)try{
    CheckDoc();
    if(Change(replacement,old.path,old.config)){
     dynamic restored=Top().Single(c=>!prior.ContainsKey((int)((dynamic)c).GetID())&&SwapGuard.Equal((string)((dynamic)c).GetPathName(),old.path));
     if(!old.frame.Same(Pose(restored)))Put(restored,old.frame);
     target.EditRebuild3();
     if(old.frame.Same(Pose(restored))&&restored.ReferencedConfiguration==old.config)note=Ui.T("OriginalPoseAndReferenceRestoredCheck640");
    }
   }catch{}
   throw Fail(ex.Message+" "+note);
  }finally{try{target.ClearSelection2(true);}catch{}}
 }
 public List<BomItem> Bill(bool flatten){
  CheckDoc();if(!assembly)throw Fail(Ui.T("OpenAnSLDASMAssembly"));
  var rows=new List<BomItem>();int total=0;
  void Walk(object[] parts,int level){
   if(level>40)throw Fail(Ui.T("TooManyAssemblyLevels"));
   foreach(dynamic c in parts??new object[0]){
    if(++total>20000)throw Fail(Ui.T("Over20000ItemsExportA"));
    if(c.IsSuppressed())continue;
    if(BomItem.Try(()=>c.ExcludeFromBOM)=="True")continue;
    var b=new BomItem{instance=(string)c.Name2,path=BomItem.Try(()=>c.GetPathName()),config=BomItem.Try(()=>c.ReferencedConfiguration)};
    b.number=string.IsNullOrEmpty(b.path)?b.instance:Path.GetFileNameWithoutExtension(b.path);
    dynamic d=c.GetModelDoc2();
    bool sub=d==null?b.path.EndsWith(".SLDASM",StringComparison.OrdinalIgnoreCase):d.Kind()==2;
    if(sub&&flatten){
     object[] children=c.GetChildren();
     if(children!=null&&children.Length>0){Walk(children,level+1);continue;}
    }
    b.status=d==null?"未解析":sub?(flatten?"空或未解析子装配":"子装配"):"零件";
    if(d!=null)b.Read(k=>{
     string val=BomItem.Try(()=>d.Extension.Property("CustomPropertyManager",b.config).Get(k));
     return val!=""?val:BomItem.Try(()=>d.Extension.Property("CustomPropertyManager","").Get(k));
    });
    if(b.name=="")b.name=Path.GetFileNameWithoutExtension(b.path);
    rows.Add(b);
   }
  }
  Walk(Top(),0);return rows;
 }
}
