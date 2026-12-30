using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using System.Collections.Generic;

partial class Quick {
 string tool="";
 Seed swap;
 Datum3 batchPlane;
 bool listing;
 List<Frame> batch;
 List<BomItem> bill;
 string snapshot;
 ITools Actions=>host as ITools??throw new Exception(Ui.T("AssemblyToolsUnavailableForThisConnection"));
 string Scope=>Box("BillScope").SelectedIndex==1?"展开子装配":"仅顶层实例";
 StackPanel Rows=>C<StackPanel>("Candidates");
 IEnumerable<CheckBox> Checks=>Rows.Children.OfType<CheckBox>();
 static string Dia(Datum3 h)=>h.dia.ToString("0.###");
 void InitTools(){
  foreach(string page in new[]{"Batch","Swap","Bill"})On(page+"Tab",()=>Mode(false,false,false,page));
  On("Scan",()=>FindHoles(true));On("Multi",()=>FindHoles(false));
  On("SelectAll",()=>Mark(true));On("SelectNone",()=>Mark(false));
  Box("Diameter").SelectionChanged+=(s,e)=>{if(!listing)Mark(true);};
  On("SwapRead",()=>{
   swap=null;Refresh();ConnectHost();if(!InAssembly)throw new Exception(Ui.T("SelectATopLevelComponentIn"));
   Request("SwapRead");
   var item=Cad(()=>host.ReadSeed());if(!File.Exists(item.path))throw new Exception(Ui.T("SelectASavedFullyLoadedPart"));
   swap=item;Refresh();
  });
  On("BillRead",ReadBill);
  Box("BillScope").SelectionChanged+=(s,e)=>{ClearBill();Refresh();};
 }
 void ClearBill(){
  bill=null;snapshot=null;Say("BillTotal",Ui.T("WaitingForAssembly"));C<ListBox>("BillList").Items.Clear();
 }
 void ClearTools(){
  swap=null;batch=null;batchPlane=null;ClearBill();listing=true;Rows.Children.Clear();Box("Diameter").Items.Clear();listing=false;
 }
 void ShowTools(){
  if(tool=="Batch")face=batchPlane;
  Show("BillSection",tool=="Bill");Show("BatchSection",tool=="Batch");
  Show("SwapSection",tool=="Swap");Show("PlaceLabel",tool=="");Show("SingleHole",tool=="");
  if(tool!="")B("Apply").Content=tool=="Swap"?Ui.T("ReplaceSelected"):tool=="Bill"?Ui.T("ExportCSV"):Ui.T("InsertBatch");
 }
 void FindHoles(bool scan){
  ConnectHost();batch=null;face=batchPlane=null;
  listing=true;Rows.Children.Clear();var box=Box("Diameter");box.Items.Clear();
  try{
   Request(scan?"Scan":"Multi");
   Datum3 plane=null;var found=Work(Ui.T("WorkingCheck"),()=>Actions.Holes(scan,out plane));batchPlane=face=plane;
   var groups=found.GroupBy(Dia).OrderByDescending(g=>g.Count()).ToList();
   box.Items.Add(new ComboBoxItem{Content=Ui.T("AllDiameters"),Tag=""});
   foreach(var g in groups)box.Items.Add(new ComboBoxItem{Content="Ø "+g.Key+" mm   ·   "+g.Count()+Ui.T("Positions"),Tag=g.Key});
   int i=0;
   foreach(var h in found){
    var check=new CheckBox{Content=(++i).ToString("00")+"   Ø"+Dia(h)+"    "+Frame.Fmt(h.point),Tag=h,Margin=new Thickness(7,4,0,4)};
    check.Click+=(s,e)=>Refresh();Rows.Children.Add(check);
   }
   box.SelectedIndex=1;
  }finally{listing=false;Mark(true);}
 }
 void Mark(bool on){
  string dia=(Box("Diameter").SelectedItem as ComboBoxItem)?.Tag as string;
  foreach(var c in Checks){
    bool show=string.IsNullOrEmpty(dia)||dia==Dia((Datum3)c.Tag);
    c.Visibility=show?Visibility.Visible:Visibility.Collapsed;c.IsChecked=show&&on;
  }
  Refresh();
 }
 void ReadBill(){
  ClearBill();Refresh();ConnectHost();
  if(!InAssembly)throw new Exception(Ui.T("OpenACATProductOrSLDASMAssembly"));
  bool expand=Box("BillScope").SelectedIndex==1;
  var rows=BomItem.Group(Work(Ui.T("WorkingCheck"),()=>Actions.Bill(expand)));
  if(rows.Count==0)throw new Exception(Ui.T("NoItemsToCount"));
  bill=rows;snapshot=BomItem.Csv(rows,host.title,Scope);
  int unknown=rows.Where(r=>!r.grams.HasValue).Sum(r=>r.qty);
  decimal known=rows.Sum(r=>(r.grams??0)*r.qty);
  Say("BillTotal",Ui.F("RowsQtyKnownGMissingMass",bill.Count,rows.Sum(r=>r.qty),known,unknown));
  var list=C<ListBox>("BillList");
  foreach(var x in rows){
   string header=x.name!=""?x.name:x.number;
   string sub=string.Join("  ·  ",new[]{Ui.Label(x.status),x.config,Ui.Material(x.material),x.Mass==""?Ui.T("MassUnknown"):x.Mass+" g"}.Where(a=>a!=""));
   list.Items.Add(new TextBlock{Text=header+"   × "+x.qty+"\n"+sub,TextWrapping=TextWrapping.Wrap,ToolTip=x.path+"\n"+Ui.Label(x.standard)});
  }
  Refresh();
 }
 void RefreshTools(){
  if(tool=="Bill"){
   B("Apply").IsEnabled=bill!=null;
   Hint(bill==null?Ui.T("ReadTheAssemblyTreeWithoutOpening"):Ui.T("DataIsCheckedAgainBeforeExport"));return;
  }
  if(tool=="Swap"){
   Say("SwapName",swap?.name??Ui.T("SelectOneTopLevelPartIn"));
   Say("SwapPose",swap==null?Ui.T("OnlyTheSelectedInstanceChangesOrigin"):Ui.T("Origin")+Frame.Fmt(swap.frame.p)+"    +Z "+Frame.Fmt(swap.frame.z));
   ReadPart();
   if(swap==null){Hint(Ui.T(CommandFirst?"GuideSwap":"ReadTheSeedThenChooseThe"));return;}
   if(SwapGuard.Equal(Path.GetFileName(swap.path),FileName))throw new Exception(Ui.T("SameSpecificationAdjustParametersFirst"));
   Hint(Ui.T("KeepsTheLocalCoordinateSystemCheck"));
  }else{
   batch=null;B("Apply").Content=Ui.T("InsertBatch");ReadPart();
   var a=Checks.Where(c=>c.IsChecked==true).Select(c=>(Datum3)c.Tag).ToList();
   if(a.Count==0){Hint(Checks.Any()?Ui.T("SelectTheHolesToPopulate"):Ui.T(CommandFirst?"GuideScan":"ScanAFlatFaceOrCtrl"));return;}
   if(face==null){Hint(Ui.T("Selected665")+a.Count+Ui.T(CommandFirst?"GuideBatchFace":"HolesSelectAndReadOneMounting"));return;}
   double off=Num(Input("Offset").Text);
   if(spec.code.StartsWith("GB70P1WS"))off-=spec.layers.FirstOrDefault(t=>t.label=="平垫")?.z??0;
   batch=HoleSet.Seats(a,face,C<CheckBox>("Flip").IsChecked==true,off);
   Weight(batch.Count);
   B("Apply").Content=Ui.T("InsertBatch667")+batch.Count+Ui.T("Pcs668");
   if(spec.layers.First().label=="螺杆"&&a.Any(h=>h.dia<spec.layers.First().width))throw new Exception(Ui.T("AHoleIsSmallerThanThe"));
   Hint(Checks.Count()+Ui.T("Candidates")+batch.Count+Ui.T("PositionsZ")+Frame.Fmt(batch[0].z)+Ui.T("ExcludeOuterEdgesBossesAndUnrelated"));
  }
  B("Apply").IsEnabled=true;
 }
 void ApplyTools(){
  if(AssemblyPage(tool)&&!InAssembly)throw new Exception(Ui.T("OpenACATProductOrSLDASMAssembly"));
  if(tool=="Bill"){
   bool expand=Box("BillScope").SelectedIndex==1;
   string Review()=>BomItem.Csv(BomItem.Group(Work(Ui.T("WorkingCheck"),()=>Actions.Bill(expand))),host.title,Scope);
   var dlg=new SaveFileDialog{Filter=Ui.T("ExcelCSVCsv"),FileName="BOM"+DateTime.Now.ToString("yyyyMMddHHmmss"),OverwritePrompt=false};
   if(dlg.ShowDialog(window)!=true)return;
   VerifyTarget();
   if(snapshot!=Review()){ClearBill();Refresh();throw new Exception(Ui.T("AssemblyChangedReadTheBOMAgain"));}
   if(File.Exists(dlg.FileName))throw new IOException(Ui.T("FileExistsChooseADifferentName"));
   BomItem.Save(dlg.FileName,snapshot);Hint(Ui.T("Exported")+bill.Count+Ui.T("Rows")+dlg.FileName);return;
  }
  var path=Cad(()=>host.Destination(spec));
  string head=host.full+"\n"+Ui.Summary(family,spec)+"\n"+(path??Ui.T("UnlinkedGeometryInPart"))+"\n";
  if(tool=="Swap"){
   SwapGuard.Validate(swap,path);
   if(!Approve(head+Ui.T("ReplaceOnly")+swap.name+Ui.T("Original")+swap.path+Ui.T("KeepOrigin")+Frame.Fmt(swap.frame.p)+Ui.T("AndOrientationCheckMatesAndConstraints")))return;
   VerifyTarget();window.IsEnabled=false;
   string file=Work(Ui.T("WorkingPlace"),()=>Actions.Swap(swap,spec,path));
   string report=Record(file);Reset();Hint(Ui.T("ReplacedOneInstanceAndVerifiedIts")+report);return;
  }
  var free=Cad(()=>Actions.Vacant(path,batch));
  if(free.Count==0)throw new Exception(Ui.T("AllPositionsAlreadyUseThisReference"));
  if(!Approve(head+Ui.T("Add684")+free.Count+Ui.T("PcsSkip")+(batch.Count-free.Count)+Ui.T("Pcs686")+(host.assembly?Ui.T("OnlyIdenticalReferencesAtTheSame"):Ui.T("CheckThePartForExistingBodies"))+Ui.T("FirstPositions")+string.Join("  ",free.Take(4).Select(f=>Frame.Fmt(f.p)))+Ui.T("ConfirmThatUnrelatedHolesAreExcluded")))return;
  VerifyTarget();window.IsEnabled=false;
  string dest=Work(Ui.T("WorkingPlace"),()=>Actions.Batch(spec,free,path));
  string msg=Record(path==null?null:dest);Reset();Hint(Ui.T("Inserted")+free.Count+Ui.T("PcsReviewAndSave")+msg);
 }
}
