using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Controls;
using V=System.Windows.Media.Media3D.Vector3D;

partial class Catia {
 // Only keep live occurrences from this document. Definition names are not unique.
 object branch;
 internal dynamic Owner=>branch??(object)doc.Product;
 static dynamic ParentOf(dynamic child)=>child.Parent.Parent;
 static bool ContainsNode(dynamic parent,dynamic child){
  dynamic list=parent.Products;
  for(int i=1,n=list.Count;i<=n;i++)if(Same(list.Item(i),child))return true;
  return false;
 }
 Frame World(dynamic node,bool verify=false,List<string> names=null){
  var f=new Frame(new V());
  dynamic root=doc.Product;
  for(int level=0;level<=64;level++){
   if(names!=null)names.Insert(0,(string)node.Name);
   if(Same(node,root))return f;
   dynamic parent=ParentOf(node);
   if(verify&&!ContainsNode(parent,node))break;
   f=LocalPose(node).Compose(f);
   node=parent;
  }
  throw new Exception(Ui.T("NoBranch"));
 }
 Frame Pose(dynamic node)=>World(node);
 void Put(dynamic node,Frame f)=>PutLocal(node,World(ParentOf(node)).Inverse().Compose(f));
 internal V LocalPoint(V point){
  Frame inverse=World(Owner).Inverse();
  return inverse.p+inverse.Rotate(point);
 }
 object ActiveNode(bool passive){
  dynamic sel=doc.Selection;
  var keep=new List<object>();
  for(int i=1,n=sel.Count2;i<=n;i++){
   dynamic value=sel.Item2(i).Value;
   if(passive&&TypeOf(value)!="Product")return null;
   keep.Add(value);
  }
  try{
   sel.Clear();
   // Scope "in" returns the UI-active product and its immediate product children.
   sel.Search("CATAsmSearch.Product,in");
   int count=sel.Count2;
   if(count<1)throw new Exception();
   dynamic first=sel.Item2(1).Value;
   if(count==1)return first;
   dynamic second=sel.Item2(2).Value;
   if(!Same(second,doc.Product)&&Same(ParentOf(second),first))return first;
   if(!Same(first,doc.Product)){
    dynamic parent=ParentOf(first);
    if(Same(second,parent))return second;
    for(int i=3;i<=count;i++)if(Same(sel.Item2(i).Value,parent))return parent;
   }
   throw new Exception();
  }finally{sel.Clear();foreach(object v in keep)sel.Add(v);}
 }
 internal string ResolveBranch(bool follow,bool locked,bool pick,bool passive,out bool changed){
  CheckDoc();changed=false;
  try{
   object candidate;
   if(pick)candidate=SelectionItem().Value;
   else if(!follow)candidate=doc.Product;
   else if(locked)candidate=branch??throw new Exception();
   else candidate=ActiveNode(passive);
   if(candidate==null)return null;
   dynamic node=candidate;
   if(TypeOf(candidate)!="Product"||TypeOf(node.ReferenceProduct.Parent)!="ProductDocument")throw new Exception();
   var path=new List<string>();
   World(node,true,path);
   changed=branch==null||!Same(branch,candidate);
   branch=candidate;
   return string.Join(" / ",path);
  }catch(Exception ex){throw new InvalidOperationException(Ui.T("NoBranch"),ex);}
 }
}
partial class Host {
 internal Catia AssemblyCat=>assembly?cat:null;
}
partial class Quick {
 Catia Tree=>(host as Host)?.AssemblyCat;
 bool BranchMode=>Tree!=null&&!ring&&(tool==""||tool=="Batch");
 string BranchFile=>Path.Combine(db.Root,"assembly-scope.txt");
 void InitBranch(){
  var follow=C<CheckBox>("FollowAssembly");
  try{follow.IsChecked=File.ReadAllText(BranchFile).Trim()!="root";}catch{follow.IsChecked=true;}
  follow.Click+=(s,e)=>{
   C<CheckBox>("PinAssembly").IsChecked=false;
   UpdateBranch();
   try{File.WriteAllText(BranchFile,Tick("FollowAssembly")?"active":"root");}catch{Hint(Ui.T("BranchSave"),true);}
  };
  C<CheckBox>("PinAssembly").Click+=(s,e)=>{
   if(!Tick("PinAssembly")){UpdateBranch();return;}
   C<CheckBox>("PinAssembly").IsChecked=false;
   if(UpdateBranch())C<CheckBox>("PinAssembly").IsChecked=true;
  };
  On("PickAssembly",()=>{VerifyTarget();Request("Assembly");UpdateBranch(pick:true);});
 }
 void ResetBranch(){
  C<CheckBox>("PinAssembly").IsChecked=false;
  Say("AssemblyPath","");Show("BranchRow",false);Show("SharedBranch",false);
 }
 bool UpdateBranch(bool writing=false,bool pick=false,bool passive=false){
  Show("BranchRow",BranchMode);
  if(!BranchMode){Show("SharedBranch",false);return true;}
  bool follow=Tick("FollowAssembly"),pin=Tick("PinAssembly"),changed=false;
  C<CheckBox>("PinAssembly").IsEnabled=B("PickAssembly").IsEnabled=follow;
  string path;
  try{
   path=Cad(()=>Tree.ResolveBranch(follow,pin,pick,passive,out changed));
   if(path==null)return false;
  }catch(Exception e){
   if(!pick){Say("AssemblyPath",Ui.T("UnknownBranch"));Show("SharedBranch",false);}
   if(writing)throw;
   Hint(e.Message,true);return false;
  }
  if(pick)C<CheckBox>("PinAssembly").IsChecked=true;
  int last=path.LastIndexOf(" / ",StringComparison.Ordinal);
  Say("AssemblyPath",last<0?path:path.Substring(last+3));
  C<TextBlock>("AssemblyPath").ToolTip=path;
  Show("SharedBranch",last>=0);
  if(changed&&pointFromCAD){
   pointFromCAD=false;
   foreach(var key in new[]{"X","Y","Z"})Input(key).Clear();
   if(!writing)Hint(Ui.T("BranchChanged"),true);
  }
  if(changed&&writing)throw new Exception(Ui.T("BranchChanged"));
  return true;
 }
}
