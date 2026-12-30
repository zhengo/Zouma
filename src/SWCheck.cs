#if CHECKS
using System;
using System.IO;
using System.Linq;

static class SWCheck {
 public static int Run(){
  var db=new Store(Path.GetFullPath("sw"+DateTime.Now.ToString("yyyyMMddHHmmssfff")));
  var file=Path.GetFullPath("sw.log");File.WriteAllText(file,"");
  void Log(string m)=>File.AppendAllText(file,m+"\r\n");
  try{
   db.Beside=false;var sw=new Solid(db);Log("SW "+sw.app.RevisionNumber()+" "+db.Root);
   var rows=Family.All();var s=rows[0].Make(rows[0].DefaultSize,20);
   {foreach(var f in rows){
    try{var b=sw.Build(f.Make(f.DefaultSize,f.length));var values=(double[])b.GetMassProperties(1);Log(f.id+" "+values[3]*1e9);}
    catch(Exception e){Log("FAIL "+f.id+" "+e.Message);}
   }
   foreach(int k in new[]{1,2}){
    var d=sw.NewDoc(k);
    try{
     sw.Target();if(!SwObject.Same(sw.target,d))throw new Exception("target changed");
     sw.Insert(s,3,25,5,4,3);
     if(k==1){var parts=(object[])(d).GetBodies2(0,false);foreach(dynamic b in parts){double[] v=(double[])b.GetMassProperties(1);Log($"body x {v[0]*1000} vol {v[3]*1e9}");}}
     else {var instances=(object[])(d).GetComponents(true);foreach(dynamic c in instances){double[] v=(double[])c.Transform2.ArrayData;Log($"instance x {v[9]*1000} {c.GetPathName()}");}}
     d.ViewZoomtofit2();Solid.Save(d,Path.Combine(db.Root,k==1?"Bodies.SLDPRT":"Assembly.SLDASM"));
    }catch(Exception e){Log(e.ToString());}finally{sw.app.CloseDoc(d.GetTitle());}
   }
   }
   foreach(int kind in new[]{1,2}){
    string path=Path.Combine(db.Root,kind==1?"Bodies.SLDPRT":"Assembly.SLDASM");
    OutInt e=new OutInt(),w=new OutInt();var d=sw.app.OpenDoc6(path,kind,1,"",e,w);Log($"open errors {e} warnings {w}");
    if(d==null||!string.Equals(d.GetPathName(),path,StringComparison.OrdinalIgnoreCase))throw new Exception("reopen");
    try{
     if(kind==2) Log("resolve lightweight "+d.ResolveAllLightWeightComponents(false));
     var array=(object[])(kind==1?d.GetBodies2(0,false):d.GetComponents(true));
     if(array.Length!=3)throw new Exception("wrong count after reopen");
     foreach(dynamic entry in array){
      if(kind==2){if(entry.IsSuppressed()||entry.GetModelDoc2()==null||!File.Exists(entry.GetPathName()))throw new Exception("unresolved component "+entry.GetSuppression()); Log("x "+((double[])entry.Transform2.ArrayData)[9]*1000+" component "+entry.GetPathName()+" exists "+File.Exists(entry.GetPathName())+" state "+entry.GetSuppression()+" suppressed "+entry.IsSuppressed()+" resolved "+(entry.GetModelDoc2()!=null));}
     }
     Log("REOPEN "+kind+" OK "+array.Length);
    }finally{sw.app.CloseDoc(d.GetTitle());}
   }
   if(File.Exists(Path.Combine(db.Root,"SW.v5lib")))return 0;
   db.Save(s,sw.Generate(s));db.Export(Path.Combine(db.Root,"SW.v5lib"));
   var db2=new Store(Path.Combine(db.Root,"Copy"));
   if(db2.Import(Path.Combine(db.Root,"SW.v5lib"),msg=>true)!=1||!db2.Items.First().sw)throw new Exception("roundtrip");
   var host=new Host(db2,true);var test=sw.NewDoc(1);
   try{host.Target();if(test.GetTitle()!=host.title)throw new Exception("target");
    host.Insert(db2.Items[0],2,40,0,0,0);if(((object[])test.GetBodies2(0,false)).Length!=2)throw new Exception("asset bodies");
    Log("attached SLDPRT export/import and 2 bodies OK");
   }finally{sw.app.CloseDoc(test.GetTitle());}
   Log("done");return 0;
  }catch(Exception e){Log(e.ToString());return 1;}
 }
}
#endif




