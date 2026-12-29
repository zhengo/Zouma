using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

// Presentation only. Keep model values, file paths, CAD strings and CurrentCulture intact.
internal static class Ui {
 [DllImport("kernel32.dll",ExactSpelling=true)]
 static extern ushort GetUserDefaultUILanguage();
 internal static string WindowsLanguage(){
  // Windows LANGID primary language 0x04 covers both Simplified and Traditional Chinese.
  return MapWindowsId(GetUserDefaultUILanguage());
 }
 internal static string MapWindowsId(ushort id){
  return (id & 0x3ff)==4?"zh-Hans":"en";
 }
 internal static readonly string[] Options={"system","zh-Hans","en"};
 static readonly Dictionary<string,string[]> messages=new Dictionary<string,string[]>();
 static readonly Dictionary<string,string> labels=new Dictionary<string,string>();
 static readonly string[] headers;
 static int column=1;
 static Ui(){
  using(var stream=typeof(Ui).Assembly.GetManifestResourceStream("Strings.tsv"))
  using(var reader=new StreamReader(stream)){
   headers=reader.ReadLine().Split('\t');
   string line;
   while((line=reader.ReadLine())!=null){
    if(line.Length==0)continue;
    string[] fields=line.Split('\t');
    if(fields.Length!=headers.Length)throw new InvalidDataException("Invalid language resource: "+fields[0]);
    for(int i=1;i<fields.Length;i++)fields[i]=fields[i].Replace("\\n","\n");
    messages.Add(fields[0],fields);
    labels[fields[1]]=fields[0];
   }
  }
 }
 internal static string Preference(string root){
  try{
   var value=File.ReadAllText(Path.Combine(root,"language.txt")).Trim();
   if(Array.IndexOf(Options,value)>=0)return value;
  }catch(IOException){}catch(UnauthorizedAccessException){}
  return Options[0];
 }
 internal static string Resolve(string mode,string display){
  if(mode=="en"||mode=="zh-Hans")return mode;
  return display=="zh"||display.StartsWith("zh-",StringComparison.OrdinalIgnoreCase)?"zh-Hans":"en";
 }
 internal static string Language=>headers[column];
 internal static void Start(string root){
  string display=WindowsLanguage();
#if CHECKS
  if(!string.IsNullOrEmpty(LanguageTests.Display))display=MapWindowsId((ushort)CultureInfo.GetCultureInfo(LanguageTests.Display).LCID);
#endif
  column=Array.IndexOf(headers,Resolve(Preference(root),display));
 }
 internal static string T(string key){
  var row=messages[key];return row[column].Length!=0?row[column]:row[2];
 }
 internal static string F(string key,params object[] args)=>string.Format(CultureInfo.CurrentCulture,T(key),args);
 internal static string Xaml(string source)=>Regex.Replace(source,@"@@(\w+)@@",m=>System.Security.SecurityElement.Escape(T(m.Groups[1].Value)));
 // Call only for known catalog labels, never arbitrary document, user or path text.
 internal static string Label(string original)=>original!=null&&labels.TryGetValue(original,out var key)?T(key):original;
 internal static string PartName(Family family,string name){
  if(family==null||family.own!=null||!name.StartsWith(family.label,StringComparison.Ordinal))return name;
  return Label(family.label)+name.Substring(family.label.Length);
 }
 internal static string PartInfo(Family family,string text)=>family.own==null?Label(text):text;
 internal static string Summary(Family family,Spec spec){
  if(family==null||family.own!=null||Language=="zh-Hans")return spec.Title();
  return PartName(family,spec.name)+"  "+Label(spec.standard)+"  "+Material(spec.material)+"\n"+spec.Title();
 }
 internal static string Material(string value)=>value!=null&&Spec.Choices.ContainsKey(value)?Label(value):value;
 sealed class DisplayValue:IValueConverter {
  public object Convert(object value,Type type,object parameter,CultureInfo culture)=>Label(value as string);
  public object ConvertBack(object value,Type type,object parameter,CultureInfo culture)=>throw new NotSupportedException();
 }
 internal static void DisplayLabels(ComboBox control){
  var node=new FrameworkElementFactory(typeof(TextBlock));
  node.SetBinding(TextBlock.TextProperty,new Binding{Converter=new DisplayValue(),Mode=BindingMode.OneWay});
  control.ItemTemplate=new DataTemplate{VisualTree=node};
 }
 internal static bool Confirm(Window owner,string message,string title){
  var dlg=Desk.Load("Confirm");
  dlg.Owner=owner;dlg.Title=title;
  dlg.MaxWidth=SystemParameters.WorkArea.Width;
  dlg.MaxHeight=SystemParameters.WorkArea.Height-8;
  ((TextBlock)dlg.FindName("Review")).Text=message;
  ((Button)dlg.FindName("Accept")).Click+=(s,e)=>dlg.DialogResult=true;
  return dlg.ShowDialog()==true;
 }
 static void Save(string root,string choice){
  string path=Path.Combine(root,"language.txt"),temp=path+"."+Guid.NewGuid().ToString("N");
  try{
   File.WriteAllText(temp,choice);
   if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 internal static void Bind(Window form,string root){
  var box=(ComboBox)form.FindName("LanguageChoice");
  var note=(TextBlock)form.FindName("LanguageNote");
  box.ItemsSource=new[]{T("SystemDefault"),T("Simplified"),T("English")};
  string saved=Preference(root);
  box.SelectedIndex=Array.IndexOf(Options,saved);
  box.SelectionChanged+=(s,e)=>{
   if(box.SelectedIndex<0||Options[box.SelectedIndex]==saved)return;
   try{
    var choice=Options[box.SelectedIndex];Save(root,choice);saved=choice;
    note.Text=T("LanguageSaved");
   }catch(Exception){
    box.SelectedIndex=Array.IndexOf(Options,saved);note.Text=T("LanguageFailed");
   }
  };
 }
}
