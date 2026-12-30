using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

class Layer {
 public string shape {get;set;}="round";
 public double width {get;set;}
 public double depth {get;set;}
 public double height {get;set;}
 public double hole {get;set;}
 public string bore {get;set;}="round";
 public string label {get;set;}="截面";
 public double top {get;set;}
 public double cut {get;set;}
 public double x {get;set;}
 public double y {get;set;}
 public double z {get;set;}
 public bool Check() {
  Func<double,bool> dim=d=>d>=.05 && d<=12000;
  return new[]{"round","rect","hex","slot","profile"}.Contains(shape)&&dim(width)&&dim(height)
   &&(shape!="rect"&&shape!="slot"&&shape!="profile"||dim(depth))&&(shape!="slot"||depth>width)
   &&(shape!="profile"||width>=20&&depth>=width&&depth<=width*2)
   &&(top==0||shape=="round"&&dim(top)&&top>width)
   &&(hole==0||dim(hole)&&hole<Math.Min(top>0?top:width,depth>0?depth:width))
   &&new[]{"round","hex","star"}.Contains(bore)&&cut>=0&&cut<=12000
   &&Math.Abs(x)<=15000 && Math.Abs(y)<=15000 && Math.Abs(z)<=15000 && Spec.TextOK(label,48);
 }
 public static List<Point> Ring(string type,double w,double d=0) {
   var pts=new List<Point>();double a=w/2,b=d/2;
   void P(double x,double y)=>pts.Add(new Point(x,y));
   if(type=="rect"){P(a,b);P(-a,b);P(-a,-b);P(a,-b);}
   else if(type=="slot"){
     for(int sign=1;sign>=-1;sign-=2)for(int i=0;i<=24;i++){
       double ang=i*Math.PI/24;P(sign*a*Math.Cos(ang),sign*(b-a+a*Math.Sin(ang)));
     }
   } else if(type=="profile"){
     // A continuous perimeter, including the undercuts of the T grooves.
     for(int j=0;j<4;j++){
       double half=j%2==0?a:b,off=j%2==0?b:a;
       void Q(double u,double v){switch(j){case 0:P(u,-off+v);break;case 1:P(off-v,u);break;case 2:P(-u,off-v);break;default:P(-off+v,-u);break;}}
       Q(-half,0);int n=(int)Math.Round(half/a); double r=w==20?3:w==30?4:5;
       for(int i=0;i<n;i++){
         double u=-half+(2*i+1)*half/n,t=.085*w,h=.26*w,m=.22*w;
         Q(u-r,0);Q(u-r,t);Q(u-m,t);Q(u-m,h*.65);Q(u-r,h);Q(u+r,h);
         Q(u+m,h*.65);Q(u+m,t);Q(u+r,t);Q(u+r,0);
       }
     }
   } else {
     int n=type=="hex"?6:type=="star"?36:80;
     for(int i=0;i<n;i++){
       double ang=i*2*Math.PI/n;
       double r=type=="hex"?w/Math.Sqrt(3):type=="star"?a*(.84+.16*Math.Cos(6*ang)):a;
       P(r*Math.Cos(ang),r*Math.Sin(ang));
     }
   }
   return pts;
 }
}
partial class Spec {
 public string code {get;set;}
 public string name {get;set;}
 public string standard {get;set;}
 public string source {get;set;}
 public string author {get;set;}
 public bool sw {get;set;}
 public string asset {get;set;}
 public List<Layer> layers {get;set;}=new List<Layer>();
 public static bool TextOK(string s,int n)=>!string.IsNullOrWhiteSpace(s)&&s.Length<=n&&!s.Any(char.IsControl);
 public void Validate() {
  VerifyMaterial();
  if(!TextOK(name,80)||!Regex.IsMatch(code??"",@"\A[A-Z][A-Z0-9]{1,43}\z")||!TextOK(source,200)||!TextOK(standard,60)
    ||author!=null&&!TextOK(author,80)||asset!=null&&!Regex.IsMatch(asset,@"\A[A-F0-9]{64}\z")
    ||layers==null||layers.Count<1||layers.Count>48||layers.Any(t=>t==null||!t.Check()))
    throw new InvalidDataException(Ui.T("InvalidItemOrDimensionsUseA"));
 }
 public string Key(){Defaults();return code+"R"+Store.Hash(Encoding.UTF8.GetBytes(Store.Json(new{code,name,standard,asset,layers,material,density,grams,format=3}))).Substring(0,10);}
 public string FileName()=>Key()+".CATPart";
 public string Title(){Defaults();return name+"  "+standard+"  "+material;}
 public Spec Clone()=>Store.Parse<Spec>(Store.Json(this));
}
class Family {
 public string id,label,gb,group,note;
 public string[] sizes;
 public double length;
 public Spec own;
 public string Identity=>own?.Key()??id;
 public string Anchor=>id=="CYL"||id=="SET"?Ui.T("OriginAtTheCenterUnderThe"):id=="TX"||id=="CSK"?Ui.T("OriginAtTheTopCenterOf"):own!=null?Ui.T("UsesTheOriginalPartCoordinateSystem"):id=="KEY"?Ui.T("OriginAtTheBottomCenterLength"):Ui.T("OriginAtTheBottomCenterExtrusion");
 public Family(string i,string n,string s,string g,string opts,double l=0,string desc=null) {
  id=i;label=n;gb=s;group=g;sizes=opts.Split(' ');length=l;note=desc??"参考公称尺寸 · 省略螺纹与倒角";
 }
 public Family(Spec item):this("USER",item.name,item.standard,"我的库",item.code,0,item.source){own=item;}
 static string F(double n)=>n.ToString("0.###",CultureInfo.InvariantCulture);
 static string D(double n)=>F(n).Replace(".","P");
 static double[] Parse(string line)=>line.Split('×').Select(n=>double.Parse(n,CultureInfo.InvariantCulture)).ToArray();
 public int DefaultSize=>(id=="CYL"||id=="SET")?Array.IndexOf(sizes,"M6"):Math.Min(3,sizes.Length-1);
 const string cylinder="M2 M2.5 "+bolts;
 const string bolts="M3 M4 M5 M6 M8 M10";
 public static List<Family> All()=>new List<Family>{
  new Family("CYL","内六角圆柱头螺钉","GB/T 70.1-2008","紧固件",cylinder,20),
  new Family("SET","圆柱头螺钉 · 平弹垫","GB/T 70.1-2008 组合","紧固件",cylinder,25,"含平垫与弹垫 · 弹垫按压平环简化，组合件按一个料号"),
  new Family("CSK","内六角沉头螺钉","GB/T 70.3-2023","紧固件",bolts,20,"长度含头部 · 90° 锥面，省略圆角及螺纹"),
  new Family("TX","内梅花沉头螺钉","GB/T 2673.1-2025","紧固件",bolts,20,"内六角花形 · 长度含头部，槽形近似"),
  new Family("NUT","1 型六角螺母","GB/T 6170-2015","紧固件",bolts,0,"按公称直径留孔 · 无螺纹、倒角"),
  new Family("PIN","圆柱销","GB/T 119.1-2000","传动与定位","3 4 5 6 8 10 12 16",30,"不淬硬钢或奥氏体不锈钢系列 · 未指定公差"),
  new Family("KEY","普通平键 · A 型","GB/T 1096-2003","传动与定位","3×3 4×4 5×5 6×6 8×7 10×8 12×8 14×9 16×10",40,"两端圆头 · 宽 × 高，长度沿 Y 轴"),
  new Family("BRG","深沟球轴承","GB/T 276-2013","传动与定位","6000 6001 6002 6003 6004 6200 6201 6202 6203 6204 6205 6206 6207 6208",0,"内径 × 外径 × 宽 · 滚道与滚珠按密封外形简化"),
  new Family("SEAL","旋转轴唇形密封圈","轴封 · 参考系列","传动与定位","12×22×7 15×25×7 20×35×7 25×40×7 30×47×7 35×52×7 40×62×8",0,"轴径 × 外径 × 宽 · 仅外形，唇口按公称轴径"),
  new Family("CLP","轴用夹紧环","卡箍 · 参考系列","传动与定位","8×18×8 10×24×10 12×28×10 16×32×12 20×40×12 25×45×14 30×55×15",0,"轴径 × 外径 × 宽 · 轴用卡箍占位，不含锁紧结构"),
  new Family("AL","工业铝型材","T 槽 · 参考截面","铝型材","20×20 20×40 30×30 30×60 40×40 40×80 45×45 45×90",500,"截面用于布置 · 槽形和芯孔为示意，采购前按厂家截面复核")
 };
 public Spec Make(int i,double L){
  if(own!=null)return own.Clone();
  if(i<0||i>=sizes.Length)throw new Exception(Ui.T("SelectASize"));
  if(length>0&&(!(L>=1&&L<=(id=="AL"?12000:1000))||Math.Abs(L-Math.Round(L,3))>1e-7))throw new Exception(Ui.T("LengthMustBe1")+(id=="AL"?"12000":"1000")+Ui.T("MmWithUpToThreeDecimals"));
  string size=sizes[i],mark=size+(length>0?"×"+F(L):"");
  string prefix=new Dictionary<string,string>{{"CYL","GB70P1"},{"SET","GB70P1WS"},{"CSK","GB70P3"},{"TX","GB2673P1"},{"NUT","GB6170"},{"PIN","GB119P1D"},{"KEY","GB1096A"},{"BRG","GB276B"}}.TryGetValue(id,out var k)?k:id;
  var s=new Spec{code=prefix+mark.Replace("×","X").Replace(".","P"),name=label+" "+mark,standard=gb,source=note};
  double z=0;
  void Add(string tag,double w,double h,double hole=0,string form="round",double dep=0,string bore="round",double top=0,double cut=0) {
    s.layers.Add(new Layer{label=tag,width=w,depth=dep,height=h,shape=form,hole=hole,bore=bore,z=z,top=top,cut=cut});z+=h;
  }
  if(size.StartsWith("M")){
   double d=double.Parse(size.Substring(1),CultureInfo.InvariantCulture);
   if(id=="NUT"){Add("六角螺母",new double[]{5.5,7,8,10,13,16}[i],new double[]{2.4,3.2,4.7,5.2,6.8,8.4}[i],d,"hex");}
   else {
    if(L<d)throw new Exception(Ui.T("ScrewLengthMustBeAtLeast"));
    bool tx=id=="TX",cs=id=="CSK"||tx;
    double head=tx?new[]{5.5,8.4,9.3,11.3,15.8,18.3}[i]:cs?new[]{5.81,7.96,10.07,12.16,16.43,20.69}[i]:new[]{3.8,4.5,5.5,7,8,10,13,16}[i];
    double socket=tx?new[]{2.8,3.95,4.5,5.6,7.95,8.95}[i]:cs?new[]{2d,2.5,3,4,5,6}[i]:new[]{1.5,2,2.5,3,4,5,6,8}[i];
    double h=tx?new[]{1.65,2.7,2.7,3.3,4.65,5}[i]:cs ? .62*d : d;
    double t=tx?new[]{.7,1.14,1.12,1.39,2.15,2.41}[i]:cs?new[]{1.1,1.5,1.9,2.2,3,3.6}[i]:new[]{1,1.1,1.3,2,2.5,3,4,5}[i];
    z=-L;Add("螺杆",d,cs?L-h:L);
    if(cs){
     double slope=(head-d)/2;
     Add("沉头锥面",d,slope,top:head);
     Add("头部",head,h-slope);
     var rim=s.layers.Last();rim.hole=socket;rim.bore=tx?"star":"hex";rim.cut=t;
    } else Add("圆柱头",head,h,socket,bore:"hex",cut:t);
    if(id=="SET"){
     double flat=new[]{.3,.5,.5,.8,1,1.6,1.6,2}[i],spring=new[]{.5,.65,.8,1,1.3,1.6,2.1,2.5}[i];
     z=-spring-flat;
     Add("平垫",new double[]{5,6,7,9,10,12,16,20}[i],flat,new[]{2.2,2.7,3.2,4.3,5.3,6.4,8.4,10.5}[i]);
     Add("弹垫",new[]{3.1,3.9,5.5,7.6,9.2,11.8,14.8,18.1}[i],spring,new[]{2.1,2.6,3.1,4.1,5.1,6.1,8.1,10.2}[i]);
    }
   }
  } else if(id=="PIN")Add("销",double.Parse(size),L);
  else if(id=="KEY"){var a=Parse(size);if(L<=a[0])throw new Exception(Ui.T("KeyLengthMustExceedWidth"));Add("平键",a[0],a[1],0,"slot",L);}
  else if(id=="AL"){var a=Parse(size);Add("型材",a[0],L,a[0]*.2,"profile",a[1]);}
  else {
   var a=Parse(id=="BRG"?"10×26×8 12×28×8 15×32×9 17×35×10 20×42×12 10×30×9 12×32×10 15×35×11 17×40×12 20×47×14 25×52×15 30×62×16 35×72×17 40×80×18".Split(' ')[i]:size);
   if(id=="BRG")s.name+="  "+F(a[0])+"×"+F(a[1])+"×"+F(a[2]);
   Add(label,a[1],a[2],a[0]);
  }
  s.Defaults();return s;
 }
}
