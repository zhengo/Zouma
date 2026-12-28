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
   Say("Vector"+i,"选直边或轴线，点击读取方向");
   throw new Exception("请读取方向"+(i==1?"一":"二")+"，或改用坐标轴。");
  }
  V dir=pick==3?d.axis:pick==2?Frame.Z:pick==1?Frame.Y:Frame.X;
  if(Tick("Back"+i))dir=-dir;
  Say("Vector"+i,(pick==3?d.label+"  ":"")+"单位向量  "+Frame.Fmt(dir));return dir;
 }
 int NumberOf(int i){
  if(!int.TryParse(Input("N"+i).Text,out int n)||n<2||n>100)throw new Exception("启用的方向各需 2–100 件，数量包含原件。");
  return n;
 }
 double Pitch(int i){
  double v=Num(Input("Pitch"+i).Text);
  if(v<.01)throw new Exception("间距至少 0.01 mm，倒序请勾选反向。");
  return v;
 }
 void GridPlan(){
  bool second=Tick("Two");Show("Direction2",second);
  var canvas=C<Canvas>("Matrix");canvas.Children.Clear();Say("GridInfo","");Say("Vector1","");Say("Vector2","");
  var u=GetDirection(1);var v=second?GetDirection(2):new V();
  int n=NumberOf(1),m=second?NumberOf(2):1;
  layout=new Layout(u,n,Pitch(1),v,m,second?Pitch(2):0);
  int count=n*m;
  Say("GridInfo",(second?$"{n} × {m} = {count} 件":$"单向 {n} 件")+$"\n最多新增 {count-1} 件");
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
