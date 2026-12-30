using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;


partial class Solid {
 internal static int MacroPid;
#if CHECKS
 internal static object Isolated;
#endif
 internal readonly dynamic app;
 readonly dynamic model;
 readonly dynamic math;
 readonly Store data;
 internal dynamic target;
 public bool assembly;
 public string title,full;
 public Solid(Store store){
  data=store;
  try{
#if CHECKS
   if(Isolated!=null)app=new SwObject(Isolated);
   else
#endif
   app=new SwObject(Marshal.GetActiveObject("SldWorks.Application"));
  }
  catch(COMException){throw new Exception(Ui.T("StartSOLIDWORKSAndLetItFinish"));}
  if(MacroPid>0&&(int)app.GetProcessID()!=MacroPid)throw Fail(Ui.T("SessionMismatchRunTheZOUMAMacro"));
  model=app.GetModeler();math=app.GetMathUtility();
 }
 static Exception Fail(string reason)=>new InvalidOperationException(reason);
 public void Target(){
  target=app.ActiveDoc;
  if(target==null)throw Fail(Ui.T("OpenAnSLDASMOrSLDPRTFile"));
  int kind=target.Kind();if(kind!=1&&kind!=2)throw Fail(Ui.T("CannotInsertIntoDrawingsSelectA"));
  assembly=kind==2;title=target.GetTitle();full=target.GetPathName();if(string.IsNullOrEmpty(full))full=title;
  if(target.IsOpenedReadOnly())throw Fail(Ui.T("DocumentIsReadOnly"));
  if(target.SketchManager.ActiveSketch!=null)throw Fail(Ui.T("ExitSketchEditingFirst"));
  if(assembly&&!SwObject.Same(target.GetEditTarget(),target))throw Fail(Ui.T("ExitInContextPartEditingFirst"));
 }
 internal dynamic NewDoc(int type){
  var template=app.GetDocumentTemplate(type,"",0,0,0);
  if(!File.Exists(template))throw Fail(Ui.T("SetTheDefaultSOLIDWORKSTemplateFor")+(type==1?Ui.T("Part"):Ui.T("Assembly"))+Ui.T("Suffix"));
  var d=app.NewDocument(template,0,0,0);
  if(d==null||d.Kind()!=type)throw Fail(Ui.T("CannotCreateADocumentFromThis"));
  return d;
 }
 static dynamic One(object v,string label){
  dynamic b=v;if(b==null||b.Kind()!=0)throw Fail(Ui.T("CannotCreateSolidBody")+label);return b;
 }
 static dynamic Combine(dynamic a,dynamic b,int op){
   var error=new OutInt();var list=a.Operations2(op,b,error) as object[];
   if(error.value!=0||list==null||list.Length!=1)throw Fail((op==15902?Ui.T("Cut577"):Ui.T("Union"))+Ui.T("FailedSectionsMustTouchAndForm")+error);
   return One(list[0],Ui.T("BooleanResult"));
 }
 dynamic Shape(string type,double w,double depth,double x,double y,double z,double h,double top=0){
  double X=x/1000,Y=y/1000,Z=z/1000,H=h/1000,R=w/2000;
  if(top>0)return One(model.CreateBodyFromCone(new[]{X,Y,Z,0d,0d,1d,R,top/2000,H}),Ui.T("Countersink581"));
  if(type=="round")return One(model.CreateBodyFromCyl(new[]{X,Y,Z,0d,0d,1d,R,H}),Ui.T("Cylinder"));
  if(type=="slot"){
   var core=Shape("rect",w,depth-w,x,y,z,h);
   foreach(int sign in new[]{-1,1})core=Combine(core,Shape("round",w,0,x,y+sign*(depth-w)/2,z,h),15903);
   return core;
  }
  var loop=Layer.Ring(type,w,depth);
  var curves=new DispatchWrapper[loop.Count];
  for(int i=0;i<loop.Count;i++){
    var p=loop[i];var q=loop[(i+1)%loop.Count];
    double ax=X+p.X/1000,ay=Y+p.Y/1000,bx=X+q.X/1000,by=Y+q.Y/1000;
    var line=model.CreateLine(new[]{ax,ay,Z},new[]{bx-ax,by-ay,0d});
    curves[i]=new DispatchWrapper(SwObject.Unwrap(line.CreateTrimmedCurve2(ax,ay,Z,bx,by,Z)));
  }
  var normal=new[]{0d,0d,1d};
  var surf=model.CreatePlanarSurface2(new[]{X,Y,Z},normal,new[]{1d,0d,0d});
  var sheet=surf.CreateTrimmedSheet5(curves,true,0.0000001);
  if(sheet==null)throw Fail(Ui.T("OpenContour")+type);
  return One(model.CreateExtrudedBody(sheet,math.CreateVector(normal),H),type);
 }
 internal dynamic Build(Spec s){
  s.Validate();dynamic all=null;
  // Cut through holes on each layer before union. Socket recesses span the cone and rim.
  var pending=new List<dynamic>();
  foreach(var t in s.layers){
   var piece=Shape(t.shape,t.width,t.depth,t.x,t.y,t.z,t.height,t.top);
   if(t.hole>0&&t.cut==0)piece=Combine(piece,Shape(t.bore,t.hole,0,t.x,t.y,t.z-.01,t.height+.02),15902);
   if(t.label=="平垫"&&s.code.StartsWith("GB70P1WS")){pending.Add(piece);continue;}
   all=all==null?piece:Combine(all,piece,15903);
   if(t.cut>0)all=Combine(all,Shape(t.bore,t.hole,0,t.x,t.y,t.z+t.height-t.cut,t.cut+.01),15902);
  }
  foreach(var b in pending)all=Combine(all,b,15903);
  return all;
 }
 dynamic At(double x,double y,double z)=>math.CreateTransform(new[]{1d,0,0,0,1,0,0,0,1,x/1000,y/1000,z/1000,1,0,0,0});
 static string Label(Spec s)=>new string(s.Title().Select(c=>"/\\:*?\"<>|@".Contains(c)?' ':c).ToArray());
 static dynamic AddBody(dynamic d,dynamic source,string label){
   var f=(d).CreateFeatureFromBody3(source,false,1);
   if(f==null)throw Fail(Ui.T("CannotCreateAnIndependentBody"));
   try{f.Name=label;}catch(COMException){}
   return f;
 }
 internal static void Save(dynamic d,string path){
   if(File.Exists(path))throw Fail(Ui.T("FileAlreadyExistsNoChangesMade"));
   int err=d.SaveAs3(path,0,1);
   if(err!=0||!File.Exists(path))throw Fail(Ui.T("SaveFailedSOLIDWORKSError")+err);
 }
 public string Destination(Spec s,string approved=null)=>data.Destination(s,true,(string)target.GetPathName(),approved);
 public string Generate(Spec s,string dest=null){
  s.Validate();var path=dest??data.CatalogPath(s,true);
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  if(s.asset!=null&&!s.sw)throw Fail(Ui.T("CATPartFilesRequireCATIAUseA"));
  if(File.Exists(path)){
   if(!File.Exists(path+".sha256")||File.ReadAllText(path+".sha256")!=Store.Hash(File.ReadAllBytes(path)))throw Fail(Ui.T("PartChangedOrChecksumMissingNo"));
   return path;
  }
  Store.CheckVacant(path);
  if(s.asset!=null){
    string file=data.Asset(s.asset,true);
    if(Store.Hash(File.ReadAllBytes(file))!=s.asset)throw Fail(Ui.T("AttachmentChecksumFailed"));File.Copy(file,path,false);
  }else{
    var b=Build(s);var d=NewDoc(1);
    try{
     if((d).GetBodies2(0,false) is object[] old&&old.Length!=0)throw Fail(Ui.T("UseAnEmptyPartTemplate"));
     AddBody(d,b,Label(s));var props=d.Extension.Property("CustomPropertyManager","");
     props.Add3("构件名称",30,s.name,2);props.Add3("标准或型号",30,s.standard,2);props.Add3("构件代号",30,s.code,2);
     foreach(var prop in s.Props())props.Add3(prop.Key,30,prop.Value,2);
     d.ViewZoomtofit2();Save(d,path);
    }finally{app.CloseDoc(d.GetTitle());}
  }
  Store.Stamp(path);return path;
 }
 void Activate(){
  if(!SwObject.Same(app.ActiveDoc,target)){var e=new OutInt();app.ActivateDoc3(target.GetTitle(),false,1,e);}
  if(!SwObject.Same(app.ActiveDoc,target))throw Fail(Ui.T("TargetWindowChangedInsertionStopped"));
 }
 public string Insert(Spec s,int n,double pitch,double x,double y,double z,Frame seat=null,string approved=null,List<Frame> batch=null,List<object> tracked=null){
  s.Validate();
  if(!SwObject.Same(app.ActiveDoc,target)||target==null)throw Fail(Ui.T("TargetChangedConfirmAgain"));
  if(n<1||n>100||!(pitch>=0&&pitch<=100000)||n>1&&pitch==0&&batch==null||new[]{x,y,z}.Any(v=>!(Math.Abs(v)<=100000)))throw Fail(Ui.T("CoordinatesQuantityOrPitchOutOf"));
  dynamic src=null;bool own=false;string file=null;
  var created=new List<object>();
  try{
   if(assembly||s.asset!=null){
    file=Generate(s,assembly?Destination(s,approved):null);
    src=app.GetOpenDocumentByName(file);
    if(src==null){
      OutInt e=new OutInt(),w=new OutInt();src=app.OpenDoc6(file,1,1,"",e,w);
      if(src==null)throw Fail(Ui.T("CannotLoadSourcePartError")+e);
      own=string.Equals(src.GetPathName(),file,StringComparison.OrdinalIgnoreCase);
    }
    if(src.GetSaveFlag()||!string.Equals(src.GetPathName(),file,StringComparison.OrdinalIgnoreCase))throw Fail(Ui.T("UnsavedSourceOrDuplicateFilename"));
   }
   Activate();target.ClearSelection2(true);
   if(assembly){
     var root=target;
     for(int i=0;i<n;i++){
      if(batch!=null){seat=batch[i];x=seat.p.X;y=seat.p.Y;z=seat.p.Z;}
      double dx=x+i*pitch;
      var inst=root.AddComponent5(file,0,"",false,"",dx/1000,y/1000,z/1000);
      if(inst==null)throw Fail(Ui.T("AssemblyInsertionFailed"));created.Add(inst);
      if(!string.Equals((string)inst.GetPathName(),file,StringComparison.OrdinalIgnoreCase))throw Fail(Ui.T("ComponentReferencePathMismatchStopped"));
      if(seat!=null)Put(inst,seat);else inst.Transform2=At(dx,y,z);
      var actual=(double[])inst.Transform2.ArrayData;
      if(Math.Abs(actual[9]*1000-dx)+Math.Abs(actual[10]*1000-y)+Math.Abs(actual[11]*1000-z)>.001)throw Fail(Ui.T("InstanceCoordinateMismatch"));
     }
   }else{
     object[] solids=src==null?new object[]{Build(s)}:(object[])(src).GetBodies2(0,true);
     if(solids==null||solids.Length==0)throw Fail(Ui.T("AttachmentContainsNoVisibleBodies"));
     for(int i=0;i<n;i++)for(int j=0;j<solids.Length;j++){
       if(batch!=null)seat=batch[i];
       var copy=One(((dynamic)solids[j]).Copy(),Ui.T("Copy599"));
       if(!copy.ApplyTransform(seat==null?At(x+i*pitch,y,z):math.CreateTransform(seat.Matrix(true))))throw Fail(Ui.T("TranslationFailed"));
       var f=AddBody(target,copy,Label(s)+" "+(i+1)+(solids.Length>1?"-"+(j+1):""));created.Add(f);
     }
   }
   foreach(object v in created)Paint(v,assembly);
   target.GraphicsRedraw2();
   if(assembly&&batch!=null)for(int j=0;j<n;j++)if(!batch[j].Same(Pose((dynamic)created[j])))throw Fail(Ui.T("InstancePositionOrOrientationChanged"));
   tracked?.AddRange(created);
   return file??s.name;
  }catch(Exception ex){
   bool clean=true;
   try{
    Activate();
    foreach(var obj in created.AsEnumerable().Reverse()){
     target.ClearSelection2(true);
     bool ok=assembly?((dynamic)obj).Select4(false,target.SelectionManager.CreateSelectData(),false):((dynamic)obj).Select2(false,0);
     if(!ok||!target.Extension.DeleteSelection2(0))clean=false;
    }
   }catch{clean=false;}
   throw Fail(ex.Message+(clean?"":Ui.T("SomeAdditionsRemainCheckTheDesign")));
  }finally{
   if(own&&src!=null)try{app.CloseDoc(src.GetTitle());}catch{}
   try{Activate();}catch{}
  }
 }
}
