using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using V=System.Windows.Media.Media3D.Vector3D;

// Document type comes from the live CAD object, never from a file name.
partial class Quick {
 bool InAssembly=>host?.assembly==true&&host is ITools;
 static bool AssemblyPage(string key)=>key=="Swap"||key=="Bill";
 bool CommandFirst=>!sw&&!Tick("Preselected");
 bool pointFromCAD,blocked;
 void BlockDocument(bool value){
  blocked=value;
  foreach(string id in new[]{"Point","Seed","Axis","Read1","Read2","Scan","Multi"})B(id).IsEnabled=!blocked;
  if(blocked)B("Apply").IsEnabled=B("Hole").IsEnabled=B("Face").IsEnabled=false;
 }
 void InitScene(){
  C<CheckBox>("Preselected").Click+=(s,e)=>{DescribeScene();Refresh();};
  On("Point",ReadPoint);
  C<CheckBox>("Linked").Click+=(s,e)=>Refresh();
  // No continuous COM polling. Recheck when the user returns from CAD.
  window.Activated+=(s,e)=>{Observe();UpdateStorage();};
  window.MouseEnter+=(s,e)=>{if(!window.IsActive)Observe();};
 }
 void Observe(){
#if !UPDATE_TRIAL
  if(busy||changing||!window.IsVisible||!window.IsEnabled)return;
  #if CHECKS
  if(TestHost==null)return;
  #endif
  busy=true;
  try{
   if(host!=null){
    try{VerifyTarget();UpdateBranch(passive:true);return;}catch{ /* stale references have been cleared */ }
   }
   ConnectHost();Refresh();
  }catch(Exception e){Hint(e.Message,true);}
  finally{busy=false;}
#endif
 }
 void VerifyTarget(){
  try{CheckSession();Cad(()=>{host.Verify();return true;});}
  catch{BlockDocument(true);ForgetTarget();Refresh();throw;}
 }
 void UpdateStorage(){
  Show("QtyCheck",Grouped);
  Show("AssemblyStorage",host?.assembly==true);
  if(host?.assembly!=true)return;
  var button=B("AssemblyStorage");
  bool? beside;
  try{beside=db.Beside;}
  catch(System.IO.IOException){beside=null;}
  catch(UnauthorizedAccessException){beside=null;}
  string key=beside==true?"StorageBeside":beside==false?"StorageCatalog":"StorageUnknown";
  button.Content=Ui.T(key);
  button.ToolTip=Ui.T(beside.HasValue?key+"Tip":"Files");
  button.Background=Ink(beside==true?"#DCF3EF":beside==false?"#E2EEFA":"#FFF1D9");
  button.Foreground=Ink(beside==true?"#00695E":beside==false?"#245C89":"#813A04");
 }
 void DescribeScene(){
  UpdateStorage();
  UpdateBranch(passive:true);
  bool assembly=InAssembly;
  foreach(string key in new[]{"SwapTab","BillTab","BillRead","SwapRead"})B(key).IsEnabled=assembly;
  Show("SwapTab",assembly);Show("BillTab",assembly);
  C<System.Windows.Controls.Primitives.UniformGrid>("ToolRow").Columns=assembly?3:1;
  B("CoordTab").Margin=new Thickness(0,0,assembly?4:0,0);
  Show("DocKind",host!=null);
  Say("DocKind",host==null?"":Ui.T(host.assembly?"SceneAssembly":"ScenePart"));
  Show("Preselected",!sw&&tool!="Bill");
  Show("Point",!sw);
  Show("Linked",!sw&&host!=null&&!host.assembly);
  string ButtonLabel(string read,string pick)=>Ui.T(CommandFirst?pick:read);
  B("Point").Content=ButtonLabel("PointRead","PointPick");
  B("Hole").Content=ButtonLabel("ReadAxis","HolePick");
  B("Face").Content=ButtonLabel("ReadFace","FacePick");
  B("Axis").Content=ButtonLabel("ReadAxis69","AxisPick");
  B("SwapRead").Content=B("Seed").Content=ButtonLabel("ReadSeed","SeedPick");
  B("Scan").Content=ButtonLabel("ScanFace","ScanPick");
  B("Multi").Content=ButtonLabel("ReadPicks","MultiPick");
  foreach(string key in new[]{"Read1","Read2"}){
   B(key).Content=ButtonLabel("ReadDir","DirPick");
   B(key).ToolTip=ButtonLabel("SelectAStraightEdgeLineOr","PromptDir");
  }
  Say("PlaceLabel",ButtonLabel("PickOneReferenceInCADThen","PickInstructions"));
  Say("PatternGuide",SeedHelp());
 }
 string SeedLabel()=>Ui.T(host==null?"SeedUnknown":host.assembly?"SeedComponent":sw?"SeedSolid":"SeedVolume");
 string SeedHelp()=>Ui.F(CommandFirst?"GuidePickSeed":"GuideReadSeed",SeedLabel());
 void ClearReferences(){
  seatMode=0;ForgetCorrection();usedHole=null;correctedSide=null;Input("MountName").Clear();
  ClearTools();hole=face=axis=null;seed=null;pose=null;layout=null;selected=new Datum3[3];
  Say("SwapName","");Say("SwapPose","");
  if(pointFromCAD){
   foreach(string id in new[]{"X","Y","Z"})Input(id).Clear();
   pointFromCAD=false;
  }
 }
 void ReadPoint(){
  ConnectHost();
  if(sw||!(host is ICatPicker picker))return;
  foreach(string id in new[]{"X","Y","Z"})Input(id).Clear();
  Request("Point");
  V v=Cad(()=>picker.Point());
  VerifyTarget();
  if(Tree!=null){if(!UpdateBranch())throw new Exception(Ui.T("NoBranch"));v=Cad(()=>Tree.LocalPoint(v));}
  Input("X").Text=F(v.X);Input("Y").Text=F(v.Y);Input("Z").Text=F(v.Z);
  pointFromCAD=true;Refresh();
 }
 // Start a native command only after the user presses a selection button.
 void Request(string id){
  if(!CommandFirst||!(host is ICatPicker picker))return;
  string message=id=="Seed"||id=="SwapRead"?Ui.F("PromptSeed",SeedLabel()):Ui.T("Prompt"+(id.StartsWith("Read")?"Dir":id));
  Hint(message+" "+Ui.T("CancelPick"));
  window.IsEnabled=false;
  bool accepted;
  try{
   window.Dispatcher.Invoke(DispatcherPriority.Render,new Action(()=>{}));
   accepted=Work(message+" "+Ui.T("CancelPick"),()=>picker.Select(id,message));
  }catch(Exception ex){
   VerifyTarget();
   throw new Exception(Ui.T("PickFallback")+" "+ex.Message,ex);
  }finally{window.IsEnabled=true;}
  VerifyTarget();
  if(!accepted)throw new OperationCanceledException(Ui.T("PickCancelled"));
 }
}

