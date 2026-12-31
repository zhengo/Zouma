using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Security.Principal;
using System.IO.Compression;

partial class Store {
 public static string User=>WindowsIdentity.GetCurrent().Name;
 public static string Hash(byte[] bytes){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","");}
 // SOLIDWORKS retains a write handle on referenced parts. Read only and
 // share that handle. Existing checksum checks still guard every reuse.
 internal static FileStream OpenModelRead(string path){
   return new FileStream(path,FileMode.Open,FileAccess.Read,
     path.EndsWith(".SLDPRT",StringComparison.OrdinalIgnoreCase)?FileShare.ReadWrite:FileShare.Read);
 }
 internal static string ModelHash(string path){
   using(var input=OpenModelRead(path))
   using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","");
 }
 public static string Json(object o)=>new JavaScriptSerializer{MaxJsonLength=4194304,RecursionLimit=24}.Serialize(o);
 public static T Parse<T>(string s){
   if(s.Contains("__type")||s.Contains(@"\u005f")||s.Contains(@"\u005F"))throw new InvalidDataException(Ui.T("TypeMetadataIsUnsupported"));
   return new JavaScriptSerializer{MaxJsonLength=4194304,RecursionLimit=24}.Deserialize<T>(s);
 }
 public readonly string Root;
 public string Parts{get;private set;}
 // Recheck the saved output preference before writing an assembly reference.
 string Route=>Path.Combine(Root,"assembly.txt");
 public bool Beside{
   get=>!File.Exists(Route)||File.ReadAllText(Route)!="fixed";
   set=>File.WriteAllText(Route,value?"assembly":"fixed");
 }
 public string Destination(Spec s,bool sw,string document,string approved=null){
   string folder=null;
   if(Beside){
     if(string.IsNullOrWhiteSpace(document)||!Path.IsPathRooted(document)||
        !document.EndsWith(sw?".SLDASM":".CATProduct",StringComparison.OrdinalIgnoreCase)||!File.Exists(document))
       throw new InvalidOperationException(Ui.T("SaveTheAssemblyFirstOrSelect"));
     folder=Path.GetDirectoryName(Path.GetFullPath(document));
   }
   if(folder!=null&&!Directory.Exists(folder))throw new IOException(Ui.T("CheckTheTargetFolderAndWrite"));
   string path=folder==null?CatalogPath(s,sw):Path.Combine(folder,sw?s.Key()+".SLDPRT":s.FileName());
   if(approved!=null&&!string.Equals(approved,path,StringComparison.OrdinalIgnoreCase))
      throw new IOException(Ui.T("AssemblyPathOrSaveSettingsChanged"));
   return path;
 }
 public static void CheckVacant(string file){
   if(File.Exists(file+".sha256")||Directory.Exists(file+".sha256")||Directory.Exists(file))
     throw new IOException(Ui.T("ConflictingFolderOrLeftoverChecksumNo")+file);
 }
 public static void Stamp(string file){
   string hash=ModelHash(file);
   using(var stream=new FileStream(file+".sha256",FileMode.CreateNew,FileAccess.Write))
   using(var text=new StreamWriter(stream))text.Write(hash);
 }
 public void SetParts(string folder){
   folder=Path.GetFullPath(folder);Directory.CreateDirectory(folder);
   File.WriteAllText(Path.Combine(Root,"output.txt"),folder);Parts=folder;
 }
 public string Db=>Path.Combine(Root,"catalog.json");
 public string Asset(string id,bool sw=false)=>Path.Combine(Root,id+(sw?".SLDPRT":".CATPart"));
 public List<Spec> Items=new List<Spec>();
 public Store(string root):this(root,Path.Combine(root,"Parts")){}
 public Store(string root,string catalog){
   Root=root;DefaultParts=Parts=Path.GetFullPath(catalog);Directory.CreateDirectory(Root);LoadTint();var cfg=Path.Combine(Root,"output.txt");if(File.Exists(cfg))Parts=File.ReadAllText(cfg);
   if(File.Exists(Db)){Items=Parse<List<Spec>>(File.ReadAllText(Db));foreach(var s in Items)s.Validate();}
 }
 public void Commit(List<Spec> rows){
   var tmp=Db+Guid.NewGuid().ToString("N");
   File.WriteAllText(tmp,Json(rows));
   if(File.Exists(Db))File.Replace(tmp,Db,Db+".bak");else File.Move(tmp,Db);
   Items=rows;
 }
 public void Save(Spec s,string file=null) {
   s=s.Clone();s.author=User;
   byte[] bytes=null;
   if(file!=null){
     s.sw=file.EndsWith(".SLDPRT",StringComparison.OrdinalIgnoreCase);
     if(!s.sw&&!file.EndsWith(".CATPart",StringComparison.OrdinalIgnoreCase)||new FileInfo(file).Length>67108864)throw new Exception(Ui.T("OnlyCATPartOrSLDPRTFilesUp"));
     bytes=File.ReadAllBytes(file);s.asset=Hash(bytes);
   }
   s.Validate();
   if(Items.Any(a=>a.Key()==s.Key()))throw new Exception(Ui.T("ThisSpecificationIsAlreadyInThe"));
   if(bytes!=null&&!File.Exists(Asset(s.asset,s.sw)))File.WriteAllBytes(Asset(s.asset,s.sw),bytes);
   Commit(new[]{s}.Concat(Items).ToList());
 }
 public void Export(string path){
   using(var z=new ZipArchive(new FileStream(path,FileMode.CreateNew),ZipArchiveMode.Create)){
    var entry=z.CreateEntry("V5Parts1.json");
    using(var sw=new StreamWriter(entry.Open()))sw.Write(Json(Items));
    foreach(var srcPath in Items.Where(s=>s.asset!=null).Select(s=>Asset(s.asset,s.sw)).Distinct())using(var file=File.OpenRead(srcPath))using(var stream=z.CreateEntry(Path.GetFileName(srcPath)).Open())file.CopyTo(stream);
   }
 }
 static byte[] Read(ZipArchive z,string file,long max){
   var e=z.GetEntry(file);if(e==null||e.Length<1||e.Length>max)throw new Exception(Ui.T("IncompleteOrOversizedPackage"));
   var bytes=new byte[(int)e.Length];using(var s=e.Open()){int n=0;while(n<bytes.Length){int k=s.Read(bytes,n,bytes.Length-n);if(k<=0)throw new InvalidDataException();n+=k;}if(s.ReadByte()!=-1)throw new InvalidDataException();}return bytes;
 }
 public int Import(string path,Func<string,bool> confirm){
   using(var z=new ZipArchive(File.OpenRead(path),ZipArchiveMode.Read)){
    var all=Parse<List<Spec>>(Encoding.UTF8.GetString(Read(z,"V5Parts1.json",4194304)).TrimStart('\uFEFF'));
    if(all.Count>2000)throw new Exception(Ui.T("Limit2000ItemsPerPackage"));
    var seen=new HashSet<string>(Items.Select(s=>s.Key()));var rows=new List<Spec>();
    var assets=new Dictionary<string,byte[]>();long total=0;
    foreach(var s in all){
     s.Validate();if(!seen.Add(s.Key()))continue;
     if(s.asset!=null&&!assets.ContainsKey(Asset(s.asset,s.sw))){
       var bytes=Read(z,Path.GetFileName(Asset(s.asset,s.sw)),67108864);total+=bytes.Length;
       if(total>268435456||Hash(bytes)!=s.asset)throw new Exception(Ui.T("OversizedAttachmentOrInvalidChecksum"));
       assets.Add(Asset(s.asset,s.sw),bytes);
     }
     rows.Add(s);
    }
    int conflicts=rows.Count(x=>Items.Any(y=>x.code==y.code));
    if(rows.Count==0||!confirm(Ui.F("AddItemsAndSkipDuplicatesKeep",rows.Count,all.Count-rows.Count,conflicts,assets.Count)))return 0;
    foreach(var kv in assets)if(!File.Exists(kv.Key))File.WriteAllBytes(kv.Key,kv.Value);
    Commit(rows.Concat(Items).ToList());return rows.Count;
   }
 }
}
