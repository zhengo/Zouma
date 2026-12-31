using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Controls;

partial class Catia {
 const string CountTag="ZoumaQuantityV1", BatchTag="ZoumaBatchV1";
 static readonly CultureInfo InvCount=CultureInfo.InvariantCulture;
 internal string countNotice;
 // Parameters belong to the individual HybridBody. No absolute path, index or
 // localized tree name is used as a persistent reference.
 class Bucket {
  internal object set,tag;
  internal string key,title;
  internal double volume,area;
  internal int last;
  internal string Record(int n)=>string.Join("|",key,volume.ToString("R",InvCount),area.ToString("R",InvCount),n.ToString(InvCount),title);
  internal string Label(int n)=>title+" · 共 "+n+" 件";
 }
 static string GroupLabel(int id,int n)=>"第 "+id+" 组 · "+n+" 件";
 static void CountRequire(bool ok){if(!ok)throw new InvalidOperationException(Ui.T("QtyUncertain"));}
 object Tag(object node,string field,string create=null){
  dynamic list=doc.Part.Parameters.SubList(node,false);
  if(create!=null){
   dynamic made=list.CreateString(field,create);
   made.Hidden=true;
   CountRequire((string)made.Value==create);return made;
  }
  object found=null;
  for(int i=1,n=list.Count;i<=n;i++){
   dynamic param=list.Item(i);string name=param.Name;
   if(name!=field&&!name.EndsWith("\\"+field,StringComparison.Ordinal))continue;
   CountRequire(found==null);found=param;
  }
  return found;
 }
 Bucket ReadBucket(object node){
  dynamic param=Tag(node,CountTag);
  if(param==null)return null;
  string[] v=((string)param.Value).Split(new[]{'|'},5);
  CountRequire(v.Length==5);
  var b=new Bucket{set=node,tag=param,key=v[0],title=v[4],last=int.Parse(v[3],InvCount),
    volume=double.Parse(v[1],InvCount),area=double.Parse(v[2],InvCount)};
  CountRequire(b.last>=0&&b.key.Length>0&&b.title.Length>0&&b.volume>0&&b.area>0);
  return b;
 }
 static IEnumerable<object> Children(object collection){
  dynamic items=collection;
  for(int i=1,n=items.Count;i<=n;i++)yield return items.Item(i);
 }
 Bucket Matching(object parent,Spec spec){
  Bucket match=null;string key=spec.Key();
  foreach(object node in Children(((dynamic)parent).HybridBodies)){
   Bucket b=ReadBucket(node);
   if(b==null||b.key!=key)continue;
   if(match!=null)throw new Exception(Ui.F("DuplicateSet",spec.Title()));
   match=b;
  }
  return match;
 }
 int GroupId(object group,Bucket bucket){
  dynamic tag=Tag(group,BatchTag);
  CountRequire(tag!=null);
  string[] fields=((string)tag.Value).Split('|');
  CountRequire(fields.Length==2&&fields[0]==bucket.key);
  int id=int.Parse(fields[1],InvCount);CountRequire(id>0);return id;
 }
 void MarkBatch(object group,Bucket bucket){
  var ids=new HashSet<int>();
  foreach(object sibling in Children(((dynamic)bucket.set).HybridBodies))
   if(!Same(sibling,group))CountRequire(ids.Add(GroupId(sibling,bucket)));
  int id=ids.Count==0?1:checked(ids.Max()+1);
  Tag(group,BatchTag,bucket.key+"|"+id);
 }
 static bool CloseMeasure(double v,double reference)=>Math.Abs(v-reference)<=Math.Max(.00001,reference*1e-6);
 int Actual(object node,Bucket b){
  dynamic g=node,p=doc.Part;
  CountRequire(g.HybridBodies.Count==0&&g.Bodies.Count==0&&g.HybridSketches.Count==0);
  var solids=new List<object>();var patterns=new List<object>();var seeds=new List<object>();
  foreach(dynamic item in Children(g.HybridShapes)){
   string type=TypeOf(item);
   if(type=="HybridShapeVolumeExplicit")solids.Add(item);
   else if(type=="CircPattern"||type=="RectPattern")patterns.Add(item);
   else CountRequire(type.StartsWith("HybridShapePoint",StringComparison.Ordinal)||type.StartsWith("HybridShapeLine",StringComparison.Ordinal));
  }
  int total=solids.Count;
  foreach(dynamic item in solids){
   CountRequire(p.IsUpToDate(item)&&!p.IsInactive(item));
   Seed measured=Describe(item);
   CountRequire(CloseMeasure(measured.volume,b.volume)&&CloseMeasure(measured.area,b.area));
  }
  foreach(dynamic pat in patterns){
   object seed=pat.ItemToCopy;
   CountRequire(solids.Any(x=>Same(x,seed))&&!seeds.Any(x=>Same(x,seed))&&p.IsUpToDate(pat)&&!p.IsInactive(pat));
   seeds.Add(seed);
   int max=TypeOf(pat)=="CircPattern"
    ?checked((int)pat.AngularRepartition.InstancesCount.Value*(int)pat.RadialRepartition.InstancesCount.Value)
    :checked((int)pat.FirstDirectionRepartition.InstancesCount.Value*(int)pat.SecondDirectionRepartition.InstancesCount.Value);
   Seed output=Describe(pat);
   // Count the measured surfacic result (seed included), bounded by nominal slots.
   int active=checked((int)Math.Round(output.volume/b.volume));
   CountRequire(active>=1&&active<=max&&CloseMeasure(output.volume,active*b.volume)&&CloseMeasure(output.area,active*b.area));
   total=checked(total+active-1);
  }
  return total;
 }
 sealed class Review {
  internal List<string> issues=new List<string>(),rows=new List<string>();
  internal int specs,items,legacy;
  internal string Text(bool details){
   if(legacy>0)issues.Add(Ui.F("QtyLegacy",legacy));
   if(!details&&issues.Count==0)return null;
   return string.Join("\n",issues.Concat(details?new[]{Ui.F("QtyTotal",specs,items)}.Concat(rows):Enumerable.Empty<string>()));
  }
 }
 void ReviewBucket(Bucket b,string owner,bool write,int expectedChange,Review report){
  dynamic set=b.set,tag=b.tag;
  CountRequire(set.HybridShapes.Count==0&&set.Bodies.Count==0&&set.HybridSketches.Count==0);
  var labels=new List<Tuple<object,string>>();var ids=new HashSet<int>();
  int actual=0;
  foreach(object node in Children(set.HybridBodies)){
   int id=GroupId(node,b);CountRequire(ids.Add(id));
   int n=Actual(node,b);actual=checked(actual+n);
   labels.Add(Tuple.Create(node,GroupLabel(id,n)));
  }
  string label=owner+" · "+b.title;
  int prior=actual-expectedChange;
  if(prior!=b.last)report.issues.Add(Ui.F("QtyDiff",label,b.last,prior,prior-b.last)+
     (expectedChange!=0?" "+Ui.F("QtyNow",actual):""));
  bool changed=set.Name!=b.Label(actual)||labels.Any(t=>((dynamic)t.Item1).Name!=t.Item2);
  if(!write&&changed&&prior==b.last)report.issues.Add(Ui.F("QtyName",label));
  if(write){
   CheckDoc();
   foreach(var pair in labels){
    dynamic group=pair.Item1;
    if(group.Name!=pair.Item2)group.Name=pair.Item2;
   }
   if(set.Name!=b.Label(actual))set.Name=b.Label(actual);
   if(actual!=b.last)tag.Value=b.Record(actual);
   CountRequire((string)tag.Value==b.Record(actual)&&(string)set.Name==b.Label(actual)&&labels.All(t=>((dynamic)t.Item1).Name==t.Item2));
  }
  report.specs++;report.items+=actual;
  report.rows.Add(label+" × "+actual);
 }
 // A successful placement must never be retried merely because a count
 // could not be measured. Report the discrepancy separately from CAD errors.
 internal string AuditCounts(bool write,object scope=null,int expectedChange=0){
  if(kind!="PartDocument")return null;
  var result=new Review();
  try{
   CheckDoc();
   dynamic root=FindSet(doc.Part.HybridBodies,"走马标准件");
   if(root!=null)foreach(dynamic parent in Children(root.HybridBodies)){
    string owner=parent.Name;
    var buckets=new List<Bucket>();
    foreach(dynamic node in Children(parent.HybridBodies)){
     try{
      Bucket b=ReadBucket(node);
      if(b==null){if(scope==null)result.legacy++;continue;}
      buckets.Add(b);
     }catch{result.issues.Add(owner+" · "+node.Name+" · "+Ui.T("QtyUncertain"));}
    }
    foreach(Bucket b in buckets){
     try{
      if(scope!=null&&!Same(scope,b.set)&&!Children((object)((dynamic)b.set).HybridBodies).Any(x=>Same(x,scope)))continue;
      CountRequire(buckets.Count(x=>x.key==b.key)==1);
      ReviewBucket(b,owner,write,expectedChange,result);
     }catch{
      result.issues.Add(owner+" · "+b.title+" · "+Ui.T("QtyUncertain"));
     }
    }
   }
  }catch{result.issues.Add(Ui.T("QtyUncertain"));}
  if(scope!=null&&result.specs==0&&result.issues.Count==0)result.legacy++;
  return result.Text(scope==null&&write);
 }
 void SyncCount(object scope,int delta){countNotice=AuditCounts(true,scope,delta);}
}
partial class Host {
 internal string CountReview(bool write)=>cat?.AuditCounts(write);
 internal string TakeCountNotice(){if(cat==null)return null;var s=cat.countNotice;cat.countNotice=null;return s;}
}
partial class Quick {
 void CountMessage(string message){
  Show("QtyNotice",Grouped&&!string.IsNullOrEmpty(message));
  Say("QtyText",message??"");
  C<ScrollViewer>("QtyScroll").ScrollToTop();
 }
 void InitCount(){
  On("QtyHide",()=>CountMessage(null));
  On("QtyCheck",()=>{
   if(!Grouped||!(host is Host live))return;
   VerifyTarget();
   CountMessage(Work(Ui.T("WorkingCheck"),()=>live.CountReview(true)));
  });
 }
}