interface ICatPicker {
 bool Select(string field,string prompt);
 V Point();
}
partial class Host:ICatPicker {
 public bool Select(string field,string prompt){
  if(cat==null)throw new InvalidOperationException();
  return cat.SelectNative(field,prompt);
 }
 public V Point()=>cat.SelectedPoint();
}
partial class Catia {
 internal static object[] Filters(string id,bool assembly){
  switch(id){
   case "Assembly":return new object[]{"Product"};
   case "Scan":return new object[]{"PlanarFace"};
   case "Face":return new object[]{"PlanarFace","Plane"};
   case "Point":return new object[]{"Vertex","Point"};
   case "Multi":return new object[]{"CylindricalFace","Edge","HybridShapeCircle"};
   case "MountPick":return new object[]{"Face","AnyObject"};
   case "Seed":case "SwapRead":return new object[]{"Face",assembly?"Product":"AnyObject"};
   case "Read1":case "Read2":case "Hole":case "Axis":
    return new object[]{"CylindricalFace","Edge","HybridShapeCircle","Line"};
   default:throw new ArgumentException(nameof(id));
  }
 }
 internal bool SelectNative(string field,string prompt){
  CheckDoc();
  dynamic selection=doc.Selection;
  object filters=Filters(field,kind=="ProductDocument");
  // CATMultiSelTriggWhenUserValidatesSelection = 2. False ignores old picks.
  string result=field=="Multi"?selection.SelectElement3(filters,prompt,false,2,false)
                              :selection.SelectElement2(filters,prompt,false);
  return result=="Normal";
 }
 internal V SelectedPoint(){
  dynamic item=SelectionItem(),spa=doc.GetWorkbench("SPAWorkbench");
  V Read(V5 m)=>Frame.Read(m.Values("GetPoint",3),0);
  try{
   if(kind=="PartDocument")return Read((V5)spa.GetMeasurable(item.Reference));
   dynamic leaf=item.LeafProduct;
   if(leaf==null||leaf.Name=="InvalidLeafProduct")throw new Exception(Ui.T("SelectGeometryOnAPartIn"));
   try{return Read((V5)spa.GetMeasurableInContext(item.Reference,leaf));}
   catch{
    if(!IsDirect(leaf))throw new Exception(Ui.T("ThisVersionCannotReadNestedAssembly"));
    Frame pose=Pose(leaf);
    V local=Read((V5)spa.GetMeasurable(item.Reference));
    return pose.p+pose.x*local.X+pose.y*local.Y+pose.z*local.Z;
   }
  }catch(Exception ex){throw new Exception(Ui.T("PromptPoint")+" "+ex.Message,ex);}
 }
}
