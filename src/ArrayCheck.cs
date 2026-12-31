#if CHECKS
using System;
using System.IO;
using System.Linq;
using V=System.Windows.Media.Media3D.Vector3D;

class ArrayCheck{
 public static int Run(string[] args){
  bool sw=args[1]=="sw";string log=Path.GetFullPath(sw?"swarray.log":"catarray.log");
  string root=Path.GetFullPath((sw?"SW":"B31")+DateTime.Now.ToString("HHmmssfff"));
  File.WriteAllText(log,root+"\r\n");void Log(string text)=>File.AppendAllText(log,text+"\r\n");
  try{
   if(!sw&&args.Length>2){V5.session=PanelSession.Accept(args[2]);System.Threading.Thread.Sleep(350);}
   var store=new Store(root);var spec=Family.All()[0].Make(5,20);
   var solid=sw?new Solid(store):null;
   dynamic app=sw?solid.app:V5.Connect();
   foreach(bool assembly in new[]{false,true}){
    string type=assembly?"Product":"Part";
    dynamic d=sw?solid.NewDoc(assembly?2:1):app.Documents.Add(type);
    try{
     var host=new Host(store,sw);host.Target();Log("new "+host.title);
     if(host.assembly!=assembly)throw new Exception("wrong target type");
     if(sw?!SwObject.Same(d,app.ActiveDoc):!ReferenceEquals(V5.Unwrap(d),V5.Unwrap(app.ActiveDocument)))throw new Exception("target");
     var start=new Frame(new V(50,0,0)){x=Frame.Y,y=Frame.Z,z=Frame.X};
     string asm=Path.Combine(root,sw?"ArrayAsm.SLDASM":"ArrayAsm.CATProduct"),dest=null;
     if(assembly){
      bool blocked=false;
      try{host.Destination(spec);}catch(InvalidOperationException){blocked=true;}
      if(!blocked)throw new Exception("unsaved was accepted");
      store.Beside=false;
      if(host.Destination(spec)!=store.CatalogPath(spec,sw))throw new Exception("wrong fixed location");
      store.Beside=true;Log("unsaved blocked, fixed fallback by explicit choice OK");
      if(sw)Solid.Save(d,asm);else d.SaveAs(asm);
      host.Target();dest=host.Destination(spec);
      if(Path.GetDirectoryName(dest)!=root||File.Exists(dest))throw new Exception("location");
     }
     var actual=host.Place(spec,start,dest);
     if(assembly){
      string link=sw?d.GetComponents(true)[0].GetPathName():d.Product.Products.Item(1).ReferenceProduct.Parent.FullName;
      if(!string.Equals(actual,dest,StringComparison.OrdinalIgnoreCase)||!File.Exists(dest)||!string.Equals(link,dest,StringComparison.OrdinalIgnoreCase))throw new Exception("wrong component path");
      Log("resolved component "+link);
     }
     if(sw){
      d.ClearSelection2(true);dynamic obj=assembly?d.GetComponents(true)[0]:d.GetBodies2(0,false)[0];
      if(!(assembly?obj.Select4(false,d.SelectionManager.CreateSelectData(),false):obj.Select2(false,d.SelectionManager.CreateSelectData())))throw new Exception("selection");Log("selection type "+d.SelectionManager.GetSelectedObjectType3(1,-1));
     }else{
      d.Selection.Clear();d.Selection.Add(assembly?d.Product.Products.Item(1):d.Part.HybridBodies.Item("走马标准件").HybridBodies.Item("未指定").HybridBodies.Item(1).HybridBodies.Item(1).HybridShapes.Item(1));
     }
     var seed=host.ReadSeed();Log("seed "+seed.name+" "+Frame.Fmt(seed.frame.p)+" vol "+seed.volume);
     var axis=new Datum3(new V(0,0,0),Frame.Z,"Z");
     var ring=new Layout(axis,6);var row=new Layout(Frame.X,4,35);var grid=new Layout(Frame.X,4,35,Frame.Y,3,-24);
     void Verify(Layout layout,int count){
      layout.independent=true; // This suite checks independent copies and vacant positions.
      int before=host.Count(seed,layout);
      Log(layout.Label+" plan "+before);
      if(before!=count)throw new Exception("wrong plan");
      var n=host.Pattern(seed,layout);
      int rem=host.Count(seed,layout);Log(layout.Label+" added "+n+" missing "+rem);
      if(n!=count||rem!=0||host.Pattern(seed,layout)!=0)throw new Exception("duplicate");
     }
     Verify(row,3);Verify(grid,8);Verify(ring,5);
     var prefix=assembly?"ArrayAsm":"ArrayPart";
     if(sw){
      int n=assembly?d.GetComponentCount(true):((object[])d.GetBodies2(0,false)).Length;
      if(n!=17)throw new Exception("count "+n);
      d.ViewZoomtofit2();
      if(assembly){if(!d.Save3(1,new OutInt(),new OutInt()))throw new Exception("asm save");}
      else Solid.Save(d,Path.Combine(root,prefix+".SLDPRT"));
     }else{
      int n=0;
      if(assembly)n=d.Product.Products.Count;
      else{
       var groups=d.Part.HybridBodies.Item("走马标准件").HybridBodies.Item("未指定").HybridBodies.Item(1).HybridBodies;
       for(int i=1;i<=groups.Count;i++){
        var hs=groups.Item(i).HybridShapes;
        for(int j=1;j<=hs.Count;j++){
         if(Catia.TypeOf(hs.Item(j))!="HybridShapeVolumeExplicit")throw new Exception("non explicit");
         n++;
        }
       }
      }
      if(n!=17)throw new Exception("count "+n);
      app.ActiveWindow.ActiveViewer.Reframe();
      if(assembly)d.Save();else d.SaveAs(Path.Combine(root,prefix+".CATPart"));
     }
     if(assembly){
      if(Directory.Exists(store.Parts)&&Directory.GetFiles(store.Parts).Length!=0||Directory.GetFiles(root,"*.sha256").Length!=1)throw new Exception("extra files");
      for(int i=0;i<17;i++){
       string file=sw?d.GetComponents(true)[i].GetPathName():d.Product.Products.Item(i+1).ReferenceProduct.Parent.FullName;
       if(!string.Equals(file,dest,StringComparison.OrdinalIgnoreCase))throw new Exception("wrong shared reference");
      }
      Log("17 references to one local file OK");
     }
     Log(type+" 17 OK");
    }finally{if(sw)app.CloseDoc(d.GetTitle());else d.Close();}
   }
   Log("PASS");return 0;
  }catch(Exception e){Log(e.ToString());return 1;}
 }
}
#endif
