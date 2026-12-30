using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
using static System.Math;

partial class Spec {
 public string material {get;set;}
 public double density {get;set;}
 public double grams {get;set;}
 public static readonly Dictionary<string,double> Choices=new Dictionary<string,double>{
  {"碳钢",7.85},{"304 不锈钢",7.9},{"6063 铝合金",2.7},{"轴承钢",7.85},{"丁腈橡胶",1.2}
 };
 public void Defaults(){
  if(material!=null)return;
  if(string.IsNullOrEmpty(code))throw new Exception(Ui.T("EnterAPartCode"));
  material=code.StartsWith("AL")?"6063 铝合金":code.StartsWith("SEAL")?"丁腈橡胶":code.StartsWith("GB276B")?"轴承钢":"碳钢";
  density=Choices[material];
 }
 public void VerifyMaterial(){
  Defaults();
  if(!TextOK(material,32)||!(density>0&&density<=30)||!(grams>=0&&grams<=1e9))throw new Exception(Ui.T("CheckMaterialNameDensityOver0"));
 }
 static double Area(string type,double d,double depth=0){
  if(d<=0)return 0;
  if(type=="round")return PI*d*d/4;
  if(type=="slot")return d*(depth-d)+PI*d*d/4;
  var pts=Layer.Ring(type,d,depth);
  double area=0;
  for(int i=0;i<pts.Count;i++){var a=pts[i];var b=pts[(i+1)%pts.Count];area+=a.X*b.Y-a.Y*b.X;}
  return Abs(area)*.5;
 }
 public double Volume(){
  return layers.Sum(t=>(t.top>0?PI*(t.width*t.width+t.width*t.top+t.top*t.top)/12:Area(t.shape,t.width,t.depth))*t.height-
        Area(t.bore,t.hole)*(t.cut>0?t.cut:t.height));
 }
 public double Weight()=>grams>0?grams:asset!=null?0:Volume()*density/1000;
 public string WeightText(int count){
  if(Weight()<=0)return Ui.T("EnterUnitMassForTheAttachment");
  return (grams>0?Ui.T("Specified"):Ui.T("Est"))+Ui.T("UnitMass")+Weight().ToString("0.###")+" g"+(count>1?Ui.T("Total")+(Weight()*count).ToString("0.###")+" g":"");
 }
 public IEnumerable<KeyValuePair<string,string>> Props(){
  VerifyMaterial();
  yield return new KeyValuePair<string,string>("构件材料",material);
  yield return new KeyValuePair<string,string>("密度_gcm3",density.ToString("0.#####"));
  yield return new KeyValuePair<string,string>("单重_g",Weight().ToString("0.######"));
  yield return new KeyValuePair<string,string>("单重依据",grams>0?"指定值":"简化几何估算");
 }
}
partial class Desk {
 void InitMaterials(){
   var options=Get<ComboBox>("Alloys");Ui.DisplayLabels(options);options.ItemsSource=Spec.Choices.Keys.Concat(new[]{"自定义"}).ToList();
   options.SelectionChanged+=(a,b)=>{
    if(changing)return;
    bool preset=Spec.Choices.TryGetValue(options.SelectedItem as string??"",out double rho);
    changing=true;
    Field("Custom").Visibility=preset?System.Windows.Visibility.Collapsed:System.Windows.Visibility.Visible;
    if(preset){Field("Custom").Text=options.SelectedItem.ToString();Field("Rho").Text=rho.ToString(System.Globalization.CultureInfo.InvariantCulture);}
    Field("FixedMass").Text="";changing=false;Update(false);
   };
   foreach(string id in new[]{"Rho","FixedMass","Custom"})Field(id).TextChanged+=(a,b)=>{if(!changing&&id!="FixedMass")Field("FixedMass").Text="";Update(false);};
 }
 void LoadMaterials(Family f){
   var part=f.own??f.Make(f.DefaultSize,f.length);part.Defaults();
   bool known=Spec.Choices.ContainsKey(part.material);
   Get<ComboBox>("Alloys").SelectedItem=known?part.material:"自定义";
   Field("Custom").Visibility=known?System.Windows.Visibility.Collapsed:System.Windows.Visibility.Visible;
   Field("Custom").Text=part.material;Field("Rho").Text=part.density.ToString(System.Globalization.CultureInfo.InvariantCulture);
   Field("FixedMass").Text=part.grams>0?part.grams.ToString(System.Globalization.CultureInfo.InvariantCulture):"";
 }
 void FillMaterial(Spec s){
   s.material=Field("Custom").Text.Trim();s.density=Number(Field("Rho").Text);
   string value=Field("FixedMass").Text.Trim();s.grams=value==""?0:Number(value);s.VerifyMaterial();
   if(s.asset==null&&!(s.Volume()>0))throw new Exception(Ui.T("InvalidVolumeCheckBoreRecessDepth"));
 }
}

