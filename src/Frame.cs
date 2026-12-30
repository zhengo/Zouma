using System;
using System.Linq;
using System.Collections.Generic;
using V=System.Windows.Media.Media3D.Vector3D;
using static System.Math;

class Datum3 {
 public V point,axis;
 public double dia;
 public V? end1,end2;
 // A trimmed cylinder on one side of the mounting plane identifies the bore side.
 // Edges, infinite lines and cylinders straddling the seat are ambiguous.
 public bool? ReverseForBore(Datum3 plane){
  if(!end1.HasValue||!end2.HasValue||Abs(V.DotProduct(axis,plane.axis))<.99999)return null;
  double a=V.DotProduct(end1.Value-plane.point,plane.axis),b=V.DotProduct(end2.Value-plane.point,plane.axis);
  if(Min(a,b)>=-.001&&Max(a,b)>.01)return true;
  if(Max(a,b)<=.001&&Min(a,b)<-.01)return false;
  return null;
 }
 public string label,mount;
 public Datum3(V p,V normal,string l,double diameter=0){
  if(!(normal.Length>1e-9)||!(p.Length<=2e6))throw new Exception(Ui.T("InvalidOriginOrDirection"));
  point=p;normal.Normalize();axis=normal;label=l;dia=diameter;
 }
 public string Text=>Ui.Label(label)+(dia>0?" Ø"+dia.ToString("0.###"):"")+"   "+Frame.Fmt(point);
}
class Frame {
 public V x,y,z,p;
 public static V X=new V(1,0,0),Y=new V(0,1,0),Z=new V(0,0,1);
 public Frame(V pt){p=pt;x=X;y=Y;z=Z;}
 public static V Read(double[] a,int start,double k=1)=>new V(a[start]*k,a[start+1]*k,a[start+2]*k);
 public static string Fmt(V q)=>$"({q.X:0.###}, {q.Y:0.###}, {q.Z:0.###})";
 public static Frame From(double[] a,bool sw){
  var b=new Frame(Read(a,9,sw?1000:1)){x=Read(a,0),y=Read(a,3),z=Read(a,6)};
  if(!(Abs(V.DotProduct(V.CrossProduct(b.x,b.y),b.z)-1)<1e-5)||sw&&Abs(a[12]-1)>1e-6)throw new Exception(Ui.T("MirroredOrScaledPartsAreUnsupported"));
  return b;
 }
 public Frame Compose(Frame f)=>new Frame(p+Rotate(f.p)){x=Rotate(f.x),y=Rotate(f.y),z=Rotate(f.z)};
 public Frame Inverse(){
  var r=new Frame(new V()){x=new V(x.X,y.X,z.X),y=new V(x.Y,y.Y,z.Y),z=new V(x.Z,y.Z,z.Z)};
  r.p=-r.Rotate(p);return r;
 }
 public V Rotate(V v)=>v.X*x+v.Y*y+v.Z*z;
 public Datum3 Map(Datum3 a)=>new Datum3(p+Rotate(a.point),Rotate(a.axis),a.label,a.dia){
  end1=a.end1.HasValue?p+Rotate(a.end1.Value):(V?)null,
  end2=a.end2.HasValue?p+Rotate(a.end2.Value):(V?)null
 };
 public double[] Matrix(bool sw){
  double k=sw?.001:1;
  var m=new[]{x.X,x.Y,x.Z,y.X,y.Y,y.Z,z.X,z.Y,z.Z,p.X*k,p.Y*k,p.Z*k};
  return sw?m.Concat(new[]{1d,0,0,0}).ToArray():m;
 }
 public static V Turn(V v,V u,double angle)=>v*Cos(angle)+V.CrossProduct(u,v)*Sin(angle)+u*(V.DotProduct(u,v)*(1-Cos(angle)));
 public Frame Spin(Datum3 l,double rad)=>new Frame(l.point+Turn(p-l.point,l.axis,rad)){
  x=Turn(x,l.axis,rad),y=Turn(y,l.axis,rad),z=Turn(z,l.axis,rad)
 };
 public static Frame Seat(Datum3 line,Datum3 face,bool flip,double offset){
  if(line==null||face==null)throw new Exception(Ui.T("ReadTheHoleAndMountingFace"));
  V n=flip?-face.axis:face.axis;
  double dot=V.DotProduct(line.axis,n);
  if(Abs(dot)<.99999)throw new Exception(Ui.T("TheHoleAxisMustBeNormal"));
  V origin=line.point+line.axis*(V.DotProduct(face.point-line.point,n)/dot)+n*offset;
  if(!(origin.Length<2e6))throw new Exception(Ui.T("PositionOutOfRange"));
  var f=new Frame(origin);
  var r=V.CrossProduct(Z,n);double ang=Atan2(r.Length,n.Z);
  if(r.Length<1e-10)r=X;else r.Normalize();
  f.x=Turn(X,r,ang);f.y=Turn(Y,r,ang);f.z=n;
  return f;
 }
 public bool Same(Frame f)=>(p-f.p).Length<.001&&(x-f.x).Length<1e-5&&(y-f.y).Length<1e-5&&(z-f.z).Length<1e-5;
 public double Radius(Datum3 l)=>V.CrossProduct(p-l.point,l.axis).Length;
 public List<Frame> Pattern(Datum3 l,int count,bool flip,IEnumerable<Frame> existing){
  if(count<2||count>100)throw new Exception(Ui.T("Use2100InstancesIncludingThe"));
  if(Radius(l)*Sin(PI/count)<.001)throw new Exception(Ui.T("TheSeedLiesOnTheAxis"));
  var rows=new List<Frame>();
  for(int i=1;i<count;i++){
    var f=Spin(l,(flip?-1:1)*2*PI*i/count);
    if(!existing.Any(o=>(o.p-f.p).Length<.001))rows.Add(f);
  }
  return rows;
 }
}
partial class Seed {
 public dynamic item;
 public Frame frame;
 public string name,path,config;
 public Seed(object obj,Frame pos,string name){item=obj;frame=pos;this.name=name;}
}
