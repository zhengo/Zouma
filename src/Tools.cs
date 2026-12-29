using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using V=System.Windows.Media.Media3D.Vector3D;

interface ITools {
 List<Datum3> Holes(bool scan,out Datum3 plane);
 List<Frame> Vacant(string file,List<Frame> desired);
 string Batch(Spec spec,List<Frame> frames,string file);
 string Swap(Seed old,Spec spec,string file);
 List<BomItem> Bill(bool flatten);
}
partial class Host:ITools {
 ITools Native=>solid!=null?(ITools)solid:cat;
 public List<Datum3> Holes(bool scan,out Datum3 plane){Verify();return Native.Holes(scan,out plane);}
 public List<Frame> Vacant(string file,List<Frame> wanted){Verify();return Native.Vacant(file,wanted);}
 public string Batch(Spec spec,List<Frame> frames,string file){
  Check(spec);Verify();HoleSet.Validate(frames);
  if(assembly&&Vacant(file,frames).Count!=frames.Count)throw new Exception(Ui.T("MountingPositionsChangedConfirmAgain"));
  return Native.Batch(spec,frames,file);
 }
 public string Swap(Seed old,Spec spec,string file){Check(spec);Verify();SwapGuard.Validate(old,file);return Native.Swap(old,spec,file);}
 public List<BomItem> Bill(bool flatten){Verify();var list=Native.Bill(flatten);Verify();return list;}
}
static class HoleSet {
 public static void Validate(List<Frame> frames){
  if(frames==null||frames.Count<1||frames.Count>100||frames.Any(f=>!(f.p.Length<=100000)))throw new Exception(Ui.T("Place1100PartsWithin100000"));
 }
 public static List<Datum3> Unique(IEnumerable<Datum3> all,Datum3 plane=null){
  var result=new List<Datum3>();
  foreach(var a in all){
   if(a==null||!(a.dia>0&&a.dia<=200000))continue;
   if(plane!=null&&(Math.Abs(V.DotProduct(a.axis,plane.axis))<.99999||Math.Abs(V.DotProduct(a.point-plane.point,plane.axis))>.01))continue;
   if(!result.Any(b=>Math.Abs(a.dia-b.dia)<.001&&Math.Abs(V.DotProduct(a.axis,b.axis))>.99999&&V.CrossProduct(a.point-b.point,b.axis).Length<.001))result.Add(a);
  }
  if(result.Count==0)throw new Exception(Ui.T("NoHolesFoundScanAFlat"));
  return result.OrderBy(a=>a.dia).ThenBy(a=>a.point.X).ThenBy(a=>a.point.Y).ThenBy(a=>a.point.Z).ToList();
 }
 public static List<Frame> Seats(IEnumerable<Datum3> axes,Datum3 plane,bool flip,double offset){
  var result=new List<Frame>();
  foreach(var a in axes){
   var f=Frame.Seat(a,plane,flip,offset);
   if(!result.Any(b=>(b.p-f.p).Length<.001))result.Add(f);
  }
  Validate(result);return result;
 }
 public static List<Frame> Free(List<Frame> wanted,List<Frame> used)=>wanted.Where(w=>!used.Any(u=>(w.p-u.p).Length<.001)).ToList();
}
static class SwapGuard {
 public static bool Equal(string a,string b)=>string.Equals(a,b,StringComparison.OrdinalIgnoreCase);
 public static void Validate(Seed old,string file){
  if(old==null||!File.Exists(old.path)||!Path.IsPathRooted(old.path))throw new Exception(Ui.T("ReadASavedAccessibleTopLevel"));
  if(string.IsNullOrEmpty(file)||Equal(Path.GetFileName(old.path),Path.GetFileName(file)))throw new Exception(Ui.T("DuplicateFilenameChangeSizeOrMaterial"));
 }
 public static void Verify(Frame before,Frame now,string original,string current,string config,string nowConfig){
  if(!before.Same(now)||!Equal(original,current)||config!=nowConfig)throw new Exception(Ui.T("PositionReferenceOrConfigurationChangedRead"));
 }
}
class BomItem {
 public string number="",name="",standard="",material="",density="",basis="",path="",config="",status="",instance="";
 public decimal? grams;
 public int qty=1;
 public string Filename=>Path.GetFileName(path);
 public string Mass=>grams.HasValue?(grams.Value*qty).ToString("0.######",CultureInfo.InvariantCulture):"";
 public static string Try(Func<object> read){try{return Convert.ToString(read(),CultureInfo.InvariantCulture).Trim();}catch{return "";}}
 public void Read(Func<string,string> prop){
  name=prop("构件名称");standard=prop("标准或型号");material=prop("构件材料");density=prop("密度_gcm3");basis=prop("单重依据");
  string code=prop("构件代号");if(code!="")number=code;
  if(decimal.TryParse(prop("单重_g").Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var g)&&g>0&&g<=1000000000)grams=g;
 }
 public static List<BomItem> Group(List<BomItem> items){
  return items.GroupBy(x=>new{key=string.IsNullOrWhiteSpace(x.path)?x.instance:x.path.ToUpperInvariant(),x.config,x.number,x.name,x.standard,x.material,x.density,x.grams,x.basis,x.status})
   .Select(g=>{var b=(BomItem)g.First().MemberwiseClone();b.qty=g.Sum(x=>x.qty);return b;}).OrderBy(x=>x.number).ThenBy(x=>x.config).ToList();
 }
 static string Escape(string s){
  s=(s??"").Replace('\r',' ').Replace('\n',' ').Replace('\t',' ').Trim();
  if(s.Length>0&&"=+-@＝＋－＠".Contains(s[0]))s="'"+s;
  return "\""+s.Replace("\"","\"\"")+"\"";
 }
 public static string Csv(List<BomItem> rows,string source,string scope){
  var t=new StringBuilder("序号,代号或零件号,名称,标准或型号,配置,材料,密度(g/cm³),数量,单重(g),总重(g),单重依据,文件名,状态,来源装配,统计方式\r\n");
  int i=0;
  foreach(var x in rows){
   string[] fields={(++i).ToString(),x.number,x.name,x.standard,x.config,x.material,x.density,x.qty.ToString(),x.grams?.ToString("0.######",CultureInfo.InvariantCulture),x.Mass,x.basis,x.Filename,x.status,source,scope};
   t.Append(string.Join(",",fields.Select(Escape))).Append("\r\n");
  }
  return t.ToString();
 }
 public static void Save(string path,string csv){
  using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
  using(var writer=new StreamWriter(file,new UTF8Encoding(true)))writer.Write(csv);
 }
}
