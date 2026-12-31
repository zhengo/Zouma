#if CHECKS
using System;
using System.IO;
using System.Linq;
class Trials {
 public static void Live(Action<string> log,Store store,int only=-1) {
  store.Beside=false;var c=new Catia(store);dynamic a=c.app;
  dynamic orig=a.Documents.Count>0?a.ActiveDocument:null;
  try{
   foreach(string kind in new[]{"Product","Part"}){
    dynamic dest=a.Documents.Add(kind);
    try{
     c.Target();log("test "+c.title+" "+c.kind);
     if(!ReferenceEquals(V5.Unwrap(dest),V5.Unwrap(c.doc)))throw new Exception("测试文档不匹配");
     var rows=Family.All();
     for(int j=0;j<rows.Count;j++){
      if(only>=0&&j!=only)continue;
      if(kind=="Product"&&j>0)continue;Family f=rows[j];Spec s=f.Make(f.DefaultSize,f.length);int n=j==0?3:1;
      try{
       string r=c.Insert(s,n,25,kind=="Part"?j%4*100:0,kind=="Part"?j/4*100:0,0);
       if(kind=="Product"){
        var ps=dest.Product.Products;
        if(ps.Count!=3)throw new Exception("count");
        c.Insert(s,1,25,75,0,0);
        if(ps.Count!=4)throw new Exception("repeat count");
        var first=ps.Item(1);
        for(int ix=1;ix<=4;ix++){
          var ch=ps.Item(ix);
          var shared=ReferenceEquals(V5.Unwrap(first.ReferenceProduct),V5.Unwrap(ch.ReferenceProduct));
          log("  ref "+ix+" "+shared+" "+ch.Name);
          if(!shared)throw new Exception("instance not shared");
        }
        dest.SaveAs(Path.Combine(store.Root,"Assembly.CATProduct"));
        log("OK "+f.id+" "+ps.Count+" "+ps.Item(ps.Count).PartNumber+" "+r);
       }else{
        var p=dest.Part;var sets=p.HybridBodies.Item("走马标准件").HybridBodies.Item("未指定").HybridBodies;var g=sets.Item(sets.Count).HybridBodies.Item(1);
        dynamic item=g.HybridShapes.Item(g.HybridShapes.Count);
        log("OK "+f.id+" "+g.HybridShapes.Count+" "+Catia.TypeOf(item)+" "+r);
        try{var m=dest.GetWorkbench("SPAWorkbench").GetMeasurable(p.CreateReferenceFromObject(item));log("  volume mm3 "+m.Volume*1e9); if(j==0&&Math.Abs((double)m.Volume*1e9-971.774)>.01)log("FAIL volume");}catch(Exception err){log(err.Message);}
       }
      }catch(Exception e){log("FAIL "+f.id+" "+e.Message);}
     }
    if(kind=="Part"){log("groups "+dest.Part.HybridBodies.Count+" bodies "+dest.Part.Bodies.Count);dest.SaveAs(Path.Combine(store.Root,"Volumes.CATPart"));}
    }finally{dest.Close();}
   }
  }finally{if(orig!=null)orig.Activate();}
 }
 [STAThread] public static int Main(string[] args){
  string path=Path.GetFullPath("verify.txt"); File.WriteAllText(path,"");Action<string> log=s=>File.AppendAllText(path,DateTime.Now.ToString("HH:mm:ss")+" "+s+"\r\n");
  try{Live(log,new Store(Path.GetFullPath("tests/run"+DateTime.Now.ToString("HHmmss"))),args.Length>0?int.Parse(args[0]):-1);log("done");return 0;}catch(Exception e){log(e.ToString());return 1;}
 }
}

#endif

