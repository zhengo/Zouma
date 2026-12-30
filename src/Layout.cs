using System;
using System.Collections.Generic;
using System.Linq;
using V=System.Windows.Media.Media3D.Vector3D;
using static System.Math;

// A layout contains the original. Every transform is relative to the same seed.
sealed class Layout {
 public readonly Datum3 axis;
 public bool independent;
 public bool Linked(int additions)=>!independent&&additions==total-1;
 public readonly int columns,rows;
 public readonly V a,b;
 public readonly bool reverse;
 public bool circle=>axis!=null;
 public int total=>columns*rows;
 public string Label=>circle?"圆周阵列":rows==1?"单向直线阵列":"双向直线阵列";
 public Layout(Datum3 axis,int count,bool rev=false){
   if(axis==null)throw new Exception(Ui.T("ReadTheRotationAxis"));
   if(count<2||count>100)throw new Exception(Ui.T("Use2100InstancesPerCircle"));
   this.axis=axis;columns=count;rows=1;reverse=rev;
 }
 public Layout(V first,int n,double pitch,V second=default(V),int m=1,double pitch2=0){
   if(n<2||n>100||m<1||m>100||n*m>100)throw new Exception(Ui.T("UseAtLeast2InDirection"));
   V Step(V v,double d){
    if(!(v.Length>.00001))throw new Exception(Ui.T("SelectADirection"));
    if(!(Abs(d)>=.01&&Abs(d)<=100000))throw new Exception(Ui.T("PitchMustBe001100000"));
    v.Normalize();return v*d;
   }
   columns=n;rows=m;a=Step(first,pitch);
   if(m>1){
    b=Step(second,pitch2);
    if(V.CrossProduct(a,b).Length<a.Length*b.Length*.0001)throw new Exception(Ui.T("DirectionsMustNotBeParallelChange"));
   }
 }
 public List<Frame> Plan(Frame seed,IEnumerable<Frame> occupied){
   var taken=occupied.ToList();
   if(circle)return seed.Pattern(axis,total,reverse,taken);
   var result=new List<Frame>();
   for(int j=0;j<rows;j++)for(int i=0;i<columns;i++){
    if(i==0&&j==0)continue;
    var p=seed.p+a*i+b*j;
    if(!(p.Length<2e6))throw new Exception(Ui.T("PatternExceedsTheCoordinateLimits"));
    if(result.Any(f=>(f.p-p).Length<.001)||(p-seed.p).Length<.001)throw new Exception(Ui.T("DirectionOrPitchCreatesOverlappingPositions"));
    if(!taken.Any(f=>(f.p-p).Length<.001))result.Add(new Frame(p){x=seed.x,y=seed.y,z=seed.z});
   }
   return result;
 }
 public double Degrees(Frame seed,Frame dest){
  V u=axis.axis,v=seed.p-axis.point,w=dest.p-axis.point;
  v-=u*V.DotProduct(v,u);w-=u*V.DotProduct(w,u);
  var angle=Atan2(V.DotProduct(u,V.CrossProduct(v,w)),V.DotProduct(v,w))*180/PI;
  return angle<0?angle+360:angle;
 }
 public string Detail=>circle?Ui.F("AroundCircleApartAxisDirection",total,360d/total,axis.Text,Frame.Fmt(axis.axis)):
    Ui.F("Direction1PositionsStepMm",columns,Frame.Fmt(a))+(rows>1?Ui.F("Direction2PositionsStepMm",rows,Frame.Fmt(b)):"");
}
partial class Seed{
 public double volume,area;
 public bool Similar(Seed other)=>Abs(volume-other.volume)<=Max(1e-6,volume*1e-7)&&Abs(area-other.area)<=Max(1e-5,area*1e-7);
 public void Verify(Seed current){
  if(current==null||!Similar(current)||!frame.Same(current.frame))throw new Exception(Ui.T("SeedChangedOrRemovedReadIt"));
 }
 public void CheckCopy(Seed copy,Frame destination){
  if(!Similar(copy)||(copy.frame.p-destination.p).Length>.001)throw new Exception(Ui.T("CopyVolumeOrPositionCheckFailed"));
 }
}
