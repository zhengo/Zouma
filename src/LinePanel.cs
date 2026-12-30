using System;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Shapes;
using V=System.Windows.Media.Media3D.Vector3D;
using static System.Math;

partial class Quick {
 bool Tick(string name)=>C<CheckBox>(name).IsChecked==true;
 V GetDirection(int i){
  int pick=Box("Dir"+i).SelectedIndex;
  var d=selected[i];
  if(pick==3&&d==null){
   Say("Vector"+i,Ui.T("PickAStraightEdgeOrAxis"));
   throw new Exception(Ui.T("ReadDirection")+(i==1?Ui.T("1"):Ui.T("2"))+Ui.T("OrChooseACoordinateAxis"));
  }
  V dir=pick==3?d.axis:pick==2?Frame.Z:pick==1?Frame.Y:Frame.X;
  if(Tick("Back"+i))dir=-dir;
  Say("Vector"+i,(pick==3?Ui.Label(d.label)+"  ":"")+Ui.T("UnitVector")+Frame.Fmt(dir));return dir;
 }
 int NumberOf(int i){
  if(!int.TryParse(Input("N"+i).Text,out int n)||n<2||n>100)throw new Exception(Ui.T("Use2100PositionsPerDirection"));
  return n;
 }
 double Pitch(int i){
  double v=Num(Input("Pitch"+i).Text);
  if(v<.01)throw new Exception(Ui.T("MinimumPitchIs001Mm"));
  return v;
 }
 void GridPlan(){
  bool second=Tick("Two");Show("Direction2",second);
  var canvas=C<Canvas>("Matrix");canvas.Children.Clear();Say("GridInfo","");Say("Vector1","");Say("Vector2","");
  var u=GetDirection(1);var v=second?GetDirection(2):new V();
  int n=NumberOf(1),m=second?NumberOf(2):1;
  layout=new Layout(u,n,Pitch(1),v,m,second?Pitch(2):0);
  int count=n*m;
  Say("GridInfo",(second?Ui.F("Pcs",n,m,count):Ui.F("OneWayPcs",n))+(WithPattern?"":Ui.F("UpToNew",count-1)));
  double strideX=126d/(n-1),strideY=second?66d/(m-1):0;
  double size=Min(13,Min(strideX,second?strideY:18)*.76);
  for(int j=0;j<m;j++)for(int i=0;i<n;i++){
   var orig=i==0&&j==0;
   double x=10+(Tick("Back1")?n-1-i:i)*strideX;
   double y=second?10+(Tick("Back2")?j:m-1-j)*strideY:43;
   double d=orig?Max(6,size+2):size;
   var dot=new Ellipse{Width=d,Height=d,Fill=Ink(orig?"#FFA42D":"#008577")};
   Canvas.SetLeft(dot,x-d/2);Canvas.SetTop(dot,y-d/2);canvas.Children.Add(dot);
  }
 }
}
