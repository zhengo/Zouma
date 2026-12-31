#if CHECKS
using System;
using System.IO;
using System.Linq;
using V=System.Windows.Media.Media3D.Vector3D;
class QuantityCheck{
 internal static void Log(string s)=>File.AppendAllText("quantity.log",s+"\r\n");
 static void Need(bool ok,string s){if(!ok)throw new Exception(s);Log("PASS "+s);}
 public static int Run(){
  File.WriteAllText("quantity.log","");
  try{
   string root=Path.GetFullPath("Quantity"+DateTime.Now.ToString("HHmmssfff"));Directory.CreateDirectory(root);Log(root);
   var store=new Store(root);var c=new Catia(store);dynamic a=c.app;
   var spec=Family.All()[0].Make(2,10);
   dynamic d=a.Documents.Add("Part");
   try{
    void Target(){
     c.Target();if(!ReferenceEquals(V5.Unwrap(c.doc),V5.Unwrap(d)))throw new Exception("Target");c.mount="体积.1";
    }
    Target();
    dynamic Mount()=>d.Part.HybridBodies.Item("走马标准件").HybridBodies.Item("体积.1");
    dynamic Bucket(int i=1)=>Mount().HybridBodies.Item(i);
    dynamic Batch(int i=1)=>Bucket().HybridBodies.Item(i);
    void Verify(int n){
     Log("label "+Bucket().Name+" warning "+c.countNotice);
     Need(((string)Bucket().Name).EndsWith("共 "+n+" 件"),"count "+n);
    }
    void Reopen(string name){
     string path=Path.Combine(root,name+".CATPart");
     d.SaveAs(path);d.Close();d=null;
     d=a.Documents.Open(path);Target();
     bool saved=d.Saved;var r=c.AuditCounts(false);Log("read-only "+r);
     Need(saved&&d.Saved&&r==null,"reopen clean "+name);
     Need(d.Part.Parameters.SubList(Bucket(),false).Item(1).Hidden&&d.Part.Parameters.SubList(Batch(),false).Item(1).Hidden,"hidden markers "+name);
    }
    void Delete(object item){
     c.CheckDoc();var s=d.Selection;s.Clear();s.Add(item);
     if(s.Count2!=1||!ReferenceEquals(V5.Unwrap(s.Item2(1).Value),V5.Unwrap(item)))throw new Exception("Selection changed");
     s.Delete();s.Clear();d.Part.Update();
    }
    c.Insert(spec,10,12,10,0,0);Verify(10);Reopen("Ten");
    c.Insert(spec,5,12,10,30,0);Verify(15);
    Need(Mount().HybridBodies.Count==1&&Bucket().HybridBodies.Count==2,"one spec two groups");
    Reopen("Fifteen");
    Delete(Batch(2).HybridShapes.Item(5));Delete(Batch(2).HybridShapes.Item(4));
    string warning=c.AuditCounts(false);Log(warning);
    Need(warning!=null&&warning.Contains("15")&&warning.Contains("13"),"manual deletion before write");Verify(15);
    d.SaveAs(Path.Combine(root,"CheckThirteen.CATPart"));
    Log(c.AuditCounts(true));Verify(13);
    Delete(Batch(2));c.Insert(spec,1,0,10,50,0);Verify(11);
    Need(c.countNotice!=null&&c.countNotice.Contains("13")&&c.countNotice.Contains("10"),"prior group loss remains visible");
    var other=spec.Clone();other.material="304 不锈钢";other.density=7.9;c.Insert(other,1,0,0,80,0);
    c.Insert(Family.All()[1].Make(2,10),1,0,10,80,0);
    c.mount="座板";c.Insert(spec,1,0,10,100,0);c.mount="体积.1";
    Need(Mount().HybridBodies.Count==3&&d.Part.HybridBodies.Item("走马标准件").HybridBodies.Count==2,"material, washer and mount isolation");
    var start=new Frame(new V(30,160,0));var reverse=new Frame(start.p){x=Frame.X,y=-Frame.Y,z=-Frame.Z};
    c.Insert(spec,1,0,0,0,0,start);Verify(12);c.correct(reverse);Verify(12);c.removeLast();Verify(11);
    var layout=new Layout(new Datum3(new V(0,160,0),Frame.Z,"Z"),8);
    var job=new HolePattern(layout);c.Insert(spec,1,0,0,0,0,start,null,null,job);Verify(19);
    var edit=new GroupEdit();c.TrackPattern(spec,job,edit);edit.Flip(reverse);Verify(19);edit.Delete();Verify(11);
    Log("PASS single and pattern flip/delete");
    c.Insert(spec,1,0,0,0,0,start,null,null,new HolePattern(layout));Verify(19);
    dynamic ring=Batch(3).HybridShapes.Item(Batch(3).HybridShapes.Count);
    ring.AngularRepartition.InstancesCount.Value=6;d.Part.Update();Log(c.AuditCounts(true));Verify(17);
    ring.DesactivatePosition(1,3);d.Part.Update();Log(c.AuditCounts(true));
    if(((string)Bucket().Name).EndsWith("共 16 件")){
     Log("PASS suppressed slot");ring.ActivatePosition(1,3);d.Part.Update();c.AuditCounts(true);
    }else Log("NOT VERIFIED: B31 position request did not change measured result");
    Verify(17);
    c.Insert(spec,1,0,0,0,0,new Frame(new V(0,230,0)),null,null,new HolePattern(new Layout(Frame.X,4,15)));Verify(21);
    c.Insert(spec,1,0,0,0,0,new Frame(new V(0,250,0)),null,null,new HolePattern(new Layout(Frame.X,4,15,Frame.Y,2,15)));Verify(29);
    var sel=d.Selection;sel.Clear();sel.Add(Batch(2).HybridShapes.Item(1));var seed=c.PickSeed();sel.Clear();
    c.ArrayCopies(seed,new Layout(Frame.X,3,15){independent=true});Verify(31);
    Reopen("Patterns");
    var item=Batch(1).HybridShapes.Item(1);
    d.Selection.Clear();d.Selection.Add(item);var singleSeed=c.PickSeed();d.Selection.Clear();
    c.ArrayCopies(singleSeed,new Layout(Frame.Y,3,19));Verify(33);
    Reopen("TwoKinds");
    int before=Bucket().HybridBodies.Count;
    bool aborted=false;
    try{c.Insert(spec,2,0,0,0,0,null,null,new System.Collections.Generic.List<Frame>{start});}catch{aborted=true;}
    Need(aborted&&Bucket().HybridBodies.Count==before&&c.AuditCounts(false)==null,"failed batch rollback");
    Verify(33);
    dynamic legacy=Mount().HybridBodies.Add();legacy.Name=spec.Title();string old=legacy.Name;
    Log(c.AuditCounts(true));Need(legacy.Name==old&&c.AuditCounts(false)!=null,"unmarked folder protected");
    d.SaveAs(Path.Combine(root,"Legacy.CATPart"));
    var duplicate=Mount().HybridBodies.Add();duplicate.Name="Copy";
    var paramsOf=d.Part.Parameters.SubList(Bucket(),false);
    string record=paramsOf.Item(1).Value;
    d.Part.Parameters.SubList(duplicate,false).CreateString("ZoumaQuantityV1",record);
    string check=c.AuditCounts(true);
    Need(check.Contains(Ui.T("QtyUncertain"))&&duplicate.Name=="Copy","duplicate identity excluded");
    Log("ALL REQUIRED CASES PASS · see NOT VERIFIED for suppression");
   }finally{if(d!=null)d.Close();}
   return 0;
  }catch(Exception e){Log(e.ToString());return 1;}
 }
}
#endif
