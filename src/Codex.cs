using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Linq;
using Map=System.Collections.Generic.Dictionary<string,object>;

sealed class Codex : IDisposable {
 Process p;
 int seq;
 string thread,work;
 public static string Find(){
   var pf=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
   var dirs=new List<string>{Path.Combine(pf,"OpenAI","Codex"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Codex","resources")};
   dirs.AddRange((Environment.GetEnvironmentVariable("PATH")??"").Split(';').Where(Path.IsPathRooted));
   foreach(string d in dirs)try{string exe=Path.Combine(d.Trim('"'),"codex.exe");if(File.Exists(exe))return exe;}catch{}
   return null;
 }
 public static string Rules=>RulesTemplate.Replace("中文简短说明。",Ui.T("AiEnglish"));
 const string RulesTemplate=@"你是 CATIA V5 与 SOLIDWORKS 机械选型助手。只依据用户提供的尺寸及图片作答，缺少关键尺寸就提问。不要使用工具、执行命令、访问文件或联网。明确区分标准引用、厂家尺寸和假设。中文简短说明。若请求新增或修改模型，在回答末尾给一个 json 代码块，必须为单个对象：
{""code"":""RAIL20L300"",""name"":""导轨 20×300"",""standard"":""厂家型号或参考"",""source"":""图号、假设、简化"",""layers"":[{""label"":""轨身"",""shape"":""rect"",""width"":20,""depth"":15,""height"":300,""x"":0,""y"":0,""z"":0,""hole"":0}]}
code 为 2 至 44 位大写英文字母数字，首位字母。layers 限 1 至 48 个沿 +Z 拉伸的相接截面，单位 mm。xy 是截面中心，z 是独立起始位置，height 是拉伸量。shape 用 round（width 为直径）、rect、hex（对边）或 slot（圆头长条，depth 大于 width）。hole 为中心圆通孔直径，无孔填 0。保持相邻截面接触。仅返回数据，不允许程序、文件路径或附件 ID。";
 public Codex(string exe){
   if(exe==null||!File.Exists(exe)||!Path.GetFileName(exe).Equals("codex.exe",StringComparison.OrdinalIgnoreCase))throw new Exception(Ui.T("SelectTheOfficialLocalCodexExe"));
   work=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Zouma"+Guid.NewGuid().ToString("N"))).FullName;
   var info=new ProcessStartInfo(exe,"app-server --forced-login-method chatgpt --disable apps --disable shell_tool --disable unified_exec --disable multi_agent -c web_search=disabled -c mcp_servers={}"){
    WorkingDirectory=work,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
    StandardOutputEncoding=new UTF8Encoding(false),StandardErrorEncoding=new UTF8Encoding(false)
   };
   foreach(var key in new[]{"OPENAI_API_KEY","CODEX_API_KEY","CODEX_THREAD_ID"})info.EnvironmentVariables.Remove(key);
   p=Process.Start(info);p.BeginErrorReadLine();
 }
 void Send(object msg){
   var payload=Encoding.UTF8.GetBytes(Store.Json(msg)+"\n");var stream=p.StandardInput.BaseStream;
   stream.Write(payload,0,payload.Length);stream.Flush();
 }
 static string S(Map m,string k)=>m!=null&&m.ContainsKey(k)?Convert.ToString(m[k]):"";
 static Map M(Map m,string k)=>m!=null&&m.ContainsKey(k)?m[k] as Map:null;
 async Task<Map> Read(){
  while(true){
   string line=await p.StandardOutput.ReadLineAsync().ConfigureAwait(false);
   if(line==null)throw new Exception(Ui.T("CodexExitedCheckItsVersionAnd"));
   if(!line.StartsWith("{"))continue;
   var m=Store.Parse<Map>(line);
   if(m.ContainsKey("method")&&m.ContainsKey("id")){
    Send(new{id=m["id"],error=new{code=-32601,message="This client rejects tools, permissions and external requests."}});continue;
   }
   return m;
  }
 }
 async Task<Map> Call(string method,object param){
   int id=++seq;Send(new{id,method,@params=param});
   while(true){var m=await Read().ConfigureAwait(false);
     if(S(m,"id")!=id.ToString())continue;
     if(m.ContainsKey("error"))throw new Exception(S(M(m,"error"),"message"));
     return M(m,"result");
   }
 }
 public async Task Login(){
   await Call("initialize",new{clientInfo=new{name="zouma",title="ZOUMA",version="0.12.0"}}).ConfigureAwait(false);
   Send(new{method="initialized"});
   var account=M(await Call("account/read",new{refreshToken=false}).ConfigureAwait(false),"account");
   if(!S(account,"type").Equals("chatgpt",StringComparison.OrdinalIgnoreCase))throw new Exception(Ui.T("SignInToChatGPTViaCodex"));
 }
 public async Task<string> Ask(string prompt,string picture,Action<string> stream){
  if(thread==null){
   var init=await Call("thread/start",new{cwd=work,approvalPolicy="never",sandbox="read-only",ephemeral=true,developerInstructions=Rules,config=new{web_search="disabled",features=new{apps=false,shell_tool=false,unified_exec=false},mcp_servers=new Map()}}).ConfigureAwait(false);
   thread=S(M(init,"thread"),"id");if(thread.Length==0)throw new Exception(Ui.T("CannotStartAConversation"));
  }
  var input=new List<object>{new{type="text",text=prompt}};
  if(picture!=null)input.Add(new{type="localImage",path=picture});
  var id=S(M(await Call("turn/start",new{threadId=thread,input}).ConfigureAwait(false),"turn"),"id");
  string answer="",final="";
  while(true){
   var m=await Read().ConfigureAwait(false);var data=M(m,"params");string method=S(m,"method");
   if(S(data,"threadId")!=thread)continue;
   if(method=="item/agentMessage/delta"){answer+=S(data,"delta");stream(answer);}
   if(method=="item/completed"&&S(M(data,"item"),"type")=="agentMessage")final=S(M(data,"item"),"text");
   if(method=="turn/completed"&&S(M(data,"turn"),"id")==id){
    var t=M(data,"turn");if(S(t,"status")!="completed")throw new Exception(Ui.T("RequestIncomplete")+S(M(t,"error"),"message"));
    return final.Length>0?final:answer;
   }
  }
 }
 public void Dispose(){try{if(!p.HasExited){p.StandardInput.Close();if(!p.WaitForExit(400))p.Kill();}p.Dispose();}catch{}try{Directory.Delete(work,false);}catch{}}
}
