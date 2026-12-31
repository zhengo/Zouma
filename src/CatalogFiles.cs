using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Reflection;
using System.Globalization;
using System.Collections.Generic;

partial class Store {
 public readonly string DefaultParts;
 public static Store ForApplication(string root){
  string exe=Assembly.GetExecutingAssembly().Location;
  var dir=Path.GetDirectoryName(exe);
  return new Store(root,Path.Combine(dir,"标准件库"));
 }
 // Only built-in labels are used in paths. Imported text stays in the index.
 static string Category(Spec spec){
  if(spec.asset!=null)return "外采件";
  var f=Family.All().FirstOrDefault(x=>spec.name.StartsWith(x.label+" ",StringComparison.Ordinal));
  if(f==null)return "自定义件";
  return f.group==f.label?f.group:Path.Combine(f.group,f.label);
 }
 static string Relative(Spec spec,bool sw){
  spec.Validate();
  return Path.Combine(sw?"SOLIDWORKS":"CATIA",Category(spec),spec.Key()+(sw?".SLDPRT":".CATPart"));
 }
 public string CatalogPath(Spec spec,bool sw)=>Path.Combine(Parts,Relative(spec,sw));
 static string Csv(string value){
  string s=(value??"").Trim();
  if(s.Length>0&&"=+-@".Contains(s[0]))s="'"+s;
  return "\""+s.Replace("\"","\"\"")+"\"";
 }
 static string Verified(string path){
  if(!File.Exists(path+".sha256"))throw new IOException(Ui.T("MissingFileChecksum"));
  string hash=ModelHash(path);
  if(File.ReadAllText(path+".sha256")!=hash)throw new IOException(Ui.T("FileChangedOriginalPreserved"));
  return hash;
 }
 public string RecordResult(Spec spec,bool sw,string source){
  // The CAD operation has succeeded. A catalog problem must never trigger a second insertion.
  try{
   string relative=Relative(spec,sw),dest=Path.Combine(Parts,relative);
   if(!string.Equals(Path.GetFileName(source),Path.GetFileName(dest),StringComparison.OrdinalIgnoreCase))
    throw new IOException(Ui.T("FilenameAndSpecificationDoNotMatch"));
   string hash=Verified(source);
   if(!string.Equals(Path.GetFullPath(source),Path.GetFullPath(dest),StringComparison.OrdinalIgnoreCase)){
    if(!File.Exists(dest)){
     Directory.CreateDirectory(Path.GetDirectoryName(dest));CheckVacant(dest);
     string tmp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
     try{
      if(sw){
       using(var input=OpenModelRead(source))
       using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))input.CopyTo(output);
      }else File.Copy(source,tmp,false);
      if(ModelHash(tmp)!=hash)throw new IOException(Ui.T("SourceChangedDuringCopy"));
      File.Move(tmp,dest);
      Stamp(dest);
     }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    if(Verified(dest)!=hash)throw new IOException(Ui.T("AnotherFileHasThisSpecificationBoth"));
   }
   string index=Path.Combine(Parts,"零件索引.csv");
   string id=Csv(relative)+",";
   using(var file=new FileStream(index,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.Read)){
    using(var reader=new StreamReader(file,Encoding.UTF8,true,4096,true)){
     string line;
     while((line=reader.ReadLine())!=null)if(line.StartsWith(id,StringComparison.OrdinalIgnoreCase))return "";
    }
    file.Position=file.Length;
    using(var writer=new StreamWriter(file,new UTF8Encoding(true))){
     if(file.Length==0)writer.WriteLine("相对路径,平台,名称及规格,标准或型号,材料,密度(g/cm³),单重(g),单重来源,文件校验值");
     double grams=spec.Weight();
     writer.WriteLine(id+string.Join(",",new[]{sw?"SOLIDWORKS":"CATIA",spec.name,spec.standard,spec.material,spec.density.ToString(CultureInfo.InvariantCulture),grams==0?"":grams.ToString("0.######",CultureInfo.InvariantCulture),grams==0?"未知":spec.grams>0?"指定":"估算",hash}.Select(Csv)));
    }
   }
   return "";
  }catch(Exception ex){return Ui.T("CatalogEntryIncompleteDoNotInsert")+ex.Message;}
 }
}
#if CHECKS
partial class Desk{
 static void CheckCatalog(string root,List<Spec> specs,Action<string> log){
  var store=new Store(Path.Combine(root,"filing"),Path.Combine(root,"release","标准件库"));
  string project=Path.Combine(root,"assembly");Directory.CreateDirectory(project);
  foreach(bool sw in new[]{false,true}){
   var paths=specs.Select(s=>store.CatalogPath(s,sw)).ToArray();
   if(paths.Distinct().Count()!=specs.Count||paths.Select(Path.GetDirectoryName).Distinct().Count()!=11)throw new Exception("category");
   var spec=specs[3];string path=paths[3];
   string src=Path.Combine(project,Path.GetFileName(path));
   File.WriteAllText(src,"isolated offline route fixture");Store.Stamp(src);
   using(var held=sw?File.Open(src,FileMode.Open,FileAccess.ReadWrite,FileShare.Read):null){
    if(store.RecordResult(spec,sw,src)!=""||store.RecordResult(spec,sw,src)!=""||File.ReadAllText(path)!="isolated offline route fixture")throw new Exception("publish");
   }
   if(sw){
    using(var held=File.Open(path,FileMode.Open,FileAccess.ReadWrite,FileShare.Read))
     if(store.RecordResult(spec,true,src)!="")throw new Exception("open catalog target");
    File.WriteAllText(src,"changed source");
    using(var held=File.Open(src,FileMode.Open,FileAccess.ReadWrite,FileShare.Read))
     if(store.RecordResult(spec,true,src)==""||File.ReadAllText(path)!="isolated offline route fixture")throw new Exception("changed source accepted");
    File.WriteAllText(src,"isolated offline route fixture");
    log("SOLIDWORKS shared reads, catalog copy and changed source guard OK");
   }
   File.WriteAllText(path,"edited");
   if(store.RecordResult(spec,sw,src)==""||File.ReadAllText(path)!="edited")throw new Exception("conflict");
  }
  if(File.ReadAllLines(Path.Combine(store.Parts,"零件索引.csv")).Length!=3)throw new Exception("index duplicate");
  log("2 platforms / 11 families / 87 specs / project reference preserved / verified copy / index deduplication / conflict OK");
 }
}
#endif
