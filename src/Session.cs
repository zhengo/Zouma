using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Diagnostics;
using System.Threading;

// The macro hands over its own Application object, even when another process owns CATIA.Application.
[ComVisible(true),ClassInterface(ClassInterfaceType.AutoDispatch)]
public sealed class PanelSession {
 [DllImport("ole32.dll",PreserveSig=false)]
 static extern void GetRunningObjectTable(int reserved,out IRunningObjectTable table);
 [DllImport("ole32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]
 static extern void CreateFileMoniker(string file,out IMoniker moniker);
 object source;
 public bool Attach(object application){
  if(application==null||source!=null||!Marshal.IsComObject(application))return false;
  source=application;return true;
 }
 internal static object Accept(string token){
  if(!System.Text.RegularExpressions.Regex.IsMatch(token,@"\A[A-Za-z0-9]{1,30}\.tmp\z",System.Text.RegularExpressions.RegexOptions.IgnoreCase))throw new Exception(Ui.T("InvalidLaunchID"));
  var instance=new PanelSession();
  string name=Path.Combine(Path.GetTempPath(),token+".zouma");
  CreateFileMoniker(name,out var mk);
  GetRunningObjectTable(0,out var rot);
  int reg=rot.Register(1,instance,mk);
  try{
   var timer=Stopwatch.StartNew();
   while(instance.source==null&&timer.ElapsedMilliseconds<9500){
    System.Windows.Forms.Application.DoEvents();Thread.Sleep(12);
   }
   if(instance.source==null)throw new Exception(Ui.T("CouldNotConnectToTheMacro"));
   return instance.source;
  }finally{rot.Revoke(reg);}
 }
}
