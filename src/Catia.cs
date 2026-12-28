using System;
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
   if(app.Documents.Count<1)throw new Exception("请先打开 CATProduct 或 CATPart。");
   doc=app.ActiveDocument;kind=TypeOf(doc);title=doc.Name;
   if(kind!="PartDocument"&&kind!="ProductDocument")throw new Exception("当前文档不支持插入，请切换到装配或零件。");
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
   s.Validate();dynamic p=dest.Part,b=p.MainBody,sf=p.ShapeFactory,last=null;
   dest.Product.PartNumber=s.Title();b.Name=s.name;
   foreach(var prop in s.Props())dest.Product.UserRefProperties.CreateString(prop.Key,prop.Value);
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
    if(!string.Equals((string)open.FullName,file,StringComparison.OrdinalIgnoreCase)||!open.Saved)throw new Exception("已打开同名或未保存的源文件，请先检查并关闭。");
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
    if(!File.Exists(file+".sha256")||File.ReadAllText(file+".sha256")!=Store.Hash(File.ReadAllBytes(file)))throw new Exception("同名库件已被改动或缺少校验记录。请另选输出目录，避免覆盖。");
    return file;
  }
  Store.CheckVacant(file);
  if(s.asset!=null){
    var bytes=File.ReadAllBytes(store.Asset(s.asset));if(Store.Hash(bytes)!=s.asset)throw new Exception("源文件校验失败。");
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
    if(TypeOf(v)!="HybridShapeVolumeExplicit")throw new Exception("未得到显式体积。");
    v.Name=name;return v;
 }
 public static dynamic MakeVolume(dynamic src,dynamic last,string label){
    dynamic p=src.Part,b=p.MainBody;
    if(b.Shapes.Count==0)throw new Exception("源件主实体没有可提取的特征。");
    var sel=src.Selection;
    int n=p.Bodies.Count;
    for(int retry=0;retry<2&&p.Bodies.Count==n;retry++){
     src.Activate();sel.Clear();sel.Add(b);sel.Copy();sel.Clear();sel.Add(p);
     try{sel.PasteSpecial("CATPrtResultWithOutLink");}finally{sel.Clear();}
     p.Update();
    }
    if(p.Bodies.Count!=n+1)throw new Exception("主实体合并失败。");
    b=p.Bodies.Item(n+1);p.UpdateObject(b);
    if(b.Shapes.Count!=1)throw new Exception("主实体没有得到唯一结果。");
    last=b.Shapes.Item(1);
    dynamic g=p.HybridBodies.Add();p.InWorkObject=b;
    return Datum(p,g,last,label);
 }
 public static dynamic Paste(dynamic src,dynamic vol,dynamic target,dynamic group){
   int before=group.HybridShapes.Count;
   for(int attempt=0;attempt<3 && group.HybridShapes.Count==before;attempt++){
     src.Activate();dynamic ss=src.Selection;ss.Clear();ss.Add(vol);ss.Copy();ss.Clear();
     target.Activate();target.Part.InWorkObject=group;
     dynamic st=target.Selection;st.Clear();
     try{st.Add(group);st.PasteSpecial("CATPrtResultWithOutLink");}finally{st.Clear();}
     System.Threading.Thread.Sleep(85);
   }
   if(group.HybridShapes.Count!=before+1)throw new Exception("未粘贴体积。");
   dynamic v=group.HybridShapes.Item(before+1);
   if(TypeOf(v)!="HybridShapeVolumeExplicit")throw new Exception("粘贴结果不是显式体积。");
   return v;
 }
 static void Remove(dynamic doc,dynamic o){
   var sel=doc.Selection;sel.Clear();try{sel.Add(o);sel.Delete();}finally{sel.Clear();}
 }
 public string Insert(Spec s,int count,double pitch,double x,double y,double z,Frame seat=null,string approved=null){
   s.Validate();
   if(count<1||count>100||!(pitch>=0&&pitch<=100000)||count>1&&pitch==0||new[]{x,y,z}.Any(v=>!(Math.Abs(v)<=100000)))throw new Exception("检查数量 (1–100)、间距与坐标，多实例需要正间距。");
   if(doc==null||!ReferenceEquals(V5.Unwrap(app.ActiveDocument),V5.Unwrap(doc)))throw new Exception("活动窗口已改变，请重新确认目标。");
   bool product=kind=="ProductDocument";
   dynamic src=null,group=null,old=null;
   var instances=new List<object>();bool owned=false;
   try {
    if(product){
      string file=Prepare(s,Destination(s,approved));src=OpenFile(file,out owned);
      doc.Activate();dynamic ps=doc.Product.Products,reference=null;
      for(int i=0;i<count;i++){
       dynamic ins=i==0?ps.AddExternalComponent(src):ps.AddComponent(reference);
       instances.Add(ins);if(i==0){
         reference=ins.ReferenceProduct;
         if(!string.Equals((string)reference.Parent.FullName,file,StringComparison.OrdinalIgnoreCase))throw new IOException("CATIA 实际引用的零件路径不符，已中止。");
       }
       if(seat==null)Move(ins,x+pitch*i,y,z);else Put(ins,seat);
      }
      doc.Product.Update();return file;
    }
    dynamic p=doc.Part;old=p.InWorkObject;dynamic last=null;
    if(s.asset==null){src=app.Documents.Add("Part");owned=true;last=Build(src,s);}
    else{
      var original=store.Asset(s.asset);
      if(Store.Hash(File.ReadAllBytes(original))!=s.asset)throw new Exception("源文件校验失败。");
      src=OpenFile(original,out owned);if(!owned)throw new Exception("库内源文件正在使用，关闭后重试。");
    }
    dynamic vol=MakeVolume(src,last,s.Title());
    doc.Activate();group=p.HybridBodies.Add();group.Name=s.Title();p.InWorkObject=group;
    dynamic h=p.HybridShapeFactory;
    for(int i=0;i<count;i++){
      dynamic v=Paste(src,vol,doc,group);
      double dx=x+pitch*i,dist=Math.Sqrt(dx*dx+y*y+z*z);
      string label=s.name+"."+(i+1);
      if(seat!=null)v=Orient(doc,p,group,v,seat,label);
      if(dist>0){
       dynamic tr=h.AddNewTranslate(p.CreateReferenceFromObject(v),h.AddNewDirectionByCoord(dx/dist,y/dist,z/dist),dist);
       tr.VolumeResult=true;group.AppendHybridShape(tr);p.UpdateObject(tr);
       dynamic moved=Datum(p,group,tr,label);Remove(doc,tr);Remove(doc,v);v=moved;
      }
      v.Name=label;
    }
    p.Update();return group.Name;
   } catch(Exception ex){
     string error=ex.Message;
     try {
      doc.Activate();
      if(group!=null)Remove(doc,group);
      for(int j=instances.Count-1;j>=0;j--)Remove(doc,instances[j]);
     }catch(Exception undo){error+="\n清理未完成，请检查新增条目。"+undo.Message;}
     throw new Exception(error);
   } finally {
     if(owned&&src!=null)try{src.Close();}catch{}
     try{doc.Activate();if(old!=null)doc.Part.InWorkObject=old;}catch{}
   }
 }
}
