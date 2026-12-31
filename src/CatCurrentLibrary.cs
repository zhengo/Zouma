using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Collections.Generic;

// CATScriptMacrosSettingCtrl manages the default list only. Select the exact script
// in CATIA's own dialog. No global keystrokes, guessed list indices or Run command.
internal sealed class CatCurrentLibrary {
 delegate bool Callback(IntPtr window,IntPtr data);
 [DllImport("user32.dll")] static extern bool EnumWindows(Callback cb,IntPtr data);
 [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr parent,Callback cb,IntPtr data);
 [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr w,out int process);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr w);
 [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr w);
 [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr w);
 [DllImport("user32.dll")] static extern int GetDlgCtrlID(IntPtr w);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr w,StringBuilder name,int length);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr w,int msg,IntPtr arg,StringBuilder buf,int flags,int timeout,out IntPtr result);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr w,int msg,IntPtr arg,IntPtr data);
 readonly int pid;
 internal CatCurrentLibrary(int pid){this.pid=pid;}
 bool Own(IntPtr w)=>w!=IntPtr.Zero&&GetWindowThreadProcessId(w,out int id)!=0&&id==pid&&IsWindowVisible(w);
 static string Class(IntPtr w){var s=new StringBuilder(128);GetClassName(w,s,s.Capacity);return s.ToString();}
 List<IntPtr> Windows(IntPtr parent){
  var items=new List<IntPtr>();
  Callback add=(h,arg)=>{if(Own(h))items.Add(h);return true;};
  if(parent==IntPtr.Zero)EnumWindows(add,IntPtr.Zero);else EnumChildWindows(parent,add,IntPtr.Zero);
  return items;
 }
 long Send(IntPtr w,int msg,StringBuilder text=null,int count=0){
  if(!Own(w)||SendMessageTimeout(w,msg,(IntPtr)count,text,2,300,out var result)==IntPtr.Zero)throw new InvalidOperationException();
  return result.ToInt64();
 }
 string Text(IntPtr w){
  var s=new StringBuilder(1024);Send(w,13,s,s.Capacity);return s.ToString().Trim();
 }
 IntPtr Dialog(IntPtr owner,params string[] names)=>Windows(IntPtr.Zero).SingleOrDefault(h=>
   GetParent(h)==owner&&Class(h)=="#32770"&&names.Contains(Text(h)));
 IntPtr Button(IntPtr window,params string[] names)=>Windows(window).SingleOrDefault(h=>
   Class(h)=="Button"&&names.Contains(Text(h).Replace("&","").TrimEnd('.','…')));
 bool Click(IntPtr h)=>Own(h)&&IsWindowEnabled(h)&&PostMessage(h,245,IntPtr.Zero,IntPtr.Zero);
 static async Task<IntPtr> Wait(Func<IntPtr> find,int ms){
  var timer=Stopwatch.StartNew();
  do{
   var result=find();if(result!=IntPtr.Zero)return result;
   await Task.Delay(80);
  }while(timer.ElapsedMilliseconds<ms);
  return IntPtr.Zero;
 }
 internal static async Task<bool> Activate(string file){
  try{
   if(!File.Exists(file)||Path.GetFileName(file)!=MacroInstall.Name||file.Length>=1000)return false;
   int id=0;
   using(var self=Process.GetCurrentProcess()){
    foreach(var p in Process.GetProcessesByName("CNEXT"))using(p){
     if(p.SessionId!=self.SessionId||p.HasExited)continue;
     if(id!=0)return false;
     id=p.Id;
    }
   }
   if(id==0)return false;
   return await new CatCurrentLibrary(id).Select(file);
  }catch{return false;}
 }
 internal async Task<bool> Select(string file){
  var frame=Windows(IntPtr.Zero).SingleOrDefault(h=>Class(h).StartsWith("CATDlgDocument")&&Text(h).StartsWith("CATIA"));
  if(!Own(frame)||!IsWindowEnabled(frame)||Dialog(frame,"宏","Macros")!=IntPtr.Zero)return false;
  // CATIA UI language may differ from both Windows and Zouma.
  var labels=Windows(frame).Where(h=>Class(h)=="Button"&&Class(GetParent(h)).StartsWith("CATFrmToolBar"))
    .Select(h=>Text(h).Replace("&","").TrimEnd('.','…')).ToArray();
  string command=labels.Any(x=>x=="撤销"||x=="全部适应"||x=="重做")?"宏":
    labels.Any(x=>x=="Undo"||x=="Fit All In"||x=="Redo")?"Macros":null;
  if(command==null)return false;
  dynamic app=V5.Connect();
  app.StartCommand(command);
  var macro=await Wait(()=>Dialog(frame,"宏","Macros"),3500);
  if(!Own(macro)||!IsWindowEnabled(macro))return false;
  var list=Windows(macro).SingleOrDefault(h=>Class(h)=="SysListView32");
  var combo=Windows(macro).SingleOrDefault(h=>Class(h)=="ComboBox");
  if(!Own(list)||!Own(combo)||!Own(Button(macro,"关闭","Close"))||!Click(Button(macro,"选择","Select")))return false;
  var picker=await Wait(()=>Dialog(macro,"选择宏文件","Select a macro file","Select a Macro File","Select Macro File","Select macro file"),5000);
  if(!Own(picker))return false;
  var edit=await Wait(()=>Windows(picker).SingleOrDefault(h=>Class(h)=="Edit"&&GetDlgCtrlID(h)==1148),1700);
  var open=Windows(picker).SingleOrDefault(h=>Class(h)=="Button"&&GetDlgCtrlID(h)==1);
  if(!Own(edit)||!Own(open)||!IsWindowEnabled(picker)||GetParent(picker)!=macro||
     !new[]{"打开(O)","打开","Open"}.Contains(Text(open).Replace("&",""))||!File.Exists(file))return false;
  if(Send(edit,12,new StringBuilder(file))==0||Text(edit)!=file||!Click(open))return false;
  var ready=await Wait(()=>!Own(picker)&&Own(macro)&&IsWindowEnabled(macro)&&
    Send(combo,327)>=0&&Send(list,4100)>0&&Send(list,4146)==1?macro:IntPtr.Zero,4000);
  if(ready==IntPtr.Zero||!Click(Button(macro,"关闭","Close")))return false;
  return await Wait(()=>!Own(macro)?frame:IntPtr.Zero,1500)!=IntPtr.Zero;
 }
}
