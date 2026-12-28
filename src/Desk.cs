using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Globalization;
using Microsoft.Win32;
using System.Reflection;

partial class Desk {
 public readonly Window w;
 Store data;
 List<Family> families;
 Family current;
 Spec active;
 Preview preview;
 bool changing,sw;
 string DisplayName(Spec s)=>(s.asset!=null?s.sw:sw)?s.Key()+".SLDPRT":s.FileName();
 string filter="全部",cli;
 T Get<T>(string id) where T:class=>w.FindName(id) as T;
 TextBlock Text(string name)=>Get<TextBlock>(name);
 TextBox Field(string name)=>Get<TextBox>(name);
 Button Btn(string name)=>Get<Button>(name);
 ListBox List=>Get<ListBox>("Catalog");
 ComboBox Size=>Get<ComboBox>("Size");
 static Brush Ink(string v)=>(Brush)new BrushConverter().ConvertFromString(v);
 static void Alert(Exception e){MessageBox.Show(e.Message,"走马",MessageBoxButton.OK,MessageBoxImage.Warning);}
 bool Confirm(string message)=>MessageBox.Show(w,message,"走马  ·  请核对",MessageBoxButton.OKCancel,MessageBoxImage.Question)==MessageBoxResult.OK;
 static void Safe(Action action){try{action();}catch(Exception ex){Alert(ex);}}
 void On(string id,Action action)=>Btn(id).Click+=(a,b)=>Safe(action);
 void Status(string msg){Text("Status").Text=msg;Text("Status").ToolTip=msg;}
 public static Window Load(string name){
  string Read(string key){
    using(var st=Assembly.GetExecutingAssembly().GetManifestResourceStream(key+".xaml"))
    using(var reader=new StreamReader(st))return reader.ReadToEnd();
  }
  return (Window)XamlReader.Parse(Read(name).Replace("<!--THEME-->","<Window.Resources>"+Read("Theme")+"</Window.Resources>"));
 }
 public Desk(Store db,bool platform=false){
   data=db;sw=platform;w=Load("Main");w.MaxHeight=SystemParameters.WorkArea.Height;w.MaxWidth=SystemParameters.WorkArea.Width;
   preview=new Preview(Get<Viewport3D>("Model"));
   Text("Account").Text="标准件、铝型材与我的库";Text("Account").ToolTip=Store.User;
   On("Return",w.Close);
   w.PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape){e.Handled=true;w.Close();}};
   On("Iso",()=>preview.Reset());On("Front",()=>preview.Reset(true));
   On("Copy",()=>{Clipboard.SetText(DisplayName(active));Status("已复制文件名");});
   On("Save",()=>{data.Save(active);ReloadMine();Status("已加入我的库，可导出给团队");});
   On("Import",Import);On("Export",Export);
   On("New",()=>Editor(null,false));On("Edit",()=>Editor(active,false));On("Assistant",()=>Editor(active,true));
   Field("Search").TextChanged+=(s,e)=>{Text("Placeholder").Visibility=Field("Search").Text.Length==0?Visibility.Visible:Visibility.Hidden;if(!changing)RefreshList();};
   List.SelectionChanged+=(s,e)=>{if(List.SelectedItem is ListBoxItem it)SelectFamily((Family)it.Tag);};
   InitMaterials();
   Size.SelectionChanged+=(s,e)=>{if(!changing)Field("FixedMass").Text="";Update(false);};
   Field("Length").TextChanged+=(s,e)=>{if(!changing)Field("FixedMass").Text="";Update(false);};
   foreach(string group in new[]{"全部","紧固件","传动与定位","铝型材","我的库"}){
    var b=new Button{Content=group,Padding=new Thickness(9,5,9,5),Margin=new Thickness(0,0,5,5),FontSize=12};
    b.Click+=(s,e)=>{filter=group;RefreshList();};Get<WrapPanel>("Filters").Children.Add(b);
   }
   RefreshList();
 }
 void ReloadMine(){changing=true;Field("Search").Text="";changing=false;filter="我的库";RefreshList();}
 void RefreshList(){
   foreach(Button b in Get<WrapPanel>("Filters").Children){
    bool chosen=(string)b.Content==filter;b.Background=Ink(chosen?"#17364A":"#EEF3F7");b.Foreground=chosen?Brushes.White:Ink("#39546B");
   }
   families=Family.All();families.AddRange(data.Items.Select(s=>new Family(s)));
   string query=Field("Search").Text.Trim();List.Items.Clear();
   foreach(var f in families.Where(f=>(filter=="全部"||filter==f.group)&&
      (f.label+f.gb+f.id+string.Join(" ",f.sizes)).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0)){
     var row=new DockPanel();
     var thumb=new Viewport3D{Width=36,Height=38,Margin=new Thickness(0,0,9,0),IsHitTestVisible=false};
     if(f.own==null){
       var tiny=new Preview(thumb);tiny.Render(f.Make(3,f.id=="AL"?60:f.length),true);
       row.Children.Add(thumb);
     }else row.Children.Add(new TextBlock{Text=f.own.asset==null?"◇":"▣",FontSize=23,Width=45,VerticalAlignment=VerticalAlignment.Center,Foreground=Ink("#007E72")});
     var info=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
     info.Children.Add(new TextBlock{Text=f.label,FontWeight=FontWeights.Medium,TextTrimming=TextTrimming.CharacterEllipsis});
     info.Children.Add(new TextBlock{Text=f.own==null?f.gb:f.own.Key(),FontSize=11,Margin=new Thickness(0,3,0,0),Foreground=Ink("#607789"),TextTrimming=TextTrimming.CharacterEllipsis});
     row.Children.Add(info);
     List.Items.Add(new ListBoxItem{Content=row,Tag=f,ToolTip=f.label+"\n"+f.gb});
   }
   Get<ScrollViewer>("Properties").Visibility=List.Items.Count>0?Visibility.Visible:Visibility.Collapsed;
   Text("Count").Text=List.Items.Count+" 项   /   我的库 "+data.Items.Count;
   if(List.Items.Count>0){List.SelectedIndex=0;List.ScrollIntoView(List.SelectedItem);}
   else{current=null;Text("Title").Text="没有匹配的零件";Text("Category").Text=filter;Text("Std").Text="选择其他分类，或点「新增」创建条目。";Update(true);}
 }
 void SelectFamily(Family f){
   changing=true;current=f;LoadMaterials(f);Size.ItemsSource=f.sizes;Size.SelectedIndex=Math.Min(3,f.sizes.Length-1);
   Field("Length").Text=f.length.ToString();Get<StackPanel>("LengthGroup").Visibility=f.length>0?Visibility.Visible:Visibility.Collapsed;
   Btn("Edit").Visibility=f.own!=null?Visibility.Visible:Visibility.Collapsed;
   Text("SizeLabel").Text=f.own!=null?"库件代号":f.id=="AL"?"截面  W × H":f.id=="BRG"?"轴承代号":f.id=="KEY"?"宽 × 高":f.id=="SEAL"||f.id=="CLP"?"内径 × 外径 × 宽":"公称直径";
   Text("LengthLabel").Text=f.id=="AL"?"下料长度":f.id=="CSK"||f.id=="TX"?"总长（含头部）":"公称长度";
   var choices=Get<System.Windows.Controls.Primitives.UniformGrid>("Shortcuts");choices.Children.Clear();
   foreach(var n in (f.id=="AL"?new[]{200,500,800,1000}:new[]{10,16,20,25,30,40})){
    var b=new Button{Content=n.ToString(),Margin=new Thickness(1,0,1,0),Padding=new Thickness(2,5,2,5),FontSize=12};
    b.Click+=(st,e)=>Field("Length").Text=n.ToString();choices.Children.Add(b);
   }
   Text("Anchor").Text=f.Anchor;
   changing=false;Update(true);
 }
 public static double Number(string value){if(!double.TryParse(value,NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out double n)||double.IsNaN(n)||double.IsInfinity(n))throw new Exception("请填写有效数字，小数点用 .");return n;}
 void Update(bool reset){
   if(changing)return;
   bool valid=false;active=null;Text("Weight").Text=Text("AlloyHint").Text=Text("Problem").Text="";
   try{
    if(current==null){Btn("Edit").Visibility=Visibility.Collapsed;Text("Note").Text=Text("Summary").Text=Text("Filename").Text="";return;}
    active=current.Make(Size.SelectedIndex,current.length>0?Number(Field("Length").Text):0);FillMaterial(active);active.Validate();
    Text("Category").Text=current.group+"    /    "+(active.asset!=null?"外采件 · 示意预览":"三维预览");
    Text("Title").Text=active.name;Text("Std").Text=active.standard;
    Text("Filename").Text=DisplayName(active);
    var layer=active.layers.First();
    Text("Summary").Text=current.id=="CYL"||current.id=="SET"||current.id=="TX"||current.id=="CSK"?
      "杆径 Ø"+layer.width+"    头径 Ø"+active.layers[active.layers.FindIndex(t=>t.cut>0)].width+"    槽宽 "+active.layers.First(t=>t.cut>0).hole+" mm":
      layer.label+"    "+(layer.shape=="round"?"Ø":"")+layer.width+(layer.depth>0?" × "+layer.depth:"")+" × "+layer.height+" mm"+(layer.hole>0?"    孔 Ø"+layer.hole:"");
    Text("Note").Text=active.source+(active.asset!=null?" · 仅预览登记尺寸，附有原生文件":"")+(active.author==null?"":" · "+active.author);
    preview.Render(active,reset);
    Text("Weight").Text=active.WeightText(1);Text("AlloyHint").Text=active.material+"   "+active.density+" g/cm³";
    valid=true;
   }catch(Exception ex){active=null;Text("Problem").Text=ex.Message;}
   finally{
    Btn("Copy").IsEnabled=valid;
    Btn("Save").IsEnabled=valid&&(current.own==null||current.own.Key()!=active.Key());Btn("Edit").IsEnabled=valid;
    Get<Viewport3D>("Model").Visibility=active==null?Visibility.Hidden:Visibility.Visible;
    if(active==null){Text("Summary").Text=Text("Filename").Text=Text("Note").Text="";if(current!=null)Text("Title").Text=current.label;}
   }
 }
 void Import(){
  var dlg=new OpenFileDialog{Filter="构件库包|*.v5lib"};
  if(dlg.ShowDialog(w)!=true)return;
  int added=data.Import(dlg.FileName,Confirm);if(added>0)ReloadMine();Status("已合并 "+added+" 个条目，原有版本保持不变。");
 }
 void Export(){
   if(data.Items.Count==0)throw new Exception("我的库为空。请先保存规格或新增外采件。");
   var dlg=new SaveFileDialog{Filter="构件库包|*.v5lib",FileName="ZoumaLibrary"+DateTime.Now.ToString("yyyyMMddHHmm"),OverwritePrompt=true};
   if(dlg.ShowDialog(w)!=true)return;
   var tmp=dlg.FileName+".tmp"+Guid.NewGuid().ToString("N");
   data.Export(tmp);if(File.Exists(dlg.FileName))File.Replace(tmp,dlg.FileName,null);else File.Move(tmp,dlg.FileName);
   Status("已导出 "+data.Items.Count+" 项（含作者、来源和已登记附件）");
 }
}
