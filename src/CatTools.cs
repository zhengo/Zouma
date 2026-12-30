using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using V=System.Windows.Media.Media3D.Vector3D;
partial class Catia:ITools {
 public List<Datum3> Holes(bool scan,out Datum3 plane){
  CheckDoc();plane=null;
  var list=new List<Datum3>();
  dynamic sel=doc.Selection;
  if(scan){
   plane=Pick(true);
   dynamic picked=sel.Item2(1);
   if(TypeOf(picked.Value)!="PlanarFace")throw new Exception(Ui.T("SelectAFlatFaceWithHoles"));
   bool asm=kind=="ProductDocument";
   dynamic leaf=asm?picked.LeafProduct:null;
   if(asm&&(leaf==null||leaf.Name=="InvalidLeafProduct"||leaf.Products.Count!=0))throw new Exception(Ui.T("SelectAFaceOnOnePart"));
   dynamic spa=doc.GetWorkbench("SPAWorkbench");
   Frame local=null;
   try{
    sel.Clear();
    if(asm)sel.Add(leaf);
    sel.Search(asm?"Topology.CGMFace,sel":"Topology.CGMFace,all");
    if(asm&&sel.Count2==0){
     sel.Clear();sel.Add(leaf.ReferenceProduct.Parent.Part.MainBody);
     sel.Search("Topology.CGMFace,sel");
    }
    int count=sel.Count2;
    if(count>2500)throw new Exception(Ui.T("TooManyFacesCtrlSelectThe"));
    for(int i=1;i<=count;i++){
     dynamic item=sel.Item2(i);
     if(TypeOf(item.Value)=="PlanarFace")continue;
     try{
      V5 m;bool relative=false;
      if(!asm)m=(V5)spa.GetMeasurable(item.Reference);
      else try{m=(V5)spa.GetMeasurableInContext(item.Reference,leaf);}
      catch{if(local==null){if(!IsDirect(leaf))continue;local=Pose(leaf);}relative=true;m=(V5)spa.GetMeasurable(item.Reference);}
      var points=m.Values("GetPointsOnAxis",9);
      var axis=Frame.Read(m.Values("GetAxis",3),0);
      double dia=2*(double)((dynamic)m).Radius;
      foreach(int index in new[]{3,6}){
       var hole=new Datum3(Frame.Read(points,index),axis,"圆柱",dia);
       list.Add(relative?local.Map(hole):hole);
      }
     }catch(Exception e){
      if(e is OutOfMemoryException)throw;
     }
    }
   }finally{sel.Clear();}
  }else{
   int n=sel.Count2;
   if(n>2500)throw new Exception(Ui.T("SelectFewerItems"));
   for(int i=1;i<=n;i++){
    try{
     Datum3 hole=MeasureItem(sel.Item2(i),false);
     if(hole.dia<=0)throw new Exception();
     list.Add(hole);
    }catch{throw new Exception(Ui.T("Item")+i+Ui.T("CouldNotBeMeasuredSelectCircular"));}
   }
  }
  return HoleSet.Unique(list,plane);
 }
 public List<Frame> Vacant(string file,List<Frame> desired){
  CheckDoc();if(kind!="ProductDocument")return desired;
  var used=new List<Frame>();dynamic ps=Owner.Products;
  for(int i=1;i<=ps.Count;i++){
   dynamic comp=ps.Item(i);
   if(SwapGuard.Equal(BomItem.Try(()=>comp.ReferenceProduct.Parent.FullName),file))used.Add(Pose(comp));
  }
  return HoleSet.Free(desired,used);
 }
 public string Batch(Spec spec,List<Frame> frames,string file){
  HoleSet.Validate(frames);return Insert(spec,frames.Count,0,0,0,0,null,file,frames);
 }
 // CATIA keeps the original occurrence label on ReplaceComponent.
 // Only follow a generated <part number>.<index> label. Keep user aliases verbatim.
 internal static string InstanceName(string name,string original,string next,HashSet<string> used){
  if(string.IsNullOrEmpty(original)||string.IsNullOrEmpty(next)||string.IsNullOrEmpty(name))return name;
  string suffix="";
  if(name!=original){
   if(!name.StartsWith(original+".",StringComparison.Ordinal))return name;
   suffix=name.Substring(original.Length);
   if(suffix.Length<2||suffix.Skip(1).Any(c=>c<'0'||c>'9'))return name;
  }
  if(!used.Contains(next+suffix))return next+suffix;
  for(int n=1;;n++){
   string candidate=next+"."+n.ToString(System.Globalization.CultureInfo.InvariantCulture);
   if(!used.Contains(candidate))return candidate;
  }
 }
 // CATIA may ignore a rename on a nested occurrence. Rename the matching
 // immediate child of its owning reference, after verifying identity and label.
 void RenameInstance(dynamic component,string name){
  if((string)component.Name==name)return;
  dynamic owner=ParentOf(component);
  if(Same(owner,doc.Product)){component.Name=name;return;}
  string prior=component.Name;
  dynamic entry=owner.ReferenceProduct.Products.Item(prior);
  if((string)entry.Name!=prior||!Same(entry.ReferenceProduct,component.ReferenceProduct))
   throw new Exception(Ui.T("OccurrenceNameMismatch"));
  entry.Name=name;
 }
 public string Swap(Seed old,Spec spec,string file){
  CheckDoc();SwapGuard.Validate(old,file);
  if(kind!="ProductDocument"||!IsDirect(old.item))throw new Exception(Ui.T("SelectATopLevelInstance"));
  void Guard(){
   CheckDoc();
   SwapGuard.Verify(old.frame,Pose(old.item),old.path,(string)old.item.ReferenceProduct.Parent.FullName,null,null);
   if(!old.item.ReferenceProduct.Parent.Saved)throw new Exception(Ui.T("SaveChangesToTheOriginalPart"));
  }
  Guard();spec.Validate();
  file=Prepare(spec,Destination(spec,file));
  doc.Activate();Guard();
  for(int k=1;k<=app.Documents.Count;k++){
   dynamic open=app.Documents.Item(k);
   if(SwapGuard.Equal(open.Name,Path.GetFileName(file))&&(!open.Saved||!SwapGuard.Equal(open.FullName,file)))throw new Exception(Ui.T("TheTargetHasUnsavedChangesOr"));
  }
  dynamic ps=ParentOf(old.item).Products;
  int start=ps.Count;
  string originalName=old.item.Name,originalNumber=old.item.PartNumber;
  var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  var other=new List<object>();
  for(int i=1;i<=start;i++){
   dynamic c=ps.Item(i);
   if(Same(c,old.item))continue;
   used.Add((string)c.Name);
   if(SwapGuard.Equal(BomItem.Try(()=>c.ReferenceProduct.Parent.FullName),old.path))other.Add(c);
  }
  dynamic swapped=null;
  try{
   swapped=ps.ReplaceComponent(old.item,file,false);
   if(swapped==null)throw new Exception(Ui.T("CADDidNotReturnAReplacement"));
   string expectedName=InstanceName(originalName,originalNumber,(string)swapped.PartNumber,used);
   RenameInstance(swapped,expectedName);
   if(!old.frame.Same(Pose(swapped)))Put(swapped,old.frame);
   doc.Product.Update();
   if((string)swapped.Name!=expectedName)throw new Exception(Ui.T("OccurrenceNameMismatch"));
   if(ps.Count!=start||!SwapGuard.Equal((string)swapped.ReferenceProduct.Parent.FullName,file)||
      !old.frame.Same(Pose(swapped))||other.Any(o=>!SwapGuard.Equal(BomItem.Try(()=>((dynamic)o).ReferenceProduct.Parent.FullName),old.path)))
    throw new Exception(Ui.T("ReferenceCountOrPoseCheckFailed"));
   DisplayComponent(swapped);
   return file;
  }catch(Exception e){
   string note=Ui.T("CheckTheAssemblyAndUndoIf");
   if(swapped!=null)try{
     CheckDoc();dynamic restored=ps.ReplaceComponent(swapped,old.path,false);
     RenameInstance(restored,originalName);
     if(!old.frame.Same(Pose(restored)))Put(restored,old.frame);
     doc.Product.Update();
     if((string)restored.Name==originalName&&old.frame.Same(Pose(restored))&&SwapGuard.Equal((string)restored.ReferenceProduct.Parent.FullName,old.path))note=Ui.T("OriginalPoseAndReferenceRestoredCheck");
   }catch{}
   throw new Exception(e.Message+" "+note);
  }
 }
 public List<BomItem> Bill(bool flatten){
  CheckDoc();if(kind!="ProductDocument")throw new Exception(Ui.T("OpenACATProductAssembly"));
  var rows=new List<BomItem>();int total=0;
  void Walk(dynamic ps,string prefix,int level){
   if(level>40)throw new Exception(Ui.T("TooManyAssemblyLevels"));
   int n=ps.Count;
   for(int i=1;i<=n;i++){
    if(++total>20000)throw new Exception(Ui.T("Over20000ItemsExportA"));
    dynamic c=ps.Item(i);string key=prefix+"/"+i;
    var b=new BomItem{instance=key,number=BomItem.Try(()=>c.PartNumber),path=BomItem.Try(()=>c.ReferenceProduct.Parent.FullName)};
    if(b.number=="")b.number=BomItem.Try(()=>c.Name);
    int children=-1;try{children=c.Products.Count;}catch{}
    if(children>0&&flatten){Walk(c.Products,key,level+1);continue;}
    b.status=children<0?"未解析":children>0?"子装配":!Path.IsPathRooted(b.path)?"无独立路径":b.path.EndsWith(".CATProduct",StringComparison.OrdinalIgnoreCase)?"空或未加载子装配":"零件";
    b.Read(k=>BomItem.Try(()=>c.ReferenceProduct.UserRefProperties.Item(k).Value));
    if(b.name=="")b.name=BomItem.Try(()=>c.PartNumber);
    rows.Add(b);
   }
  }
  Walk(doc.Product.Products,"",0);return rows;
 }
}
