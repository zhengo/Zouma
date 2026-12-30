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
 static void Alert(Exception e){MessageBox.Show(e.Message,Ui.T("ZOUMA151"),MessageBoxButton.OK,MessageBoxImage.Warning);}
 bool Confirm(string message)=>Ui.Confirm(w,message,Ui.T("ZOUMAReview"));
 static void Safe(Action action){try{action();}catch(Exception ex){Alert(ex);}}
 void On(string id,Action action)=>Btn(id).Click+=(a,b)=>Safe(action);
 void Status(string msg){Text("Status").Text=msg;Text("Status").ToolTip=msg;}
 public static Window Load(string name){
  string Read(string key){
    using(var st=Assembly.GetExecutingAssembly().GetManifestResourceStream(key+".xaml"))
    using(var reader=new StreamReader(st))return reader.ReadToEnd();
  }
  string theme=Read("Theme");
  if(name=="Panel")theme=theme.Replace("Value=\"9,6\"","Value=\"4,4\"").Replace("Value=\"6,4\"","Value=\"4,3\"").Replace("Value=\"6,5\"","Value=\"4,3\"").Replace("Value=\"29\"","Value=\"26\"");
  return (Window)XamlReader.Parse(Ui.Xaml(Read(name)).Replace("<!--THEME-->","<Window.Resources>"+theme+"</Window.Resources>"));
 }
 public Desk(Store db,bool platform=false){
   data=db;sw=platform;w=Load("Main");w.MaxHeight=SystemParameters.WorkArea.Height;w.MaxWidth=SystemParameters.WorkArea.Width;
   preview=new Preview(Get<Viewport3D>("Model"));
   Text("Account").Text=Ui.T("StandardPartsProfilesMyLibrary");Text("Account").ToolTip=Store.User;
   On("Return",w.Close);
   w.PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape){e.Handled=true;w.Close();}};
   On("Iso",()=>preview.Reset());On("Front",()=>preview.Reset(true));
   On("Copy",()=>{Clipboard.SetText(DisplayName(active));Status(Ui.T("FilenameCopied"));});
   On("Save",()=>{data.Save(active);ReloadMine();Status(Ui.T("SavedToMyLibraryReadyTo"));});
   On("Import",Import);On("Export",Export);
   On("New",()=>Editor(null,false));On("Edit",()=>Editor(active,false));On("Assistant",()=>Editor(active,true));
   Field("Search").TextChanged+=(s,e)=>{Text("Placeholder").Visibility=Field("Search").Text.Length==0?Visibility.Visible:Visibility.Hidden;if(!changing)RefreshList();};
   List.SelectionChanged+=(s,e)=>{if(List.SelectedItem is ListBoxItem it)SelectFamily((Family)it.Tag);};
   InitMaterials();
   Size.SelectionChanged+=(s,e)=>{if(!changing)Field("FixedMass").Text="";Update(false);};
   Field("Length").TextChanged+=(s,e)=>{if(!changing)Field("FixedMass").Text="";Update(false);};
   foreach(string group in new[]{"全部","紧固件","传动与定位","铝型材","我的库"}){
    var b=new Button{Content=Ui.Label(group),Tag=group,Padding=new Thickness(9,5,9,5),Margin=new Thickness(0,0,5,5),FontSize=12};
    b.Click+=(s,e)=>{filter=group;RefreshList();};Get<WrapPanel>("Filters").Children.Add(b);
   }
   RefreshList();
 }
 void ReloadMine(){changing=true;Field("Search").Text="";changing=false;filter="我的库";RefreshList();}
 void RefreshList(){
   foreach(Button b in Get<WrapPanel>("Filters").Children){
    bool chosen=(string)b.Tag==filter;b.Background=Ink(chosen?"#17364A":"#EEF3F7");b.Foreground=chosen?Brushes.White:Ink("#39546B");
   }
   families=Family.All();families.AddRange(data.Items.Select(s=>new Family(s)));
   string query=Field("Search").Text.Trim();List.Items.Clear();
   foreach(var f in families.Where(f=>(filter=="全部"||filter==f.group)&&
      (f.label+f.gb+Ui.PartInfo(f,f.label)+Ui.PartInfo(f,f.gb)+f.id+string.Join(" ",f.sizes)).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0)){
     var row=new DockPanel();
     var thumb=new Viewport3D{Width=36,Height=38,Margin=new Thickness(0,0,9,0),IsHitTestVisible=false};
     if(f.own==null){
       var tiny=new Preview(thumb);tiny.Render(f.Make(f.DefaultSize,f.id=="AL"?60:f.length),true);
       row.Children.Add(thumb);
     }else row.Children.Add(new TextBlock{Text=f.own.asset==null?"◇":"▣",FontSize=23,Width=45,VerticalAlignment=VerticalAlignment.Center,Foreground=Ink("#007E72")});
     var info=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
     info.Children.Add(new TextBlock{Text=Ui.PartInfo(f,f.label),FontWeight=FontWeights.Medium,TextWrapping=TextWrapping.Wrap});
     info.Children.Add(new TextBlock{Text=f.own==null?Ui.Label(f.gb):f.own.Key(),FontSize=11,Margin=new Thickness(0,3,0,0),Foreground=Ink("#607789"),TextTrimming=TextTrimming.CharacterEllipsis});
     row.Children.Add(info);
     List.Items.Add(new ListBoxItem{Content=row,Tag=f,ToolTip=Ui.PartInfo(f,f.label)+"\n"+Ui.PartInfo(f,f.gb)});
   }
   Get<ScrollViewer>("Properties").Visibility=List.Items.Count>0?Visibility.Visible:Visibility.Collapsed;
   Text("Count").Text=List.Items.Count+Ui.T("ItemsMyLibrary")+data.Items.Count;
   if(List.Items.Count>0){List.SelectedIndex=0;List.ScrollIntoView(List.SelectedItem);}
   else{current=null;Text("Title").Text=Ui.T("NoMatchingParts");Text("Category").Text=Ui.Label(filter);Text("Std").Text=Ui.T("ChooseAnotherCategoryOrSelectAdd");Update(true);}
 }
 void SelectFamily(Family f){
   changing=true;current=f;LoadMaterials(f);Size.ItemsSource=f.sizes;Size.SelectedIndex=f.DefaultSize;
   Field("Length").Text=f.length.ToString();Get<StackPanel>("LengthGroup").Visibility=f.length>0?Visibility.Visible:Visibility.Collapsed;
   Btn("Edit").Visibility=f.own!=null?Visibility.Visible:Visibility.Collapsed;
   Text("SizeLabel").Text=f.own!=null?Ui.T("PartCode"):f.id=="AL"?Ui.T("SectionWH"):f.id=="BRG"?Ui.T("BearingCode"):f.id=="KEY"?Ui.T("WidthHeight"):f.id=="SEAL"||f.id=="CLP"?Ui.T("IDODWidth"):Ui.T("NominalDiameter");
   Text("LengthLabel").Text=f.id=="AL"?Ui.T("CutLength"):f.id=="CSK"||f.id=="TX"?Ui.T("OverallLengthInclHead"):Ui.T("NominalLength");
   var choices=Get<System.Windows.Controls.Primitives.UniformGrid>("Shortcuts");choices.Children.Clear();
   foreach(var n in (f.id=="AL"?new[]{200,500,800,1000}:new[]{10,16,20,25,30,40})){
    var b=new Button{Content=n.ToString(),Margin=new Thickness(1,0,1,0),Padding=new Thickness(2,5,2,5),FontSize=12};
    b.Click+=(st,e)=>Field("Length").Text=n.ToString();choices.Children.Add(b);
   }
   Text("Anchor").Text=f.Anchor;
   changing=false;Update(true);
 }
 public static double Number(string value){if(!double.TryParse(value,NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out double n)||double.IsNaN(n)||double.IsInfinity(n))throw new Exception(Ui.T("EnterAValidNumberUsingA"));return n;}
 void Update(bool reset){
   if(changing)return;
   bool valid=false;active=null;Text("Weight").Text=Text("AlloyHint").Text=Text("Problem").Text="";
   try{
    if(current==null){Btn("Edit").Visibility=Visibility.Collapsed;Text("Note").Text=Text("Summary").Text=Text("Filename").Text="";return;}
    active=current.Make(Size.SelectedIndex,current.length>0?Number(Field("Length").Text):0);FillMaterial(active);active.Validate();
    Text("Category").Text=Ui.Label(current.group)+"    /    "+(active.asset!=null?Ui.T("PurchasedPartReferenceOnly"):Ui.T("3DPreview"));
    Text("Title").Text=Ui.PartName(current,active.name);Text("Std").Text=Ui.PartInfo(current,active.standard);
    Text("Filename").Text=DisplayName(active);
    var layer=active.layers.First();
    Text("Summary").Text=current.id=="CYL"||current.id=="SET"||current.id=="TX"||current.id=="CSK"?
      Ui.T("Shank")+layer.width+Ui.T("Head")+active.layers[active.layers.FindIndex(t=>t.cut>0)].width+Ui.T("Socket")+active.layers.First(t=>t.cut>0).hole+" mm":
      Ui.PartInfo(current,layer.label)+"    "+(layer.shape=="round"?"Ø":"")+layer.width+(layer.depth>0?" × "+layer.depth:"")+" × "+layer.height+" mm"+(layer.hole>0?Ui.T("Bore")+layer.hole:"");
    Text("Note").Text=Ui.PartInfo(current,active.source)+(active.asset!=null?Ui.T("PreviewDimensionsOnlyNativeFileAttached"):"")+(active.author==null?"":" · "+active.author);
    preview.Render(active,reset);
    Text("Weight").Text=active.WeightText(1);Text("AlloyHint").Text=Ui.Material(active.material)+"   "+active.density+" g/cm³";
    valid=true;
   }catch(Exception ex){active=null;Text("Problem").Text=ex.Message;}
   finally{
    Btn("Copy").IsEnabled=valid;
    Btn("Save").IsEnabled=valid&&(current.own==null||current.own.Key()!=active.Key());Btn("Edit").IsEnabled=valid;
    Get<Viewport3D>("Model").Visibility=active==null?Visibility.Hidden:Visibility.Visible;
    if(active==null){Text("Summary").Text=Text("Filename").Text=Text("Note").Text="";if(current!=null)Text("Title").Text=Ui.PartInfo(current,current.label);}
   }
 }
 void Import(){
  var dlg=new OpenFileDialog{Filter=Ui.T("LibraryPackageV5lib")};
  if(dlg.ShowDialog(w)!=true)return;
  int added=data.Import(dlg.FileName,Confirm);if(added>0)ReloadMine();Status(Ui.T("Merged")+added+Ui.T("ItemsExistingRevisionsKept"));
 }
 void Export(){
   if(data.Items.Count==0)throw new Exception(Ui.T("MyLibraryIsEmptySaveA"));
   var dlg=new SaveFileDialog{Filter=Ui.T("LibraryPackageV5lib"),FileName="ZoumaLibrary"+DateTime.Now.ToString("yyyyMMddHHmm"),OverwritePrompt=true};
   if(dlg.ShowDialog(w)!=true)return;
   var tmp=dlg.FileName+".tmp"+Guid.NewGuid().ToString("N");
   data.Export(tmp);if(File.Exists(dlg.FileName))File.Replace(tmp,dlg.FileName,null);else File.Move(tmp,dlg.FileName);
   Status(Ui.T("Exported")+data.Items.Count+Ui.T("ItemsIncludingAuthorsSourcesAndAttachments"));
 }
}
