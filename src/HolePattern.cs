using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

partial class Quick {
 bool HolePage=>!ring&&!coords&&tool=="";
 void RevealParameters(){
  window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{
   if(WithPattern)C<ScrollViewer>("Body").ScrollToEnd();
  }));
 }
 void PatternUI(){
  bool show=WithPattern;
  Show("PatternRow",HolePage&&correct==null);
  CompactUI();
  Show("RingSection",ring||show&&correct==null);
  Show("SeedRow",ring);Show("PatternGuide",ring);
  bool grid=ring?linear:ByLine;
  Show("Linear",grid);Show("Circular",!grid);
  if(HolePage)B("Apply").Content=Ui.T(show?"PlacePattern":"InsertPart");
 }
 // Both entry points use the same layout, counts and CAD selection controls.
 void ReadLayout(bool grid){
  layout=null;
  if(grid){GridPlan();return;}
  if(!int.TryParse(Input("Total").Text,out total)||total<2||total>100){
   Draw(0);Say("Step","");throw new Exception(Ui.T("UseAWholeNumberFrom2"));
  }
  Draw(total);
  Say("Step",WithPattern?Ui.F("FullStep",360d/total,total):Ui.F("StepUpToNew",360d/total,total-1));
  if(axis!=null)layout=new Layout(axis,total);
 }
 static List<Frame> Positions(Frame first,Layout plan){
  var frames=plan.Plan(first,new Frame[0]);
  frames.Insert(0,first);
  HoleSet.Validate(frames);
  return frames;
 }
 void PlacePattern(string file){
  var plan=layout;
  plan.independent=!Tick("Linked");
  var wanted=Positions(pose,plan);
  var edit=new GroupEdit();
  var reverse=Frame.Seat(hole,face,!ReverseSeat,seatOffset);
  int count=Work(Ui.F("PlacingPattern",plan.total),()=>{
   host.Verify();
   if(host is Host live)return live.PlaceGroup(spec,plan,file,wanted,edit);
   var free=host.assembly?Actions.Vacant(file,wanted):wanted;
   if(free.Count==0)return 0;
   Actions.Batch(spec,free,file);return free.Count;
  });
  if(count==0){Hint(Ui.T("AllPositionsAlreadyUseThisReference"));return;}
  if(edit.Flip!=null&&edit.Delete!=null){
   usedHole=hole;placedCount=count;opposite=reverse;correct=f=>edit.Flip(f);removeLast=()=>edit.Delete();
  }else{
   hole=null;correctedSide=null;ForgetCorrection();seatMode=0;
  }
  Refresh();
  string note=count==plan.total?"":Ui.F("OmittedPositions",plan.total-count);
  if(!GroupAction&&Grouped&&plan.Linked(count-1))note+=Ui.T("PatternEdit");
  if(!GroupAction&&host is Host)note+=" "+Ui.T("GroupNotTracked");
  Hint(Ui.F(GroupAction?"CompactResult":"PlacedPattern",count)+note+Record(file));
 }
}

// A CATPart operation owns the new specification group until the pattern
// succeeds. Never rely on the current selection or a last-in-tree lookup.
sealed class HolePattern {
 internal readonly Layout layout;
 internal int count;
 internal object group,parent,formula;
 internal int[] slots;
 internal List<object> ignore;
 internal HolePattern(Layout layout){this.layout=layout;}
}
