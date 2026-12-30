using System;
using System.Linq;
using System.Windows.Controls;

partial class Host {
 internal void SetMount(string name){if(cat!=null)cat.mount=Catia.MountName(name);}
 internal string SelectedMount()=>cat.SelectedMount();
}
partial class Quick {
 bool Grouped=>!sw&&host!=null&&!host.assembly;
 string AutoMount=>coords?null:face?.mount??(tool==""?hole?.mount:null);
 void MountUI(){
  Show("MountRow",Grouped&&(!ring&&tool!="Bill"&&tool!="Swap"));
  C<DockPanel>("MountRow").IsEnabled=correct==null;
  string label=AutoMount??Ui.T("NoMount");
  Say("MountPrompt",Ui.F("AutoMount",label));
  Show("MountPrompt",string.IsNullOrWhiteSpace(Input("MountName").Text));
  B("MountPick").Content=Ui.T(CommandFirst?"PickMount":"ReadMount");
 }
 void InitMount(){
  Input("MountName").TextChanged+=(s,e)=>MountUI();
  On("MountReset",()=>Input("MountName").Clear());
  On("MountPick",()=>{
   if(!Grouped||!(host is Host live))return;
   VerifyTarget();Request("MountPick");
   string selected=Cad(()=>live.SelectedMount());
   VerifyTarget();Input("MountName").Text=selected;Refresh();
  });
 }
 void SetMount(){
  if(!Grouped||!(host is Host live))return;
  string text=Input("MountName").Text.Trim();
  live.SetMount(text==""?AutoMount:text);
 }
}

partial class Catia {
 internal string mount;
 internal static string MountName(string text){
  string name=(text??"").Trim();
  if(name.Length==0)return "未指定";
  if(name.Length>100||name.Any(char.IsControl)||name.IndexOfAny(new[]{'\\','/'})>=0)
   throw new Exception(Ui.T("MountInvalid"));
  return name;
 }
 internal string SelectedMount(){
  if(kind!="PartDocument")throw new Exception(Ui.T("PromptMountPick"));
  var name=MountOf(SelectionItem().Value);
  if(name==null)throw new Exception(Ui.T("PromptMountPick"));
  return MountName(name);
 }
 static string MountOf(dynamic item){
  try{
   for(int i=0;i<8&&item!=null;i++){
    string type=TypeOf(item);
    if(type=="HybridShapeVolumeExplicit"||type=="Body"||type=="HybridBody"){
     string label=item.Name;
     return string.IsNullOrWhiteSpace(label)?null:label.Trim();
    }
    if(type=="Part"||type=="PartDocument"||type=="Application")break;
    item=item.Parent;
   }
  }catch{}
  return null;
 }
 // Match only immediate children. Never reinterpret an existing specification
 // folder as owned by this insertion, even if its name matches exactly.
 static object FindSet(dynamic list,string name){
  object found=null;
  for(int i=1;i<=list.Count;i++){
   dynamic child=list.Item(i);
   if(!string.Equals((string)child.Name,name,StringComparison.Ordinal))continue;
   if(found!=null)throw new Exception(Ui.F("DuplicateSet",name));
   found=child;
  }
  return found;
 }
 static dynamic AddSet(dynamic collection,string label){
  dynamic group=collection.Add();
  group.Name=label;return group;
 }
 static bool EmptySet(dynamic set)=>set.HybridBodies.Count==0&&set.HybridShapes.Count==0&&set.Bodies.Count==0&&set.HybridSketches.Count==0;
}
