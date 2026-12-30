using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using V=System.Windows.Media.Media3D.Vector3D;

partial class Quick {
 // One serialized CAD action at a time. Keep the WPF dispatcher pumping
 // while the COM call is in progress. Never access controls from the STA.
 Dispatcher cad;
 Dispatcher CadDispatcher{
  get{
   if(cad==null){
    using(var ready=new ManualResetEventSlim()){
     var thread=new Thread(()=>{
      cad=Dispatcher.CurrentDispatcher;ready.Set();Dispatcher.Run();
     }){IsBackground=true,Name="ZOUMA CAD"};
     thread.SetApartmentState(ApartmentState.STA);thread.Start();ready.Wait();
    }
    window.Closed+=(s,e)=>cad.BeginInvokeShutdown(DispatcherPriority.Background);
   }
   return cad;
  }
 }
 T Cad<T>(Func<T> action){
#if CHECKS
  if(TestHost!=null)return action();
#endif
  return CadDispatcher.Invoke(action);
 }
 internal T Work<T>(string label,Func<T> action){
  bool enabled=window.IsEnabled;
  var dispatcher=window.Dispatcher;
  var frame=new DispatcherFrame();
  ExceptionDispatchInfo error=null;
  T result=default(T);
  var timer=new DispatcherTimer(DispatcherPriority.Background);
  var watch=System.Diagnostics.Stopwatch.StartNew();
  void Status()=>Say("ProgressText",label+"   ·   "+watch.Elapsed.TotalSeconds.ToString("0.0")+" s");
  timer.Interval=TimeSpan.FromMilliseconds(150);
  timer.Tick+=(s,e)=>Status();
  window.IsEnabled=false;
  Show("Hint",false);Show("ProgressArea",true);
  try{
   Status();timer.Start();
   CadDispatcher.BeginInvoke(new Action(()=>{
    try{result=action();}catch(Exception e){error=ExceptionDispatchInfo.Capture(e);}
    finally{dispatcher.BeginInvoke(new Action(()=>frame.Continue=false));}
   }));
   Dispatcher.PushFrame(frame);
   error?.Throw();return result;
  }finally{
   timer.Stop();Show("ProgressArea",false);Show("Hint",true);window.IsEnabled=enabled;
  }
 }
 Action<Frame> correct;
 Action removeLast;
 Frame opposite;
 Datum3 usedHole;
 bool? automatic,correctedSide;
 bool ReverseSeat=>sw?Tick("Flip"):correctedSide??automatic??false;
 double seatOffset;
 void ForgetCorrection(){
  placedCount=0;correct=null;removeLast=null;opposite=null;Show("DeleteLast",false);
  Show("Correct",false);Show("Flip",true);Input("Offset").IsEnabled=true;
 }
 void SeatUI(){
  bool last=correct!=null&&tool==""&&!coords&&!ring;
  Show("DeleteLast",last&&removeLast!=null);Show("Correct",last);Show("Flip",!last&&(sw||tool=="Batch"));Input("Offset").IsEnabled=!last;
  Show("DirectionCard",false);
 }
 void ShowDirection(bool screw){
  if(!screw)return;
  Show("DirectionCard",true);
  var d=-pose.z;
  string direction=Frame.Fmt(d);
  if(automatic.HasValue){
   bool inward=(V.DotProduct(d,face.axis)>0)==automatic.Value;
   Say("DirectionText",Ui.T(inward?"IntoBore":"OutOfBore")+"   "+direction);
   C<TextBlock>("DirectionText").Foreground=Ink(inward?"#006F64":"#9B421C");
   C<FrameworkElement>("SectionBolt").RenderTransform=new System.Windows.Media.ScaleTransform(inward?1:-1,1);
   Show("SectionDiagram",true);
  }else{
   Show("SectionDiagram",false);
   Say("DirectionText",Ui.T("CheckShank")+" "+direction);
   C<TextBlock>("DirectionText").Foreground=Ink("#815518");
  }
 }
 void DeleteLast(){
  if(removeLast==null||usedHole==null||hole!=usedHole)return;
  VerifyTarget();
  bool group=GroupAction;var remove=removeLast;
  try{
   Work(Ui.T("WorkingDelete"),()=>{remove();return true;});
   usedHole=null;
  }finally{ForgetCorrection();Refresh();}
  Hint(Ui.T(group?"KeepPattern":"RemovedPlacement"));
 }
 void FlipLast(){
  VerifyTarget();
  if(correct==null||hole!=usedHole||opposite==null)return;
  Action<Frame> commit=correct;Frame target=opposite;
  try{
   Work(Ui.T("WorkingFlip"),()=>{commit(target);return true;});
   if(sw)C<CheckBox>("Flip").IsChecked=!ReverseSeat;else correctedSide=!ReverseSeat;
   opposite=pose;pose=target;Refresh();Hint(GroupAction?Ui.F("GroupFlipped",placedCount):Ui.T("Flipped"));
  }catch{ForgetCorrection();Refresh();throw;}
 }
 void RunPattern(){
  layout.independent=!Tick("Linked");
  int count=Work(Ui.T("WorkingCheck"),()=>host.Count(seed,layout));
  if(count==0){Hint(Ui.T("AllPatternPositionsAreOccupiedNothing"));return;}
  VerifyTarget();
  int added=Work(Ui.F("WorkingPattern",count),()=>{
   if(host.Count(seed,layout)!=count)throw new Exception(Ui.T("ModelChangedConfirmAgain"));
   return host.Pattern(seed,layout);
  });
  bool linked=!sw&&!host.assembly&&layout.Linked(added);
  if(linked){seed=null;Refresh();}
  Hint(added==0?Ui.T("AllPatternPositionsAreOccupiedNothing"):
       Ui.T("Added")+added+Ui.T("ItemsReviewAndSave")+(linked?Ui.T("PatternEdit"):""));
 }
}
