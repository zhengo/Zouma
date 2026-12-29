interface IPanelHost {
 string title{get;}
 string full{get;}
 bool assembly{get;}
 void Target();
 void Verify();
 Datum3 Read(bool plane);
 Seed ReadSeed();
 int Count(Seed seed,Layout layout);
 int Pattern(Seed seed,Layout layout);
 string Destination(Spec spec);
 string Place(Spec spec,Frame frame,string approved);
 string Insert(Spec spec,int count,double pitch,double x,double y,double z,string approved);
 string Generate(Spec spec);
}
partial class Host:IPanelHost {
 readonly Solid solid;
 readonly Catia cat;
 public string title{get;private set;}
 public string full{get;private set;}
 public bool assembly{get;private set;}
 public Host(Store store,bool sw){
  if(sw)solid=new Solid(store);else cat=new Catia(store);
 }
 public void Target(){
  if(solid!=null){solid.Target();title=solid.title;full=solid.full;assembly=solid.assembly;}
  else{cat.Target();full=title=cat.title;assembly=cat.kind=="ProductDocument";
    try{string path=cat.doc.FullName;if(!string.IsNullOrEmpty(path))full=path;}catch{}
  }
 }
 public void Verify(){if(solid!=null)solid.CheckDoc();else cat.CheckDoc();}
 public Datum3 Read(bool plane)=>solid!=null?solid.Pick(plane):cat.Pick(plane);
 public Seed ReadSeed()=>solid!=null?solid.PickSeed():cat.PickSeed();
 public int Count(Seed s,Layout spec)=>solid!=null?solid.Plan(s,spec).Count:cat.Plan(s,spec).Count;
 public int Pattern(Seed s,Layout spec)=>solid!=null?solid.ArrayCopies(s,spec):cat.ArrayCopies(s,spec);
 public int Count(Seed s,Datum3 a,int n,bool rev)=>solid!=null?solid.Plan(s,a,n,rev).Count:cat.Plan(s,a,n,rev).Count;
 public int Pattern(Seed s,Datum3 a,int n,bool rev)=>solid!=null?solid.ArrayCopies(s,a,n,rev):cat.ArrayCopies(s,a,n,rev);
 public string Destination(Spec s){
  Check(s);Verify();
  return !assembly?null:solid!=null?solid.Destination(s):cat.Destination(s);
 }
 public string Place(Spec s,Frame f,string approved=null){
  Check(s);Verify();
  return solid!=null?solid.Insert(s,1,0,f.p.X,f.p.Y,f.p.Z,f,approved):cat.Insert(s,1,0,f.p.X,f.p.Y,f.p.Z,f,approved);
 }
 void Check(Spec s){
  if(s.asset!=null&&s.sw!=(solid!=null))throw new System.Exception(Ui.T("UseANativeFileForThis"));
 }
 public string Generate(Spec s){Check(s);return solid!=null?solid.Generate(s):cat.Generate(s);}
 public string Insert(Spec s,int n,double pitch,double x,double y,double z,string approved=null){Check(s);Verify();return solid!=null?solid.Insert(s,n,pitch,x,y,z,null,approved):cat.Insert(s,n,pitch,x,y,z,null,approved);}
}
