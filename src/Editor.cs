using System;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Text.RegularExpressions;
using Microsoft.Win32;

partial class Desk {
 static string Pretty(Spec s){
  var json=Store.Json(s);int depth=0;bool quoted=false,esc=false;var sb=new System.Text.StringBuilder();
  foreach(char c in json){
   if(quoted){sb.Append(c);if(esc)esc=false;else if(c=='\\')esc=true;else if(c=='"')quoted=false;continue;}
   if(c=='"')quoted=true;
   if(c=='}'||c==']'){depth--;sb.Append("\r\n"+new string(' ',depth*2));}
   sb.Append(c);if(c==':' )sb.Append(' ');
   if(c=='{'||c=='[')depth++;
   if(c==','||c=='{'||c=='[')sb.Append("\r\n"+new string(' ',depth*2));
  }
  return sb.ToString();
 }
 static Spec Template()=>new Spec{code="RAIL20L300",name="直线导轨 20×300",standard="外采 · 参考外形",source="待核对供方图纸",layers={new Layer{shape="rect",label="轨身",width=20,depth=15,height=300}}};
 void Editor(Spec basis,bool ai){
   string assetPath=null,picture=null;
   var host=new Window{Title=ai?"AI 建模":"编辑库件",Owner=w,Width=1010,Height=708,MinWidth=850,MinHeight=560,Background=Brushes.White,FontFamily=w.FontFamily,FontSize=13,Foreground=w.Foreground,WindowStartupLocation=WindowStartupLocation.CenterOwner,Resources=w.Resources};
   var grid=new Grid{Margin=new Thickness(19),Background=Brushes.White};host.Content=new Border{Background=Brushes.White,Child=grid};grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition());
   var left=new DockPanel{Margin=new Thickness(0,0,12,0)};grid.Children.Add(left);
   var right=new DockPanel{Margin=new Thickness(12,0,0,0)};Grid.SetColumn(right,1);grid.Children.Add(right);
   T Place<T>(DockPanel p,T el,Dock pos=Dock.Top)where T:UIElement{DockPanel.SetDock(el,pos);p.Children.Add(el);return el;}
   TextBlock Label(DockPanel p,string t,bool big=false)=>Place(p,new TextBlock{Text=t,Style=(Style)w.Resources[big?"Head":"Hint"],Margin=new Thickness(0,0,0,9)});
   Button Add(Panel box,string t,Action fn,bool primary=false){
    var b=new Button{Content=t,Margin=new Thickness(0,4,7,4),Padding=new Thickness(10,7,10,7)};if(primary)b.Style=(Style)w.Resources["Primary"];
    b.Click+=(s,e)=>{try{fn();}catch(Exception ex){MessageBox.Show(host,ex.Message,"走马");}};box.Children.Add(b);return b;
   }
   TextBox Area()=>new TextBox{Height=double.NaN,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalContentAlignment=VerticalAlignment.Top,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
   Label(right,"库件定义",true);
   var desc=Label(right,"修改代号、中文名称和截面尺寸。可附加独立 CATPart 或 SLDPRT，登记尺寸仅用于预览。");
   var bar=Place(right,new WrapPanel(),Dock.Bottom);var attach=Place(right,new WrapPanel(),Dock.Bottom);
   var formBox=Place(right,new ContentControl{VerticalContentAlignment=VerticalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Stretch});
   var json=Area();json.FontFamily=new FontFamily("Consolas, Microsoft YaHei UI");
   bool raw=false;Spec draft=null;
   var tiny=new Viewport3D{Height=ai?142:320,ClipToBounds=true};var pv=new Preview(tiny);
   Spec checkedSpec=null;string checkedText=null;
   void Change(Spec item){
    draft=item.Clone();json.Text=Pretty(draft);checkedText=null;
    formBox.Content=raw?(FrameworkElement)json:Form(draft,()=>{checkedText=null;desc.Text="有修改，点击「校验并预览」更新模型。";});
   }
   Change(basis??Template());
   Spec ReadDraft(){if(raw)return Store.Parse<Spec>(json.Text);draft.Validate();json.Text=Pretty(draft);return draft;}
   Spec Validate(){
    var part=ReadDraft();if(part==null)throw new Exception("请输入库件数据。");
    if(part.asset!=null&&(basis?.asset!=part.asset||basis.sw!=part.sw))throw new Exception("请通过附件按钮选择原生文件。");
    if(basis?.asset!=null&&part.asset==basis.asset&&assetPath==null&&Store.Json(basis.layers)!=Store.Json(part.layers))throw new Exception("附件是固定模型。请先解除附件，再修改几何。");
    part.Validate();pv.Render(part,true);checkedSpec=part;checkedText=json.Text;
    desc.Text=(assetPath!=null?"附件 "+Path.GetFileName(assetPath):part.asset!=null?"原生附件 · 仅登记外形":"已验证格式 · "+part.layers.Count+" 个截面")+"   /   "+part.name;
    return part;
   }
   Add(attach,"附加原生零件",()=>{var d=new OpenFileDialog{Filter="独立零件|*.CATPart;*.SLDPRT"};if(d.ShowDialog(host)==true){assetPath=d.FileName;checkedText=null;desc.Text="所选文件 "+d.SafeFileName+" · 请预览登记尺寸";}});
   Add(attach,"解除附件",()=>{var item=ReadDraft();item.asset=null;item.sw=false;assetPath=null;Change(item);checkedText=null;desc.Text="改用截面参数建模";});
   Add(attach,"导轨模板",()=>{Change(Template());assetPath=null;Validate();});
   Add(bar,"校验并预览",()=>Validate());
   Add(bar,"表单 / JSON",()=>{var item=ReadDraft();item.Validate();raw=!raw;Change(item);Validate();});
   Add(bar,"保存新版本",()=>{
    if(checkedText!=json.Text||checkedSpec==null)throw new Exception("请先校验并预览本次修改。");
    data.Save(checkedSpec,assetPath);host.Close();ReloadMine();Status("已加入我的库，既有模型未改变。");
   },true);
   Label(left,ai?"AI 建模  /  Codex":"参数预览",true);
   Place(left,new Border{Child=tiny,Background=Ink("#EDF3F7"),CornerRadius=new CornerRadius(7),Margin=new Thickness(0,0,0,10)});
   Validate();
   if(!ai){
     Label(left,"单位为 mm。右侧每一项代表一层沿 +Z 拉伸的轮廓。x、y 是截面中心，z 是起点，height 是长度。");
     Label(left,"round 圆柱（width 直径） · rect 矩形（width × depth） · hex 六角（width 对边） · slot 圆头（depth 大于 width）。hole 为中心孔直径。");
     Label(left,"代号使用大写字母数字且以字母开头。source 记录图号、供应商和假设。需确认各层接触，校验不会替你核实工程尺寸。附加的独立 CATPart 或 SLDPRT 请先去掉外部链接。");
   }else{
    var hint=Label(left,"手动连接本机 Codex，使用 ChatGPT 登录。发送时将联网，使用同一窗口的对话上下文。");
    var buttons=Place(left,new WrapPanel(),Dock.Bottom);
    var ask=Area();ask.Height=64;ask.ToolTip="例：按图纸生成一段 20×15、长 300 的导轨占位，列出需核对的尺寸。";Place(left,ask,Dock.Bottom);
    var share=Place(left,new CheckBox{Content="随问题发送右侧参数（不含作者和模型文件）",Margin=new Thickness(0,6,0,6)},Dock.Bottom);
    var tools=Place(left,new WrapPanel(),Dock.Bottom);
    var reply=Place(left,Area());reply.IsReadOnly=true;reply.Background=Ink("#F5F8FA");reply.Text="可询问选型依据，或附上尺寸图，要求生成库件定义。AI 返回的参数需要预览后手动保存。";
    Codex client=null;bool busy=false;int epoch=0;
    void Stop(){epoch++;client?.Dispose();client=null;busy=false;hint.Text="已断开，本次对话结束。";}
    host.Closed+=(s,e)=>Stop();
    async Task Run(bool connect){
      if(busy)return;int n=epoch;
      try{
       busy=true;
       if(connect){
        if(client!=null)return;
        cli=cli??Codex.Find();
        if(cli==null)throw new Exception("未找到 Codex，请点「选择程序」指定官方 codex.exe。");
        hint.Text="正在核对 ChatGPT 登录…";client=new Codex(cli);
        var check=client.Login();if(await Task.WhenAny(check,Task.Delay(18000))!=check)throw new TimeoutException("连接超时。");await check;
        if(n==epoch)hint.Text="已连接 ChatGPT · 本次窗口内连续对话，发送需要联网";
       }else{
        if(client==null||string.IsNullOrWhiteSpace(ask.Text))throw new Exception("请先连接并填写问题。");
        string text=ask.Text;
        if(share.IsChecked==true){var item=ReadDraft().Clone();item.Validate();item.author=null;item.asset=null;item.sw=false;text+="\n待评审参数："+Store.Json(item);}
        if(MessageBox.Show(host,"将通过本机 Codex 联网发送以下内容。请确认有权分享。"+(picture==null?"":"\n附图 "+picture)+"\n\n"+text.Substring(0,Math.Min(600,text.Length))+(text.Length>600?"…（完整参数见右侧）":""),"确认发送范围",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
        reply.Text="正在等待回答…";
        string result=await client.Ask(text,picture,t=>host.Dispatcher.BeginInvoke(new Action(()=>{if(n==epoch)reply.Text=t;})));
        if(n==epoch){reply.Text=result;ask.Clear();picture=null;hint.Text="回答已收到 · 方案需核对，附图已解除";}
       }
      }catch(Exception e){if(n==epoch){Stop();hint.Text=e.Message;}}
      finally{if(n==epoch)busy=false;}
    }
    Add(buttons,"连接",()=>_=Run(true));Add(buttons,"发送",()=>_=Run(false),true);Add(buttons,"停止",Stop);
    Add(buttons,"采用参数 →",()=>{
      var match=Regex.Match(reply.Text,@"(?is)"+"```"+@"(?:json)?\s*(\{.*?\})\s*"+"```");
      string source=match.Success?match.Groups[1].Value:reply.Text.Trim();
      var item=Store.Parse<Spec>(source);item.asset=null;item.sw=false;item.author=null;item.Validate();
      if(item.layers.Any(l=>l.top!=0||l.cut!=0||l.bore!="round"||l.shape=="profile"))throw new Exception("AI 仅接受基础拉伸轮廓与圆孔。");
      assetPath=null;Change(item);Validate();
    });
    Add(tools,"选择程序",()=>{if(busy)return;var dlg=new OpenFileDialog{Filter="官方 Codex|codex.exe"};if(dlg.ShowDialog(host)==true){Stop();cli=dlg.FileName;hint.Text="已选择 "+cli;}});
    Add(tools,"附尺寸图",()=>{if(busy)return;var dlg=new OpenFileDialog{Filter="尺寸图|*.png;*.jpg;*.jpeg"};if(dlg.ShowDialog(host)==true){picture=dlg.FileName;hint.Text="待发送附图 "+dlg.SafeFileName;}});
    Add(tools,"移除图",()=>{picture=null;hint.Text="已取消附图";});
    Add(tools,"复制提问",()=>{Clipboard.SetText(Codex.Rules+"\n"+ask.Text);hint.Text="已复制提问与格式要求，可在外部对话后粘贴定义。";});
   }
   host.ShowDialog();
 }
}
