using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Forms=System.Windows.Forms;

partial class Store {
 internal const int Emerald=0x00C878;
 internal int Tint{get;private set;}=Emerald;
 internal bool ColorEnabled{get;private set;}=true;
 internal bool ColorFailed;
 string ColorFile=>Path.Combine(Root,"placement-color.txt");
 void LoadTint(){
  try{
   if(!File.Exists(ColorFile))return;
   var text=File.ReadAllText(ColorFile).Trim();
   if(text.Length==8&&(text.StartsWith("1:")||text.StartsWith("0:"))&&
      int.TryParse(text.Substring(2),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out int rgb)){
    ColorEnabled=text[0]=='1';Tint=rgb;
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 internal void SaveTint(bool enabled,int rgb){
  if(rgb<0||rgb>0xFFFFFF)throw new ArgumentOutOfRangeException(nameof(rgb));
  string temp=ColorFile+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.WriteAllText(temp,(enabled?"1:":"0:")+rgb.ToString("X6"));
   if(File.Exists(ColorFile))File.Replace(temp,ColorFile,null);else File.Move(temp,ColorFile);
   Tint=rgb;ColorEnabled=enabled;
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
}
partial class Desk {
 static void ColorSettings(Window form,Store db,Action<string> status){
  var toggle=(CheckBox)form.FindName("UseTint");
  var chip=(Border)form.FindName("TintChip");
  var value=(TextBlock)form.FindName("TintHex");
  void Render(){
   toggle.IsChecked=db.ColorEnabled;
   value.Text="#"+db.Tint.ToString("X6");
   chip.Background=Ink(value.Text);
  }
  void Save(bool on,int rgb){
   try{db.SaveTint(on,rgb);status(Ui.T("TintSaved"));}
   catch(Exception e){status(e.Message);}
   finally{Render();}
  }
  Render();
  toggle.Click+=(s,e)=>Save(toggle.IsChecked==true,db.Tint);
  ((Button)form.FindName("ResetTint")).Click+=(s,e)=>Save(true,Store.Emerald);
  ((Button)form.FindName("PickTint")).Click+=(s,e)=>{
   using(var dlg=new Forms.ColorDialog{FullOpen=true,Color=System.Drawing.Color.FromArgb(db.Tint>>16,(db.Tint>>8)&255,db.Tint&255)}){
    if(dlg.ShowDialog(new OwnerHandle(form))==Forms.DialogResult.OK)Save(true,dlg.Color.ToArgb()&0xFFFFFF);
   }
  };
 }
}
partial class Catia {
 // Only the new occurrence or datum is selected, never its shared reference.
 void Paint(object item,int? color){
  if(!color.HasValue)return;
  try{
   CheckDoc();dynamic sel=doc.Selection;
   try{
    sel.Clear();sel.Add(item);
    if(sel.Count2!=1||!Same(sel.Item2(1).Value,item)){store.ColorFailed=true;return;}
    int rgb=color.Value;
    sel.VisProperties.SetRealColor(rgb>>16,(rgb>>8)&255,rgb&255,1);
   }finally{sel.Clear();}
  }catch{store.ColorFailed=true;}
 }
 int? ActiveTint=>store.ColorEnabled?store.Tint:(int?)null;
}
partial class Solid {
 void Paint(object node,bool component){
  if(!data.ColorEnabled)return;
  try{
   CheckDoc();
   dynamic obj=node;
   if(!component)obj=((dynamic)((object[])obj.GetFaces())[0]).GetBody();
   double[] props=component?(double[])obj.MaterialPropertyValues:(double[])obj.MaterialPropertyValues2;
   if(props==null||props.Length!=9||props[0]<0)props=new[]{0d,0d,0d,.5,.8,.3,.4,0d,0d};
   int rgb=data.Tint;
   props[0]=(rgb>>16)/255d;props[1]=((rgb>>8)&255)/255d;props[2]=(rgb&255)/255d;
   if(component)obj.MaterialPropertyValues=(object)props;else obj.MaterialPropertyValues2=(object)props;
  }catch{data.ColorFailed=true;}
 }
}
