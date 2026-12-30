using System;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Linq;
using System.Security.Principal;

static class PanelChannel {
 public static string Name=>"ZoumaStable-"+System.Diagnostics.Process.GetCurrentProcess().SessionId+"-"+WindowsIdentity.GetCurrent().User.Value;
 public static int ProcessId(string[] a){
  if(a.Length!=2||a[0]!="/swpanel")return 0;
  if(!int.TryParse(a[1],out int pid)||pid<=0)throw new ArgumentException(Ui.T("InvalidSOLIDWORKSProcessID"));
  return pid;
 }
 public static void Send(string name,string[] args){
  if(args.Length==0)args=new[]{"show"};
  byte[] data=Encoding.Unicode.GetBytes(string.Join("\0",args));
  if(data.Length>4096)throw new ArgumentException(Ui.T("LaunchArgumentsTooLong"));
  using(var c=new NamedPipeClientStream(".",name,PipeDirection.InOut,PipeOptions.Asynchronous,TokenImpersonationLevel.Identification)){
   c.Connect(2500);
   c.Write(data,0,data.Length);
   var ack=new byte[1];
   var read=c.ReadAsync(ack,0,1);
   if(!read.Wait(11000)||read.Result!=1||ack[0]!=1)throw new Exception(Ui.T("FinishTheOpenZOUMADialogBefore"));
  }
 }
 public static NamedPipeServerStream Server(string name){
  var acl=new PipeSecurity();
  acl.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,System.Security.AccessControl.AccessControlType.Allow));
  return new NamedPipeServerStream(name,PipeDirection.InOut,1,PipeTransmissionMode.Message,PipeOptions.Asynchronous,4096,4096,acl);
 }
}
partial class Quick {
 internal async void Listen(string channel){
  bool closed=false;
  NamedPipeServerStream receiver=null;
  window.Closed+=(s,e)=>{closed=true;receiver?.Dispose();};
  while(!closed){
   try{
    using(var pipe=PanelChannel.Server(channel)){
     receiver=pipe;
     await pipe.WaitForConnectionAsync().ConfigureAwait(false);
     byte[] data=new byte[4096];
     var reading=pipe.ReadAsync(data,0,data.Length);
     if(await Task.WhenAny(reading,Task.Delay(2500))!=reading)continue;
     int size=await reading;
     if(size==0||size%2!=0||!pipe.IsMessageComplete)continue;
     string[] args=Encoding.Unicode.GetString(data,0,size).Split('\0');
     bool ok=await window.Dispatcher.InvokeAsync(()=>Recall(args));
     pipe.WriteByte((byte)(ok?1:0));
    }
   }catch(Exception){if(!closed)await Task.Delay(300).ConfigureAwait(false);}
  }
 }
 bool Recall(string[] args){
  if(busy||!window.IsVisible||!window.IsEnabled){
   Application.Current.Windows.OfType<Window>().LastOrDefault(w=>w.IsVisible&&w.IsEnabled)?.Activate();return false;
  }
  window.WindowState=WindowState.Normal;
  if(args.Length==1&&args[0]=="show"){window.Activate();Observe();return true;}
  // Finish the session handoff before activation can trigger a connection.
  busy=true;
  try{
   if(args[0]=="/swpanel"&&args.Length<=2){
    int pid=PanelChannel.ProcessId(args);
    if(!sw)Box("Platform").SelectedIndex=1;
    else if(pid!=0&&pid!=Solid.MacroPid){ForgetTarget();Refresh();}
    Solid.MacroPid=pid;
  }else if(args[0]=="/panel"&&args.Length<=3){
    if(args.Length==3){
     V5.session=PanelSession.Accept(args[2]);expected=args[1];
    }
    if(sw)Box("Platform").SelectedIndex=0;
    else if(args.Length==3){ForgetTarget();Refresh();}
  }else return false;
  }finally{busy=false;}
  window.Activate();Observe();
  return true;
 }
}
