using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

partial class Quick {
 bool HolePage=>!ring&&!coords&&tool=="";
 bool WithPattern=>HolePage&&Tick("AddPattern");
 bool ByLine=>Box("PatternKind").SelectedIndex==1;
 void InitCombined(){
  void Changed(){
   if(!HolePage)return;
   Refresh();
   if(WithPattern)RevealParameters();
  }
  C<CheckBox>("AddPattern").Click+=(s,e)=>Changed();
  Box("PatternKind").SelectionChanged+=(s,e)=>Changed();
 }
 void RevealParameters(){
  window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{
   if(WithPattern)C<ScrollViewer>("Body").ScrollToEnd();
  }));
 }
 void PatternUI(){
  bool show=WithPattern;
  Show("PatternRow",HolePage&&correct==null);
  Show("PatternKind",show);
  Show("PatternNote",!show);
  Show("RingSection",ring||show);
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
  int count=Work(Ui.F("PlacingPattern",plan.total),()=>{
   host.Verify();
   if(Grouped&&host is Host live)return live.PatternFromHole(spec,pose,plan);
   var free=host.assembly?Actions.Vacant(file,wanted):wanted;
   if(free.Count==0)return 0;
   Actions.Batch(spec,free,file);return free.Count;
  });
  if(count==0){Hint(Ui.T("AllPositionsAlreadyUseThisReference"));return;}
  hole=null;correctedSide=null;ForgetCorrection();
  C<CheckBox>("AddPattern").IsChecked=false;
  Refresh();
  string note=count==plan.total?"":Ui.F("OmittedPositions",plan.total-count);
  if(Grouped&&plan.Linked(count-1))note+=Ui.T("PatternEdit");
  Hint(Ui.F("PlacedPattern",count)+note+Record(file));
 }
}

partial class Host {
 internal int PatternFromHole(Spec part,Frame first,Layout plan){
  Check(part);Verify();
  if(cat==null||assembly)throw new InvalidOperationException();
  var job=new HolePattern(plan);
  cat.Insert(part,1,0,first.p.X,first.p.Y,first.p.Z,first,null,null,job);
  return job.count;
 }
}

// A CATPart operation owns the new specification group until the pattern
// succeeds. Never rely on the current selection or a last-in-tree lookup.
sealed class HolePattern {
 internal readonly Layout layout;
 internal int count;
 internal HolePattern(Layout layout){this.layout=layout;}
}
