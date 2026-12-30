using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

partial class Quick {
 int seatMode;
 int placedCount;
 bool WithPattern=>HolePage&&seatMode>0;
 bool ByLine=>seatMode>1;
 bool GroupAction=>placedCount>0&&correct!=null;
 void InitCombined(){
  for(int i=0;i<4;i++){
   int index=i;
   On("Seat"+i,()=>{
    if(!HolePage||correct!=null)return;
    seatMode=index;
    if(ByLine)C<CheckBox>("Two").IsChecked=seatMode==3;
    Refresh();if(WithPattern)RevealParameters();
   });
  }
  void Filters(bool open){
   Show("Filters",open);
   if(open){Input("Search").Focus();Input("Search").SelectAll();}
  }
  On("ToggleSearch",()=>Filters(C<FrameworkElement>("Filters").Visibility!=Visibility.Visible));
  window.PreviewKeyDown+=(s,e)=>{
   if(!busy&&e.Key==Key.F&&Keyboard.Modifiers==ModifierKeys.Control&&B("ToggleSearch").IsVisible){
    Filters(true);e.Handled=true;
   }
  };
  On("MaterialButton",()=>{
   var more=C<Expander>("More");bool expand=!more.IsExpanded;
   Show("More",expand);more.IsExpanded=expand;
  });
  C<Expander>("More").Collapsed+=(s,e)=>Show("More",false);
  On("Other",()=>Show("OtherTools",C<FrameworkElement>("OtherTools").Visibility!=Visibility.Visible));
 }
 void CompactUI(){
  Show("SeatRow",HolePage||tool=="Batch"||coords&&Grouped);
  Show("SeatOffset",!coords);
  var info=C<TextBlock>("PlaceLabel");
  info.ToolTip=Ui.T(CommandFirst?"PickInstructions":"PickOneReferenceInCADThen");
  info.Text=Ui.T("ShortInfo")+(Tick("Preselected")&&!sw?"  ·  "+Ui.T("ShortRead"):"");
  Show("FixBar",correct!=null);Show("Apply",correct==null);Show("Close",correct==null);
  B("Clear").Content=Ui.T(correct!=null?"SeatNext":"MiniReset");
  B("Clear").ToolTip=Ui.T(correct!=null?"StopEdit":"ClearPicksSeedDirectionsAndOffset");
  B("Correct").Content=Ui.T(GroupAction?"FixGroup":"FlipLast");
  B("DeleteLast").Content=Ui.T(GroupAction?"RemoveGroup":"DeletePlaced");
  B("DeleteLast").ToolTip=GroupAction?Ui.F("OnlyGroup",placedCount):Ui.T("DeleteLastTip");
  B("Correct").ToolTip=Ui.T("StopEdit");
  Show("Two",ring&&linear);
  Show("GridSeed",ring);Show("OrbitHint",ring);Show("CircleSeed",ring);
  Show("GridInfo",ring);
  Show("PickDir1",Box("Dir1").SelectedIndex==3);
  Show("PickDir2",Tick("Two")&&Box("Dir2").SelectedIndex==3);
  if(WithPattern&&ByLine)C<CheckBox>("Two").IsChecked=seatMode==3;
  for(int i=0;i<4;i++){
   var b=B("Seat"+i);
   bool active=i==seatMode;
   b.Background=active?Brushes.White:Brushes.Transparent;
   b.Foreground=active?Ink("#006F63"):Ink("#425E70");
   b.FontWeight=active?FontWeights.SemiBold:FontWeights.Normal;
  }
  bool more=coords||AssemblyPage(tool)||!sw&&Tick("Preselected");
  B("Other").Background=more?Ink("#20536B"):Ink("#E6ECF2");
  B("Other").Foreground=more?Brushes.White:Ink("#1C3A53");
  B("ToggleSearch").Background=Input("Search").Text!=""||Box("Group").SelectedIndex>0?Ink("#B9E9DE"):Ink("#E6ECF2");
  Show("More",family!=null&&C<Expander>("More").IsExpanded);
 }
}
