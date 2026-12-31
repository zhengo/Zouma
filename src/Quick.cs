using System;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Shapes;

partial class Quick {
 public readonly Window window=Desk.Load("Panel");
 readonly Store db;
 bool sw;
 string expected;
 bool coords;
 int qty;
 double pitch,x,y,z;
 readonly Preview preview;
 IPanelHost host;
 #if CHECKS
 internal IPanelHost TestHost;
 #endif
 IPanelHost CreateHost(){
  #if CHECKS
  if(TestHost!=null)return TestHost;
  #endif
  return new Host(db,sw);
 }
 bool changing,busy,ring,linear;
 Layout layout;
 Datum3[] selected=new Datum3[3];
 Spec spec,baseline;
 Datum3 hole,face,axis;
 Seed seed;
 Frame pose;
 int total;
 T C<T>(string id) where T:class=>window.FindName(id) as T;
 ComboBox Box(string id)=>C<ComboBox>(id);
 TextBox Input(string id)=>C<TextBox>(id);
 Button B(string id)=>C<Button>(id);
 void Say(string id,string value){
  var t=C<TextBlock>(id);if(t.Text==value)return;t.Text=value;t.ToolTip=value;
 }
 void Hint(string value,bool error=false){
  Say("Hint",value);C<TextBlock>("Hint").Foreground=Ink(error?"#AB4718":"#30536B");
 }
 void Show(string id,bool yes)=>C<FrameworkElement>(id).Visibility=yes?Visibility.Visible:Visibility.Collapsed;
 static Brush Ink(string value)=>(Brush)new BrushConverter().ConvertFromString(value);
 void On(string id,Action action)=>B(id).Click+=(s,e)=>{
  if(busy||!B(id).IsEnabled)return;
  try{
   busy=true;db.ColorFailed=false;db.InactiveCount=0;action();
   if(db.InactiveCount>0)Hint(C<TextBlock>("Hint").Text+" "+Ui.F("InactiveComponents",db.InactiveCount),true);
   if(db.ColorFailed)Hint(C<TextBlock>("Hint").Text+" "+Ui.T("TintFailed"),true);
  }
  catch(OperationCanceledException ex){Hint(ex.Message);}
  catch(Exception ex){Hint(ex.Message,true);}
  finally{busy=false;window.IsEnabled=true;
   if(Grouped&&host is Host live){
    string note=live.TakeCountNotice();
    if(note!=null||id=="Apply"||id=="DeleteLast"||id=="Correct")CountMessage(note);
   }
  }
 };
 public Quick(Store data,bool sw,string expected=null){
  db=data;this.sw=sw;this.expected=expected;
  window.Title+=" "+Updates.Current.ToString(3);
  var bounds=SystemParameters.WorkArea;
  window.Left=Math.Max(bounds.Left,bounds.Right-window.Width-42);window.Top=bounds.Top+Math.Max(5,(bounds.Height-760)/2);
  window.MaxHeight=bounds.Bottom-window.Top-6;
  window.Closing+=(s,e)=>e.Cancel=busy;
  preview=new Preview(C<Viewport3D>("Tiny"));
  InitPicker();InitTools();
  foreach(var name in new[]{"Offset","Total","N1","N2","Pitch1","Pitch2","Qty","Pitch","X","Y","Z"})Input(name).TextChanged+=(a,b)=>Refresh();
  C<CheckBox>("Flip").Click+=(a,b)=>Refresh();
  foreach(string key in new[]{"Two","Back1","Back2"})C<CheckBox>(key).Click+=(a,b)=>Refresh();
  foreach(var i in new[]{1,2}){
    Box("Dir"+i).SelectionChanged+=(a,b)=>Refresh();
    On("Read"+i,()=>ReadDir(i));
  }
  On("CoordTab",()=>Mode(false,false,true));
  On("LineTab",()=>Mode(true,true));
  On("PlaceTab",()=>Mode(false));On("RingTab",()=>Mode(true));
  On("Clear",()=>{if(correct==null){Reset();return;}ForgetCorrection();hole=usedHole=null;correctedSide=null;seatMode=0;Refresh();});B("Close").Click+=(s,e)=>window.Close();
  foreach(string id in new[]{"Hole","Face","Axis","Seed"})On(id,()=>Pick(id));
  On("Correct",FlipLast);On("DeleteLast",DeleteLast);On("Apply",Apply);
  InitCount();InitBranch();InitCombined();InitMount();InitScene();Reset();Mode(false);
 }
 void ForgetTarget(){
  host=null;CountMessage(null);ResetBranch();ClearReferences();
  Input("Offset").Text="0";C<CheckBox>("Flip").IsChecked=false;
  Say("Doc",Ui.T("ConnectsOnReadOrInsert"));
  B("Connect").Content=Ui.T("Connect");
  if(AssemblyPage(tool))Mode(false);else DescribeScene();
 }
 void Reset(){
  if(host==null)ForgetTarget();
  else{try{VerifyTarget();ClearReferences();}catch{ /* VerifyTarget clears stale picks */ }}
  Input("Offset").Text="0";C<CheckBox>("Flip").IsChecked=false;Refresh();
 }
 public void Mode(bool circle,bool lines=false,bool coordinates=false,string extra=""){
  if(AssemblyPage(extra)&&!InAssembly)return;
  if(circle||coordinates||extra!=""){seatMode=0;ForgetCorrection();correctedSide=null;}
  if((tool=="Batch")!=(extra=="Batch"))face=null;tool=extra;
  Show("OtherTools",coordinates||AssemblyPage(extra));
  ring=circle;linear=lines;coords=coordinates;
  Show("HoleSection",!coords&&tool!="Swap");Show("CoordSection",coords);
  C<ScrollViewer>("Body").ScrollToTop();
  Show("PlaceSection",!ring&&tool!="Bill");
  foreach(string id in new[]{"PlaceTab","CoordTab","RingTab","LineTab","BatchTab","SwapTab","BillTab"}){
   bool active=tool!=""?id==tool+"Tab":id==(coords?"CoordTab":!ring?"PlaceTab":linear?"LineTab":"RingTab");
   B(id).Background=Ink(active?"#1D415C":"#E6ECF2");B(id).Foreground=active?Brushes.White:Ink("#1C3A53");
  }
  B("Apply").Content=ring?(linear?Ui.T("CreateLinearPattern"):Ui.T("CreateCircularPattern")):Ui.T("InsertPart");ShowTools();DescribeScene();Refresh();
 }
 void ConnectHost(){
   if(host!=null){VerifyTarget();return;}
   try{
    CheckSession();
    IPanelHost h;
    try{h=Cad(()=>{var live=CreateHost();live.Target();live.Verify();return live;});}
    catch(System.Runtime.InteropServices.COMException ex){throw new Exception(Ui.T("OpenTheTargetIn")+(sw?"SOLIDWORKS":"CATIA")+Ui.T("AndDismissAnyDialogs")+ex.Message);}
    if(!sw&&!string.IsNullOrEmpty(expected)&&h.title!=expected)throw new Exception(Ui.T("ActiveDocumentDiffersFromTheMacro"));
    host=h;BlockDocument(false);
    if(Grouped&&h is Host live)CountMessage(Work(Ui.T("WorkingCheck"),()=>live.CountReview(false)));
    DescribeScene();Say("Doc",h.title);C<TextBlock>("Doc").ToolTip=h.full;B("Connect").Content=Ui.T("Reconnect");
   }catch{BlockDocument(true);throw;}
 }
 void ReadDir(int i){
  selected[i]=null;Box("Dir"+i).SelectedIndex=3;
  try{ConnectHost();Request("Read"+i);selected[i]=Cad(()=>host.Read(false));}finally{Refresh();}
 }
 void Pick(string id){
  if(id=="Hole"||id=="Face"){if(GroupAction)seatMode=0;ForgetCorrection();correctedSide=null;}
  switch(id){
   case "Hole":usedHole=null;hole=null;break;case "Face":face=null;if(tool=="Batch")batchPlane=null;break;
   case "Seed":seed=null;break;case "Axis":axis=null;break;
  }
  try{
   ConnectHost();Request(id);
   switch(id){
    case "Hole":hole=Cad(()=>host.Read(false));break;case "Face":face=Cad(()=>host.Read(true));if(tool=="Batch")batchPlane=face;break;
    case "Seed":seed=Cad(()=>host.ReadSeed());break;case "Axis":axis=Cad(()=>host.Read(false));break;
   }
  }finally{Refresh();}
  if(WithPattern&&hole!=null&&face!=null&&(id=="Hole"||id=="Face"))RevealParameters();
 }
 int drawnCount=-1;
 void Draw(int n){
  if(n==drawnCount)return;drawnCount=n;
  var dial=C<Canvas>("Dial");dial.Children.Clear();
  void Dot(double x,double y,double d,string fill,string stroke){
   var el=new Ellipse{Width=d,Height=d,Fill=Ink(fill),Stroke=Ink(stroke),StrokeThickness=1};
   Canvas.SetLeft(el,x+67-d*.5);Canvas.SetTop(el,y+67-d*.5);dial.Children.Add(el);
  }
  Dot(0,0,126,"#F1F6F9","#C3D1DD");Dot(0,0,94,"#F1F6F9","#B9CDDA");Dot(0,0,40,"#FFFFFF","#A9BCCA");
  for(int i=0;i<n;i++){
   double a=i*Math.PI*2/n;
   Dot(Math.Sin(a)*47,-Math.Cos(a)*47,i==0?16:Math.Min(14,242.0/n),i==0?"#FFAE44":"#007E72","#FFFFFF");
  }
 }
 static double Num(string text){
  if(!double.TryParse(text,NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out double v)||!(Math.Abs(v)<=100000))throw new Exception(Ui.T("EnterAValidMmValueUsing"));
  return v;
 }
 void Refresh(){
  if(changing)return;
  MountUI();SeatUI();PatternUI();Show("SizeNotice",false);
  B("Apply").IsEnabled=B("Generate").IsEnabled=B("Copy").IsEnabled=false;
  Input("Pitch").IsEnabled=Input("Qty").Text.Trim()!="1";
  B("Hole").IsEnabled=B("Face").IsEnabled=!blocked&&family!=null;
  Say("HoleText",hole?.Text??Ui.T("CylinderCircleOrAxis"));Say("FaceText",face?.Text??Ui.T("FlatFaceOrPlane"));
  Say("SeedText",seed?.name??SeedLabel());Say("AxisText",axis?.Text??Ui.T("CenterBoreOrAxis"));
  try{
   if(tool!=""){RefreshTools();return;}
   if(ring){
    ReadLayout(linear);
    if(seed==null){Hint(SeedHelp());return;}
    if(layout==null){Hint(Ui.T("SelectACylinderCircularEdgeOr"));return;}
    layout.Plan(seed.frame,new Frame[0]);
    Hint(linear?Ui.T("CountIncludesTheSeedOccupiedPositions"):Ui.F("RadiusMm",seed.frame.Radius(axis))+(host.assembly?Ui.T("MeasuredFromSeedOrigin"):Ui.T("MeasuredFromSeedVolumeCenter")));
   }else{
    ReadPart();
    if(coords){
     if(!int.TryParse(Input("Qty").Text,out qty)||qty<1||qty>100)throw new Exception(Ui.T("QuantityMustBeAWholeNumber"));
     Weight(qty);
     pitch=qty==1?0:Num(Input("Pitch").Text);
     if(qty>1&&pitch<=0)throw new Exception(Ui.T("UsePositivePitchUpTo100000"));
     x=Num(Input("X").Text);y=Num(Input("Y").Text);z=Num(Input("Z").Text);
     string notice=qty>1&&pitch<spec.layers.Max(t=>Math.Max(t.width,t.top))?Ui.T("PitchIsLessThanPartWidth"):"";
     Hint(Ui.F("FirstMmQty",x,y,z,qty)+(qty>1?Ui.T("XPitch519")+pitch+" mm":"")+notice,notice!="");
     B("Apply").IsEnabled=!blocked;if(blocked)Hint(Ui.T("ConnectsOnReadOrInsert"));return;
    }
    double off=Num(Input("Offset").Text);
    if(hole!=null&&hole.dia>0&&spec.layers.First().label=="螺杆"&&hole.dia+.0001<spec.layers.First().width){
     Say("SizeText",Ui.F("ShankWarning",hole.dia,spec.layers.First().width));Show("SizeNotice",true);
    }
    if(WithPattern)ReadLayout(ByLine);
    if(hole==null||face==null){Hint(CommandFirst?Ui.T(hole==null?"GuideHole":"GuideFace"):hole==null?Ui.T("SelectAHoleThenClickRead"):Ui.T("SelectAFaceNormalToThe"));return;}
    if(spec.code.StartsWith("GB70P1WS"))off-=spec.layers.FirstOrDefault(t=>t.label=="平垫")?.z??0;
    bool screw=spec.layers.First().label=="螺杆";
    automatic=screw&&!sw?hole.ReverseForBore(face):null;
    seatOffset=off;
    pose=Frame.Seat(hole,face,ReverseSeat,off);
    ShowDirection(screw);
    if(usedHole==hole){
     if(GroupAction){Weight(placedCount);Hint(Ui.F("CompactResult",placedCount));}
     else Hint(Ui.T(correct!=null?"SeatRetained":"NextHole"));
     return;
    }
    if(WithPattern){
     if(layout==null){Hint(Ui.T("SelectACylinderCircularEdgeOr"));return;}
     Positions(pose,layout);Weight(layout.total);B("Apply").Content=Ui.F("QuickInsert",layout.total);
     Hint(Ui.F("CombinedSummary",layout.total));B("Apply").IsEnabled=!blocked;return;
    }
    Hint(Ui.T("Origin")+Frame.Fmt(pose.p)+(screw?" mm":Ui.T("MmPartZ")+Frame.Fmt(pose.z)));
   }
   B("Apply").IsEnabled=true;
  }catch(Exception e){Hint(e.Message,true);}
 }
 string Record(string dest){
  #if CHECKS
  if(TestHost!=null)return "";
  #endif
  return dest==null?"":db.RecordResult(spec,sw,dest);
 }
 void Apply(){
  ConnectHost();
  if(!ring&&(tool==""||tool=="Batch")){UpdateBranch(writing:true);SetMount();}
  if(tool!=""){ApplyTools();return;}
  if(ring){RunPattern();return;}
  string dest=Cad(()=>host.Destination(spec));
  VerifyTarget();
  if(coords){
   Work(Ui.T("WorkingPlace"),()=>host.Insert(spec,qty,pitch,x,y,z,dest));
   Hint(Ui.T("Inserted")+qty+Ui.T("Into")+host.title+Ui.T("ReviewAndSave")+Record(dest));return;
  }
  if(WithPattern){PlacePattern(dest);return;}
  Work(Ui.T("WorkingPlace"),()=>host.Place(spec,pose,dest));
  correct=(host as Host)?.Correction;removeLast=(host as Host)?.RemoveLast;
  if(correct!=null){
   usedHole=hole;
   opposite=Frame.Seat(hole,face,!ReverseSeat,seatOffset);
  }else hole=null;
  Refresh();Hint(Ui.T(correct==null?"InsertedOnePartMountingFaceRetained":"SeatRetained")+Record(dest));
 }
}
