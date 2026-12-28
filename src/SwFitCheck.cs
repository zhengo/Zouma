#if CHECKS
using System;
using System.IO;
using System.Linq;
using V=System.Windows.Media.Media3D.Vector3D;
partial class Solid {
 internal string Flange(){
   var b=Shape("round",100,0,0,0,0,12);
   b=Combine(b,Shape("round",20,0,0,0,-1,14),15902);
   for(int i=0;i<6;i++)b=Combine(b,Shape("round",6.6,0,36*Math.Cos(i*Math.PI/3),36*Math.Sin(i*Math.PI/3),-1,14),15902);
   var part=NewDoc(1);var path=Path.Combine(data.Root,"Flange04.SLDPRT");
   try{AddBody(part,b,"Flange");Save(part,path);}finally{app.CloseDoc(part.GetTitle());}
   return path;
 }
 internal void PositionTest(dynamic item,Frame f)=>Put(item,f);
}
partial class FitCheck {
 static void SwDemo(Store store,Spec s,Action<string> log){
   var c=new Solid(store);var a=c.app;string path=c.Flange();
   dynamic source=a.OpenDoc6(path,1,1,"",new OutInt(),new OutInt());dynamic d=c.NewDoc(2);
   try{
    c.Target();if(!SwObject.Same(d,c.target))throw new Exception("target");
    dynamic flange=d.AddComponent5(path,0,"",false,"",0d,0d,0d);
    c.PositionTest(flange,new Frame(new V(60,30,40)){x=Frame.Y,y=Frame.Z,z=Frame.X});
    Datum3 line=null,hole=null,plane=null;
    dynamic body=flange.GetBodies2(0)[0];object[] faces=body.GetFaces();
    foreach(dynamic face in faces){
      d.ClearSelection2(true);
      dynamic pick=flange.GetCorrespondingEntity(face)??face;
      if(!pick.Select4(false,d.SelectionManager.CreateSelectData()))throw new Exception("select face");
      bool planar=face.GetSurface().IsPlane();
      Datum3 b=c.Pick(planar);log(b.Text+" "+Frame.Fmt(b.axis));
      if(planar&&b.point.X>71)plane=b;
      if(!planar&&Math.Abs(b.dia-20)<.01)line=b;
      if(!planar&&b.point.Y>65)hole=b;
    }
    var seat=Frame.Seat(hole,plane,false,0);
    if((seat.p-new V(72,66,40)).Length>.001)throw new Exception("wrong seat "+Frame.Fmt(seat.p));
    c.Insert(s,1,0,seat.p.X,seat.p.Y,seat.p.Z,seat);
    foreach(dynamic ins in (object[])d.GetComponents(true)){
      if(ins.GetPathName()==path)continue;
      if(!ins.Select4(false,d.SelectionManager.CreateSelectData(),false))throw new Exception("seed select");break;
    }
    var seed=c.PickSeed();log("seed "+seed.name+" "+Frame.Fmt(seed.frame.p));
    int added=c.ArrayCopies(seed,line,6,false);
    int missing=c.Plan(seed,line,6,false).Count;log("added "+added+" missing "+missing);
    if(added!=5||missing!=0||d.GetComponentCount(true)!=7)throw new Exception("array count");
    foreach(dynamic ins in (object[])d.GetComponents(true)){
      if(ins.GetPathName()==path)continue;
      var f=Frame.From((double[])ins.Transform2.ArrayData,true);log("bolt "+Frame.Fmt(f.p)+" axis "+Frame.Fmt(f.z));
      if(Math.Abs(f.Radius(line)-36)>.001||Math.Abs(f.p.X-72)>.001||ins.GetPathName()!=seed.path)throw new Exception("wrong bolt");
    }
    d.ViewZoomtofit2();Solid.Save(d,Path.Combine(store.Root,"Ring.SLDASM"));
    dynamic part=c.NewDoc(1);
    try{
     c.Target();c.Insert(s,1,0,seat.p.X,seat.p.Y,seat.p.Z,seat);
     double[] props=part.GetBodies2(0,false)[0].GetMassProperties(1d);
     log("COG "+Frame.Fmt(Frame.Read(props,0,1000))+" volume "+props[3]*1e9);
     if(Math.Abs(props[2]*1000-40)>.001||Math.Abs(props[1]*1000-66)>.001||props[0]>=.072)throw new Exception("body");
     part.ViewZoomtofit2();Solid.Save(part,Path.Combine(store.Root,"Placed.SLDPRT"));
    }finally{a.CloseDoc(part.GetTitle());}
    log("PASS");
   }finally{a.CloseDoc(d.GetTitle());a.CloseDoc(source.GetTitle());}
 }
}
#endif


