#if CHECKS
using System;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Collections.Generic;
using V=System.Windows.Media.Media3D.Vector3D;
static partial class ToolTrial{
 [DllImport("ole32.dll",PreserveSig=false)]static extern void GetRunningObjectTable(int n,out IRunningObjectTable table);
 [DllImport("ole32.dll",PreserveSig=false)]static extern void CreateBindCtx(int n,out IBindCtx ctx);
 static object Bind(int pid){
  for(int t=0;t<80;t++){
   GetRunningObjectTable(0,out var table);CreateBindCtx(0,out var ctx);table.EnumRunning(out var it);
   var a=new IMoniker[1];
   while(it.Next(1,a,IntPtr.Zero)==0){
    try{
     a[0].GetDisplayName(ctx,null,out var entry);
     if(!entry.EndsWith("SolidWorks_PID_"+pid,StringComparison.OrdinalIgnoreCase))continue;
     table.GetObject(a[0],out var obj);return obj;
    }catch(COMException){}
   }
   System.Threading.Thread.Sleep(750);
  }
  throw new Exception("Test host not found");
 }
 static string root;
 static void Log(string m){File.AppendAllText(Path.Combine(root,"run.log"),m+"\r\n");}
 static void Need(bool ok,string check){if(!ok)throw new Exception(check);Log(check+" OK");}
 public static int Run(string key){
  root=Directory.CreateDirectory(Path.GetFullPath("Live"+DateTime.Now.ToString("HHmmssfff"))).FullName;
  var store=new Store(root);store.Beside=false;
  try{
   if(key.StartsWith("fix-")){CatRegression(store,key.Substring(4));return 0;}
   if(!int.TryParse(key,out int pid)){CatDemo(store,key);return 0;}
   Solid.Isolated=Bind(pid);
   var c=new Solid(store);dynamic a=c.app;
   Need(a.GetProcessID()==pid&&a.GetDocumentCount()==0,"empty isolated host");
   string path=c.Flange();
   dynamic source=a.OpenDoc6(path,1,1,"",new OutInt(),new OutInt()),d=c.NewDoc(2);
   try{
    c.Target();Need(SwObject.Same(c.target,d),"active demo");
    dynamic flange=d.AddComponent5(path,0,"",false,"",0d,0d,0d);
    c.PositionTest(flange,new Frame(new V(60,30,40)){x=Frame.Y,y=Frame.Z,z=Frame.X});
    dynamic body=flange.GetBodies2(0)[0];
    foreach(dynamic face in (object[])body.GetFaces()){
     if(!face.GetSurface().IsPlane())continue;
     dynamic p=flange.GetCorrespondingEntity(face)??face;
     Need(p.Select4(false,d.SelectionManager.CreateSelectData()),"select");
     if(c.Pick(true).point.X>71)break;
    }
    var holes=c.Holes(true,out var plane);Log("axes "+string.Join(";",holes.Select(h=>h.Text)));
    var frames=Make(holes,plane);
    var one=Family.All()[0].Make(5,20);one.Defaults();
    var two=Family.All()[0].Make(5,30);two.Defaults();
    var first=c.Batch(one,frames,c.Destination(one));
    Need(c.Vacant(first,frames).Count==0,"no repeated holes");
    dynamic item=((object[])d.GetComponents(true)).First(o=>((dynamic)o).GetPathName()==first);
    Need(item.Select4(false,d.SelectionManager.CreateSelectData(),false),"select screw");
    var seed=c.PickSeed();
    string second=c.Swap(seed,two,c.Destination(two));
    CheckBill(c,first,second);
    dynamic part=c.NewDoc(1);
    try{c.Target();c.Batch(one,frames.Take(2).ToList(),null);Need(((object[])part.GetBodies2(0,false)).Length==2,"2 bodies");}
    finally{a.CloseDoc(part.GetTitle());}
    Log("PASS SW");
   }finally{a.CloseDoc(d.GetTitle());dynamic open=a.GetOpenDocumentByName(path);if(open!=null)a.CloseDoc(open.GetTitle());}
   return 0;
  }catch(Exception e){Log(e.ToString());return 1;}
 }
 static List<Frame> Make(List<Datum3> holes,Datum3 plane){
  var frames=HoleSet.Seats(holes.Where(h=>Math.Abs(h.dia-6.6)<.01),plane,false,0);
  Need(frames.Count==6&&frames.All(f=>Math.Abs(f.p.X-72)<.01),"6 transformed positions");
  return frames;
 }
 static void CheckBill(ITools c,string first,string second){
  var rows=BomItem.Group(c.Bill(true));
  string csv=BomItem.Csv(rows,"Test","全部");Log(csv);
  BomItem.Save(Path.Combine(root,"BOM.csv"),csv);
  Need(rows.Count==3&&rows.Single(x=>x.path==first).qty==5&&rows.Single(x=>x.path==second).qty==1,"single change / other five intact");
  Need(rows.Single(x=>x.path==second).grams>0,"mass");
 }
 static partial void CatDemo(Store store,string key);
}
#endif
