using System;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Shapes;

partial class Quick {
 public readonly Window window=Desk.Load("Panel");
 readonly Store db;
 bool sw;
 string expected;
 bool coords;
 int qty;
 double pitch,x,y,z;
 readonly Preview preview;
 IPanelHost host;
 #if CHECKS
 internal IPanelHost TestHost;
 internal Func<string,bool> TestConfirm;
 #endif
 IPanelHost CreateHost(){
  #if CHECKS
  if(TestHost!=null)return TestHost;
  #endif
  return new Host(db,sw);
 }
 bool Approve(string title){
  #if CHECKS
  if(TestConfirm!=null)return TestConfirm(title);
  #endif
  return MessageBox.Show(window,title+"\n\n请核对位置。写入后由你保存文档。","走马  ·  确认",MessageBoxButton.OKCancel,MessageBoxImage.Question)==MessageBoxResult.OK;
 }
 bool changing,busy,ring,linear;
 Layout layout;
 Datum3[] selected=new Datum3[3];
 Spec spec,baseline;
 Datum3 hole,face,axis;
 Seed seed;
 Frame pose;
 int total;
 T C<T>(string id) where T:class=>window.FindName(id) as T;
 ComboBox Box(string id)=>C<ComboBox>(id);
 TextBox Input(string id)=>C<TextBox>(id);
 Button B(string id)=>C<Button>(id);
 void Say(string id,string value){
  var t=C<TextBlock>(id);t.Text=value;t.ToolTip=value;
 }
 void Hint(string value,bool error=false){
  Say("Hint",value);C<TextBlock>("Hint").Foreground=Ink(error?"#AB4718":"#30536B");
 }
 void Show(string id,bool yes)=>C<FrameworkElement>(id).Visibility=yes?Visibility.Visible:Visibility.Collapsed;
 static Brush Ink(string value)=>(Brush)new BrushConverter().ConvertFromString(value);
 void On(string id,Action action)=>B(id).Click+=(s,e)=>{
  if(busy||!B(id).IsEnabled)return;
  try{busy=true;action();}catch(Exception ex){Hint(ex.Message,true);}
  finally{busy=false;window.IsEnabled=true;}
 };
 public Quick(Store data,bool sw,string expected=null){
  db=data;this.sw=sw;this.expected=expected;
  var bounds=SystemParameters.WorkArea;
  window.Left=Math.Max(bounds.Left,bounds.Right-window.Width-42);window.Top=bounds.Top+Math.Max(5,(bounds.Height-760)/2);
  window.MaxHeight=bounds.Bottom-window.Top-6;
  window.Closing+=(s,e)=>e.Cancel=busy;
  preview=new Preview(C<Viewport3D>("Tiny"));
  InitPicker();
  foreach(var name in new[]{"Offset","Total","N1","N2","Pitch1","Pitch2","Qty","Pitch","X","Y","Z"})Input(name).TextChanged+=(a,b)=>Refresh();
  C<CheckBox>("Flip").Click+=(a,b)=>Refresh();
  foreach(string key in new[]{"Two","Back1","Back2"})C<CheckBox>(key).Click+=(a,b)=>Refresh();
  foreach(var i in new[]{1,2}){
    Box("Dir"+i).SelectionChanged+=(a,b)=>Refresh();
    On("Read"+i,()=>ReadDir(i));
  }
  On("CoordTab",()=>Mode(false,false,true));
  On("LineTab",()=>Mode(true,true));
  On("PlaceTab",()=>Mode(false));On("RingTab",()=>Mode(true));
  On("Clear",Reset);B("Close").Click+=(s,e)=>window.Close();
  foreach(string id in new[]{"Hole","Face","Axis","Seed"})On(id,()=>Pick(id));
  On("Apply",Apply);
  Reset();Mode(false);
 }
 void ForgetTarget(){
  host=null;hole=face=axis=null;seed=null;selected=new Datum3[3];Say("Doc",sw||string.IsNullOrWhiteSpace(expected)?"读取或插入时连接当前文档":expected);
  if(!sw&&V5.session!=null){
   dynamic session=V5.Connect();
   try{
    int count=session.Documents.Count;
    Say("Doc",count==0?"已连接此窗口  ·  请打开文档":"已连接  ·  "+session.ActiveDocument.Name);
   }catch{Say("Doc","读取时核对当前窗口");}
  }
  B("Connect").Content="连接文档";
 }
 void Reset(){
  ForgetTarget();
  Input("Offset").Text="0";C<CheckBox>("Flip").IsChecked=false;Refresh();
 }
 public void Mode(bool circle,bool lines=false,bool coordinates=false){
  ring=circle;linear=lines;coords=coordinates;
  Show("HoleSection",!coords);Show("CoordSection",coords);
  C<ScrollViewer>("Body").ScrollToTop();
  Show("PlaceSection",!ring);Show("RingSection",ring);Show("Linear",linear);Show("Circular",!linear);
  foreach(string id in new[]{"PlaceTab","CoordTab","RingTab","LineTab"}){
   bool active=id==(coords?"CoordTab":!ring?"PlaceTab":linear?"LineTab":"RingTab");
   B(id).Background=Ink(active?"#1D415C":"#E6ECF2");B(id).Foreground=active?Brushes.White:Ink("#1C3A53");
  }
  B("Apply").Content=ring?(linear?"生成直线阵列":"生成圆周阵列"):"插入零件";Refresh();
 }
 void ConnectHost(){
   CheckSession();
   if(host==null){
    IPanelHost h;
    try{h=CreateHost();h.Target();}
    catch(System.Runtime.InteropServices.COMException ex){throw new Exception("请确认 "+(sw?"SOLIDWORKS":"CATIA")+" 已打开目标模型，并处理软件中的弹窗。"+ex.Message);}
    if(!sw&&!string.IsNullOrEmpty(expected)&&h.title!=expected)throw new Exception("活动文档与宏来源不同，请在目标文档重开面板。");
    host=h;Say("Doc",h.title);B("Connect").Content="重新连接";
   }
   host.Verify();
 }
 void ReadDir(int i){
  selected[i]=null;Box("Dir"+i).SelectedIndex=3;
  try{ConnectHost();selected[i]=host.Read(false);}finally{Refresh();}
 }
 void Pick(string id){
  switch(id){
   case "Hole":hole=null;break;case "Face":face=null;break;
   case "Seed":seed=null;break;case "Axis":axis=null;break;
  }
  try{
   ConnectHost();
   switch(id){
    case "Hole":hole=host.Read(false);break;case "Face":face=host.Read(true);break;
    case "Seed":seed=host.ReadSeed();break;case "Axis":axis=host.Read(false);break;
   }
  }finally{Refresh();}
 }
 void Draw(int n){
  var dial=C<Canvas>("Dial");dial.Children.Clear();
  void Dot(double x,double y,double d,string fill,string stroke){
   var el=new Ellipse{Width=d,Height=d,Fill=Ink(fill),Stroke=Ink(stroke),StrokeThickness=1};
   Canvas.SetLeft(el,x+67-d*.5);Canvas.SetTop(el,y+67-d*.5);dial.Children.Add(el);
  }
  Dot(0,0,126,"#F1F6F9","#C3D1DD");Dot(0,0,94,"#F1F6F9","#B9CDDA");Dot(0,0,40,"#FFFFFF","#A9BCCA");
  for(int i=0;i<n;i++){
   double a=i*Math.PI*2/n;
   Dot(Math.Sin(a)*47,-Math.Cos(a)*47,i==0?16:Math.Min(14,242.0/n),i==0?"#FFAE44":"#007E72","#FFFFFF");
  }
 }
 static double Num(string text){
  if(!double.TryParse(text,NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out double v)||!(Math.Abs(v)<=100000))throw new Exception("请输入有效毫米数，小数点用 .");
  return v;
 }
 void Refresh(){
  if(changing)return;
  B("Apply").IsEnabled=B("Generate").IsEnabled=B("Copy").IsEnabled=false;
  Input("Pitch").IsEnabled=Input("Qty").Text.Trim()!="1";
  B("Hole").IsEnabled=B("Face").IsEnabled=family!=null;
  Say("HoleText",hole?.Text??"圆柱面、圆边或轴线");Say("FaceText",face?.Text??"平面或基准面");
  Say("SeedText",seed?.name??(sw?"顶层实例、实体或实体上的面":"顶层实例或树中的显式体积"));Say("AxisText",axis?.Text??"法兰中心孔或轴线");
  try{
   if(ring){
    layout=null;
    if(linear){
     GridPlan();
     if(seed==null){Hint(sw?"请选择已装实例、实体或实体面，再点读取原件。":"请选择已装实例或几何集内的显式体积，再点读取原件。");return;}
     layout.Plan(seed.frame,new Frame[0]);
     Hint("数量包含原件。已占位置在确认时扣除。");
    }else{
    if(!int.TryParse(Input("Total").Text,out total)||total<2||total>100){Draw(0);Say("Step","");throw new Exception("整圈总数为 2–100 的整数。");}
    Draw(total);Say("Step",$"等分角 {360d/total:0.###}°\n最多新增 {total-1} 件");
    if(seed==null||axis==null){Hint(seed==null?"请选实例或零件内的原件，再点「读取原件」。":"选择旋转中心的圆柱面、圆边或轴线。");return;}
    layout=new Layout(axis,total);layout.Plan(seed.frame,new Frame[0]);
    Hint($"半径 {seed.frame.Radius(axis):0.###} mm  ·  "+(host.assembly?"按原件坐标原点计算。":"按原件体积中心计算。"));
    }
   }else{
    ReadPart();
    if(coords){
     if(!int.TryParse(Input("Qty").Text,out qty)||qty<1||qty>100)throw new Exception("数量为 1–100 的整数。");
     Weight(qty);
     pitch=qty==1?0:Num(Input("Pitch").Text);
     if(qty>1&&pitch<=0)throw new Exception("多个实例需要正间距，上限 100000 mm。");
     x=Num(Input("X").Text);y=Num(Input("Y").Text);z=Num(Input("Z").Text);
     string notice=qty>1&&pitch<spec.layers.Max(t=>Math.Max(t.width,t.top))?"\n间距小于零件宽度，可能重叠。":"";
     Hint($"首件 ({x}, {y}, {z}) mm   ·   共 {qty} 件"+(qty>1?"   ·   +X 间距 "+pitch+" mm":"")+notice,notice!="");
     placement=C<TextBlock>("Hint").Text;B("Apply").IsEnabled=true;return;
    }
    double off=Num(Input("Offset").Text);
    if(hole==null||face==null){Hint(hole==null?"请选择安装孔，再点「读取孔轴」。":"选择与孔轴垂直的安装平面，点「读取安装面」。");return;}
    if(spec.code.StartsWith("GB70P1WS"))off-=spec.layers.FirstOrDefault(t=>t.label=="平垫")?.z??0;
    pose=Frame.Seat(hole,face,C<CheckBox>("Flip").IsChecked==true,off);
    Hint("原点 "+Frame.Fmt(pose.p)+" mm\n零件 +Z "+Frame.Fmt(pose.z)+(spec.layers.First().label=="螺杆"?"   ·   螺杆沿 −Z":""));
   }
   placement=C<TextBlock>("Hint").Text;B("Apply").IsEnabled=true;
  }catch(Exception e){Hint(e.Message,true);}
 }
 string Record(string dest){
  #if CHECKS
  if(TestHost!=null)return "";
  #endif
  return dest==null?"":db.RecordResult(spec,sw,dest);
 }
 string placement;
 void Apply(){
  ConnectHost();
  string dest=ring?null:host.Destination(spec);
  string title=(sw?"SOLIDWORKS":"CATIA V5")+"  ·  "+host.full+"\n";int count=0;
  if(ring){
   count=host.Count(seed,layout);
   if(count==0){Hint("阵列位置均已占用，未新增。");return;}
   title+=seed.name+"\n"+layout.Detail+$"\n合计 {layout.total} 件（含原件），本次新增 {count} 件。\n"+(host.assembly?"生成独立实例，共用原零件引用。":(sw?"生成无链接独立实体。":"新建几何集并生成无链接显式体积。")+"\n按体积、表面积与体积中心跳过已有位置。");
  }else{
   title+=spec.Title()+"\n"+placement+"\n"+(host.assembly?"插入根装配，按以下路径引用零件，并登记到分类库。\n"+dest:sw?"插入无链接实体。":"插入无链接显式体积，将使用剪贴板。");
   if(!coords&&hole.dia>0&&spec.layers.First().label=="螺杆"&&hole.dia<spec.layers.First().width)title+="\n注意，孔径小于螺杆公称直径。";
  }
  if(!Approve(title))return;
  CheckSession();host.Verify();window.IsEnabled=false;
  if(ring){
   if(host.Count(seed,layout)!=count)throw new Exception("模型已变化，请重新确认。");
   int added=host.Pattern(seed,layout);Hint("已新增 "+added+" 件。检查模型后请保存。");
  }else{
   if(coords){
    host.Insert(spec,qty,pitch,x,y,z,dest);
    Hint("已插入 "+qty+" 件到 "+host.title+"。请检查并保存。"+Record(dest));return;
   }
   host.Place(spec,pose,dest);hole=null;Refresh();Hint("已插入 1 件，安装面已保留。请检查方向并保存。"+Record(dest));
  }
 }
}
