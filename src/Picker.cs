using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

partial class Quick {
 List<Family> catalog,visible;
 Family family;
 string FileName=>drawn+(sw?".SLDPRT":".CATPart");
 static string F(double value)=>value.ToString(CultureInfo.InvariantCulture);
 static string Normalize(string value)=>(value??"").Replace(" ","").Replace("×","X").Replace("*","X").ToUpperInvariant();
 void InitPicker(){
  Box("Platform").SelectedIndex=sw?1:0;
  Box("Platform").SelectionChanged+=(a,b)=>{
   sw=Box("Platform").SelectedIndex==1;
   if(sw)Solid.MacroPid=0;
   ForgetTarget();ReloadCatalog(true);Observe();
   try{File.WriteAllText(Path.Combine(db.Root,"platform.txt"),sw?"SW":"V5");}
   catch(Exception e){Hint(Ui.T("PlatformPreferenceCouldNotBeSaved")+e.Message,true);}
  };
  Ui.DisplayLabels(Box("Group"));Ui.DisplayLabels(Box("Material"));
  Box("Group").ItemsSource=new[]{"全部","紧固件","传动与定位","铝型材","我的库"};Box("Group").SelectedIndex=0;
  Box("Group").SelectionChanged+=(a,b)=>Filter(false);
  Input("Search").TextChanged+=(a,b)=>Filter(false);
  On("ClearSearch",()=>Input("Search").Clear());
  Box("PartType").SelectionChanged+=(a,b)=>{if(!changing)SelectPart();};
  Box("Option").SelectionChanged+=(a,b)=>Changed();
  Box("Material").SelectionChanged+=(a,b)=>{
   if(changing)return;
   changing=true;
   string name=Box("Material").SelectedItem as string;
   bool custom=name=="自定义";Show("CustomRow",custom);
   if(!custom){
    Input("Custom").Text=name;
    Input("Rho").Text=F(baseline.material==name?baseline.density:Spec.Choices[name]);
   }else Input("Custom").SelectAll();
   changing=false;Changed();
  };
  foreach(var id in new[]{"Len","Rho","Custom"})Input(id).TextChanged+=(a,b)=>Changed();
  Input("FixedMass").TextChanged+=(a,b)=>Refresh();
  void OpenSettings(bool files){
   Desk.Settings(window,db,s=>{UpdateStorage();Hint(s);},files);
   UpdateStorage();
  }
  On("Settings",()=>OpenSettings(false));
  On("AssemblyStorage",()=>OpenSettings(true));
  On("Library",OpenLibrary);On("Generate",Generate);
  On("Copy",async ()=>{var file=FileName;Hint(await CopyText.Try(file)?Ui.T("Copied")+file:Ui.T("CopyBusy"));});
  On("Folder",()=>{Directory.CreateDirectory(db.Parts);Process.Start("explorer.exe","\""+db.Parts+"\"");});
  On("Connect",()=>{ForgetTarget();Refresh();ConnectHost();Refresh();});
  ReloadCatalog(false);
 }
 void ReloadCatalog(bool returning){
  catalog=Family.All();
  catalog.AddRange(db.Items.Where(x=>x.asset==null||x.sw==sw).Select(x=>new Family(x)));
  Filter(returning);
 }
 void Filter(bool returning){
  string group=Box("Group").SelectedItem as string;
  string query=Normalize(Input("Search").Text);
  Show("Prompt",Input("Search").Text.Length==0);Show("ClearSearch",Input("Search").Text.Length>0);
  visible=catalog.Where(f=>(group=="全部"||f.group==group)&&
    (Normalize(Ui.PartInfo(f,f.label)+"|"+Ui.PartInfo(f,f.gb)+"|"+f.label+"|"+f.gb+"|"+f.Identity+"|"+string.Join("|",f.sizes)).Contains(query)||MatchSize(f,query,out _)>=0)).ToList();
  int index=family==null?-1:visible.FindIndex(f=>f.Identity==family.Identity);
  changing=true;
  Box("PartType").ItemsSource=visible.Select(f=>Ui.PartInfo(f,f.label)+(f.own==null?"":"   ·   "+f.Identity)).ToList();
  Box("PartType").SelectedIndex=index>=0||returning||visible.Count==0?index:0;
  Box("PartType").IsEnabled=visible.Count>0;
  changing=false;
  // The manager may add revisions but never changes the active draft or picks a replacement.
  if(index>=0){
   family=visible[index];
   if(!returning)ApplySize();
   Refresh();
  }
  else SelectPart();
 }
 static int MatchSize(Family f,string query,out string length){
  length=null;
  if(f.own!=null||query=="")return -1;
  // Prefer a full cross-section (40×40) to a diameter followed by a length.
  int exact=Array.FindIndex(f.sizes,t=>Normalize(t)==query);
  if(exact>=0||f.length<=0)return exact;
  for(int i=0;i<f.sizes.Length;i++){
   string start=Normalize(f.sizes[i])+"X";
   if(!query.StartsWith(start,StringComparison.Ordinal))continue;
   string tail=query.Substring(start.Length);
   if(!double.TryParse(tail,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out double n)||!(n>=0&&n<=100000))return -1;
   length=tail;return i;
  }
  return -1;
 }
 void ApplySize(){
  int i=MatchSize(family,Normalize(Input("Search").Text),out string length);
  if(i<0)return;
  Box("Option").SelectedIndex=i;
  if(length!=null)Input("Len").Text=length;
 }
 void SelectPart(){
  if(correct!=null)ForgetCorrection();
  int i=Box("PartType").SelectedIndex;
  family=i<0?null:visible[i];
  Show("PartDetails",family!=null);Show("Empty",family==null);
  Say("Empty",visible.Count==0?Ui.T("NoMatchingParts"):Ui.T("ChooseAPartFromTheList"));
  Box("PartType").ToolTip=Box("PartType").SelectedItem;
  if(family==null){Refresh();return;}
  changing=true;
  var f=family;
  Box("Option").ItemsSource=f.sizes;Box("Option").SelectedIndex=f.DefaultSize;
  Show("LenRow",f.length>0);Say("LenLabel",f.id=="CSK"||f.id=="TX"?Ui.T("Overall"):f.id=="AL"?Ui.T("Cut"):Ui.T("Length"));
  Input("Len").Text=F(f.length);ApplySize();
  baseline=f.own?.Clone()??f.Make(f.DefaultSize,f.length);baseline.Defaults();
  Box("Material").ItemsSource=Spec.Choices.Keys.Concat(new[]{"自定义"}).ToList();
  bool custom=!Spec.Choices.ContainsKey(baseline.material);
  Box("Material").SelectedItem=custom?"自定义":baseline.material;Show("CustomRow",custom);
  Input("Custom").Text=baseline.material;Input("Rho").Text=F(baseline.density);
  Input("FixedMass").Text=baseline.grams>0?F(baseline.grams):"";
  changing=false;Refresh();
 }
 void Changed(){
  if(!changing&&correct!=null)ForgetCorrection();
  if(changing)return;
  changing=true;Input("FixedMass").Clear();changing=false;Refresh();
 }
 Family renderedFamily;
 int renderedOption;
 string renderedLength,renderedMaterial,renderedDensity,renderedWeight;
 bool renderedPlatform;
 void ReadPart(){
  int option=Box("Option").SelectedIndex;
  string len=Input("Len").Text,material=Input("Custom").Text,density=Input("Rho").Text,grams=Input("FixedMass").Text;
  if(spec!=null&&family!=null&&family==renderedFamily&&option==renderedOption&&len==renderedLength&&
    material==renderedMaterial&&density==renderedDensity&&grams==renderedWeight&&sw==renderedPlatform){
   B("Generate").IsEnabled=B("Copy").IsEnabled=true;Weight(1);return;
  }
  spec=null;Show("Tiny",false);
  foreach(string id in new[]{"Mass","FileName","PartInfo","Anchor"})Say(id,"");
  if(family==null)throw new Exception(visible.Count>0?Ui.T("SelectAPartType"):(string)Box("Group").SelectedItem=="我的库"&&db.Items.Count==0?Ui.T("MyLibraryIsEmptyAddOr"):Ui.T("TryAnotherCategoryOrQueryOnly"));
  var s=family.Make(Box("Option").SelectedIndex,family.length>0?Num(Input("Len").Text):0);
  s.material=Input("Custom").Text.Trim();s.density=Desk.Number(Input("Rho").Text);
  s.grams=string.IsNullOrWhiteSpace(Input("FixedMass").Text)?0:Desk.Number(Input("FixedMass").Text);
  s.Validate();s.VerifyMaterial();
  if(s.asset==null&&!(s.Volume()>0))throw new Exception(Ui.T("InvalidModelVolumeCheckTheSection"));
  if(s.asset!=null&&s.sw!=sw)throw new Exception(Ui.T("SwitchToTheCADPlatformFor"));
  string key=s.Key();
  if(key!=drawn){preview.Render(s,true);drawn=key;}
  renderedFamily=family;renderedOption=option;renderedLength=len;renderedMaterial=material;
  renderedDensity=density;renderedWeight=grams;renderedPlatform=sw;
  spec=s;Show("Tiny",true);
  Say("SpecRef",s.standard);
  B("MaterialButton").ToolTip=Ui.Material(s.material)+" · "+s.WeightText(1);
  Say("Anchor",family.Anchor);
  Say("PartInfo",Ui.PartName(family,s.name)+"  ·  "+Ui.PartInfo(family,s.source));
  Say("FileName",FileName);B("Generate").IsEnabled=B("Copy").IsEnabled=true;
  Weight(1);
 }
 string drawn;
 void Weight(int count)=>Say("Mass",spec.density+" g/cm³   ·   "+spec.WeightText(count)+(spec.asset==null?"":Ui.T("AttachmentPreview")));
 void OpenLibrary(){
  var manager=new Desk(db,sw);
  window.Hide();
  try{manager.w.ShowDialog();}
  finally{
   window.Show();window.Activate();
   ReloadCatalog(true);
   if(host!=null)try{VerifyTarget();}catch{Hint(Ui.T("DocumentChangedOrUnavailableReadReferences"),true);}
  }
 }
 void Generate(){
  CheckSession();window.IsEnabled=false;
  var generator=Cad(()=>CreateHost());
  string result=Work(Ui.T("WorkingPlace"),()=>generator.Generate(spec));
  Hint(Ui.T("Created")+result+db.RecordResult(spec,sw,result));
 }
 void CheckSession(){
  #if CHECKS
  if(TestHost!=null)return;
  #endif
  if(!sw&&V5.session!=null)return;
  var sessions=Process.GetProcessesByName(sw?"SLDWORKS":"CNEXT");
  try{
   if(sessions.Length>1)throw new Exception(sw?Ui.T("MultipleSOLIDWORKSSessionsDetectedKeepOnly"):Ui.T("MultipleCATIASessionsDetectedRunThe"));
  }finally{foreach(var p in sessions)p.Dispose();}
 }
}
