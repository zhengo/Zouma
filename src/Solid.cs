using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;


partial class Solid {
 internal static int MacroPid;
 internal readonly dynamic app;
 readonly dynamic model;
 readonly dynamic math;
 readonly Store data;
 internal dynamic target;
 public bool assembly;
 public string title,full;
 public Solid(Store store){
  data=store;
  try{app=new SwObject(Marshal.GetActiveObject("SldWorks.Application"));}
  catch(COMException){throw new Exception("请先启动 SOLIDWORKS，等待加载完成后再连接。");}
  if(MacroPid>0&&(int)app.GetProcessID()!=MacroPid)throw Fail("当前会话与启动宏的 SOLIDWORKS 不一致。请在目标窗口重新运行走马宏。");
  model=app.GetModeler();math=app.GetMathUtility();
 }
 static Exception Fail(string reason)=>new InvalidOperationException(reason);
 public void Target(){
  target=app.ActiveDoc;
  if(target==null)throw Fail("请打开 SLDASM 装配或 SLDPRT 零件。");
  int kind=target.Kind();if(kind!=1&&kind!=2)throw Fail("工程图无法插入。请选择零件或装配。");
  assembly=kind==2;title=target.GetTitle();full=target.GetPathName();if(string.IsNullOrEmpty(full))full=title;
  if(target.IsOpenedReadOnly())throw Fail("目标文档只读。");
  if(target.SketchManager.ActiveSketch!=null)throw Fail("请先退出草图编辑。");
  if(assembly&&!SwObject.Same(target.GetEditTarget(),target))throw Fail("请退出装配内的零件编辑模式。");
 }
 internal dynamic NewDoc(int type){
  var template=app.GetDocumentTemplate(type,"",0,0,0);
  if(!File.Exists(template))throw Fail("请先在 SOLIDWORKS 配置有效的默认"+(type==1?"零件":"装配")+"模板。");
  var d=app.NewDocument(template,0,0,0);
  if(d==null||d.Kind()!=type)throw Fail("无法从模板创建文档。");
  return d;
 }
 static dynamic One(object v,string label){
  dynamic b=v;if(b==null||b.Kind()!=0)throw Fail("无法生成实体 · "+label);return b;
 }
 static dynamic Combine(dynamic a,dynamic b,int op){
   var error=new OutInt();var list=a.Operations2(op,b,error) as object[];
   if(error.value!=0||list==null||list.Length!=1)throw Fail((op==15902?"切除":"合并")+"失败，截面须接触并构成单一实体。代码 "+error);
   return One(list[0],"布尔结果");
 }
 dynamic Shape(string type,double w,double depth,double x,double y,double z,double h,double top=0){
  double X=x/1000,Y=y/1000,Z=z/1000,H=h/1000,R=w/2000;
  if(top>0)return One(model.CreateBodyFromCone(new[]{X,Y,Z,0d,0d,1d,R,top/2000,H}),"沉头");
  if(type=="round")return One(model.CreateBodyFromCyl(new[]{X,Y,Z,0d,0d,1d,R,H}),"圆柱");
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
  if(sheet==null)throw Fail("轮廓未封闭 · "+type);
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
   if(f==null)throw Fail("无法写入独立实体。");
   try{f.Name=label;}catch(COMException){}
   return f;
 }
 internal static void Save(dynamic d,string path){
   if(File.Exists(path))throw Fail("同名文件已存在，未覆盖。");
   int err=d.SaveAs3(path,0,1);
   if(err!=0||!File.Exists(path))throw Fail("保存失败，SOLIDWORKS 错误 "+err);
 }
 public string Destination(Spec s,string approved=null)=>data.Destination(s,true,(string)target.GetPathName(),approved);
 public string Generate(Spec s,string dest=null){
  s.Validate();var path=dest??data.CatalogPath(s,true);
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  if(s.asset!=null&&!s.sw)throw Fail("CATPart 附件只能在 CATIA 中使用，请换成参数件或 SLDPRT 附件。");
  if(File.Exists(path)){
   if(!File.Exists(path+".sha256")||File.ReadAllText(path+".sha256")!=Store.Hash(File.ReadAllBytes(path)))throw Fail("零件已改动或缺少校验记录，未覆盖文件。");
   return path;
  }
  Store.CheckVacant(path);
  if(s.asset!=null){
    string file=data.Asset(s.asset,true);
    if(Store.Hash(File.ReadAllBytes(file))!=s.asset)throw Fail("附件校验失败。");File.Copy(file,path,false);
  }else{
    var b=Build(s);var d=NewDoc(1);
    try{
     if((d).GetBodies2(0,false) is object[] old&&old.Length!=0)throw Fail("请使用空白零件模板。");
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
  if(!SwObject.Same(app.ActiveDoc,target))throw Fail("目标窗口已改变，插入中止。");
 }
 public string Insert(Spec s,int n,double pitch,double x,double y,double z,Frame seat=null,string approved=null){
  s.Validate();
  if(!SwObject.Same(app.ActiveDoc,target)||target==null)throw Fail("目标已切换，请重新确认。");
  if(n<1||n>100||!(pitch>=0&&pitch<=100000)||n>1&&pitch==0||new[]{x,y,z}.Any(v=>!(Math.Abs(v)<=100000)))throw Fail("坐标、数量或间距超出范围。");
  dynamic src=null;bool own=false;string file=null;
  var created=new List<object>();
  try{
   if(assembly||s.asset!=null){
    file=Generate(s,assembly?Destination(s,approved):null);
    src=app.GetOpenDocumentByName(file);
    if(src==null){
      OutInt e=new OutInt(),w=new OutInt();src=app.OpenDoc6(file,1,1,"",e,w);
      if(src==null)throw Fail("无法加载源零件，错误 "+e);
      own=string.Equals(src.GetPathName(),file,StringComparison.OrdinalIgnoreCase);
    }
    if(src.GetSaveFlag()||!string.Equals(src.GetPathName(),file,StringComparison.OrdinalIgnoreCase))throw Fail("源零件有未保存修改或同名冲突。");
   }
   Activate();target.ClearSelection2(true);
   if(assembly){
     var root=target;
     for(int i=0;i<n;i++){
      double dx=x+i*pitch;
      var inst=root.AddComponent5(file,0,"",false,"",dx/1000,y/1000,z/1000);
      if(inst==null)throw Fail("装配插入失败。");created.Add(inst);
      if(!string.Equals((string)inst.GetPathName(),file,StringComparison.OrdinalIgnoreCase))throw Fail("组件实际引用路径不符，已中止。");
      if(seat!=null)Put(inst,seat);else inst.Transform2=At(dx,y,z);
      var actual=(double[])inst.Transform2.ArrayData;
      if(Math.Abs(actual[9]*1000-dx)+Math.Abs(actual[10]*1000-y)+Math.Abs(actual[11]*1000-z)>.001)throw Fail("实例坐标不符。");
     }
   }else{
     object[] solids=src==null?new object[]{Build(s)}:(object[])(src).GetBodies2(0,true);
     if(solids==null||solids.Length==0)throw Fail("附件没有可见实体。");
     for(int i=0;i<n;i++)for(int j=0;j<solids.Length;j++){
       var copy=One(((dynamic)solids[j]).Copy(),"副本");
       if(!copy.ApplyTransform(seat==null?At(x+i*pitch,y,z):math.CreateTransform(seat.Matrix(true))))throw Fail("平移失败。");
       var f=AddBody(target,copy,Label(s)+" "+(i+1)+(solids.Length>1?"-"+(j+1):""));created.Add(f);
     }
   }
   target.GraphicsRedraw2();return file??s.name;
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
   throw Fail(ex.Message+(clean?"":"\n部分新增内容没有移除，请检查设计树。"));
  }finally{
   if(own&&src!=null)try{app.CloseDoc(src.GetTitle());}catch{}
   try{Activate();}catch{}
  }
 }
}
