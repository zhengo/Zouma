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
   var host=new Window{Title=ai?Ui.T("AIModeling"):Ui.T("EditPart"),Owner=w,Width=1010,Height=708,MinWidth=850,MinHeight=560,Background=Brushes.White,FontFamily=w.FontFamily,FontSize=13,Foreground=w.Foreground,WindowStartupLocation=WindowStartupLocation.CenterOwner,Resources=w.Resources};
   var grid=new Grid{Margin=new Thickness(19),Background=Brushes.White};host.Content=new Border{Background=Brushes.White,Child=grid};grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition());
   var left=new DockPanel{Margin=new Thickness(0,0,12,0)};grid.Children.Add(left);
   var right=new DockPanel{Margin=new Thickness(12,0,0,0)};Grid.SetColumn(right,1);grid.Children.Add(right);
   T Place<T>(DockPanel p,T el,Dock pos=Dock.Top)where T:UIElement{DockPanel.SetDock(el,pos);p.Children.Add(el);return el;}
   TextBlock Label(DockPanel p,string t,bool big=false)=>Place(p,new TextBlock{Text=t,Style=(Style)w.Resources[big?"Head":"Hint"],Margin=new Thickness(0,0,0,9)});
   Button Add(Panel box,string t,Action fn,bool primary=false){
    var b=new Button{Content=t,Margin=new Thickness(0,4,7,4),Padding=new Thickness(10,7,10,7)};if(primary)b.Style=(Style)w.Resources["Primary"];
    b.Click+=(s,e)=>{try{fn();}catch(Exception ex){MessageBox.Show(host,ex.Message,Ui.T("ZOUMA151"));}};box.Children.Add(b);return b;
   }
   TextBox Area()=>new TextBox{Height=double.NaN,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalContentAlignment=VerticalAlignment.Top,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
   Label(right,Ui.T("PartDefinition"),true);
   var desc=Label(right,Ui.T("EditTheCodeNameAndDimensions"));
   var bar=Place(right,new WrapPanel(),Dock.Bottom);var attach=Place(right,new WrapPanel(),Dock.Bottom);
   var formBox=Place(right,new ContentControl{VerticalContentAlignment=VerticalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Stretch});
   var json=Area();json.FontFamily=new FontFamily("Consolas, Microsoft YaHei UI");
   bool raw=false;Spec draft=null;
   var tiny=new Viewport3D{Height=ai?142:320,ClipToBounds=true};var pv=new Preview(tiny);
   Spec checkedSpec=null;string checkedText=null;
   void Change(Spec item){
    draft=item.Clone();json.Text=Pretty(draft);checkedText=null;
    formBox.Content=raw?(FrameworkElement)json:Form(draft,()=>{checkedText=null;desc.Text=Ui.T("ChangesPendingSelectValidatePreviewTo");});
   }
   Change(basis??Template());
   Spec ReadDraft(){if(raw)return Store.Parse<Spec>(json.Text);draft.Validate();json.Text=Pretty(draft);return draft;}
   Spec Validate(){
    var part=ReadDraft();if(part==null)throw new Exception(Ui.T("EnterPartData"));
    if(part.asset!=null&&(basis?.asset!=part.asset||basis.sw!=part.sw))throw new Exception(Ui.T("UseAttachPartToSelectA"));
    if(basis?.asset!=null&&part.asset==basis.asset&&assetPath==null&&Store.Json(basis.layers)!=Store.Json(part.layers))throw new Exception(Ui.T("DetachTheFixedModelBeforeChanging"));
    part.Validate();pv.Render(part,true);checkedSpec=part;checkedText=json.Text;
    desc.Text=(assetPath!=null?Ui.T("Attachment")+Path.GetFileName(assetPath):part.asset!=null?Ui.T("NativeFileEnvelopeOnly"):Ui.T("Validated")+part.layers.Count+Ui.T("Sections"))+"   /   "+part.name;
    return part;
   }
   Add(attach,Ui.T("AttachPart"),()=>{var d=new OpenFileDialog{Filter=Ui.T("StandalonePartCATPartSLDPRT")};if(d.ShowDialog(host)==true){assetPath=d.FileName;checkedText=null;desc.Text=Ui.T("Selected")+d.SafeFileName+Ui.T("CheckPreviewDimensions");}});
   Add(attach,Ui.T("Detach"),()=>{var item=ReadDraft();item.asset=null;item.sw=false;assetPath=null;Change(item);checkedText=null;desc.Text=Ui.T("UsingSectionParameters");});
   Add(attach,Ui.T("RailTemplate"),()=>{Change(Template());assetPath=null;Validate();});
   Add(bar,Ui.T("ValidatePreview"),()=>Validate());
   Add(bar,Ui.T("FormJSON"),()=>{var item=ReadDraft();item.Validate();raw=!raw;Change(item);Validate();});
   Add(bar,Ui.T("SaveRevision"),()=>{
    if(checkedText!=json.Text||checkedSpec==null)throw new Exception(Ui.T("ValidateAndPreviewTheChangesFirst"));
    data.Save(checkedSpec,assetPath);host.Close();ReloadMine();Status(Ui.T("SavedToMyLibraryExistingModels"));
   },true);
   Label(left,ai?Ui.T("AIModelingCodex"):Ui.T("ParameterPreview"),true);
   Place(left,new Border{Child=tiny,Background=Ink("#EDF3F7"),CornerRadius=new CornerRadius(7),Margin=new Thickness(0,0,0,10)});
   Validate();
   if(!ai){
     Label(left,Ui.T("DimensionsInMmEachSectionExtrudes"));
     Label(left,Ui.T("RoundUsesDiameterRectUsesWidth"));
     Label(left,Ui.T("UseUppercaseLettersAndDigitsStarting"));
   }else{
    var hint=Label(left,Ui.T("ConnectToLocalCodexWithChatGPT"));
    var buttons=Place(left,new WrapPanel(),Dock.Bottom);
    var ask=Area();ask.Height=64;ask.ToolTip=Ui.T("ExampleDraftA2015Rail");Place(left,ask,Dock.Bottom);
    var share=Place(left,new CheckBox{Content=Ui.T("SendPartParametersWithoutAuthorOr"),Margin=new Thickness(0,6,0,6)},Dock.Bottom);
    var tools=Place(left,new WrapPanel(),Dock.Bottom);
    var reply=Place(left,Area());reply.IsReadOnly=true;reply.Background=Ink("#F5F8FA");reply.Text=Ui.T("AskAboutPartSelectionOrAttach");
    Codex client=null;bool busy=false;int epoch=0;
    void Stop(){epoch++;client?.Dispose();client=null;busy=false;hint.Text=Ui.T("DisconnectedConversationEnded");}
    host.Closed+=(s,e)=>Stop();
    async Task Run(bool connect){
      if(busy)return;int n=epoch;
      try{
       busy=true;
       if(connect){
        if(client!=null)return;
        cli=cli??Codex.Find();
        if(cli==null)throw new Exception(Ui.T("CodexNotFoundUseChooseApp"));
        hint.Text=Ui.T("CheckingChatGPTSignIn");client=new Codex(cli);
        var check=client.Login();if(await Task.WhenAny(check,Task.Delay(18000))!=check)throw new TimeoutException(Ui.T("ConnectionTimedOut"));await check;
        if(n==epoch)hint.Text=Ui.T("ConnectedToChatGPTSendingUsesThe");
       }else{
        if(client==null||string.IsNullOrWhiteSpace(ask.Text))throw new Exception(Ui.T("ConnectAndEnterYourQuestionFirst"));
        string text=ask.Text;
        if(share.IsChecked==true){var item=ReadDraft().Clone();item.Validate();item.author=null;item.asset=null;item.sw=false;text+=Ui.T("ParametersForReview")+Store.Json(item);}
        if(!Ui.Confirm(host,Ui.T("LocalCodexWillSendTheFollowing")+(picture==null?"":Ui.T("Drawing")+picture)+"\n\n"+text.Substring(0,Math.Min(600,text.Length))+(text.Length>600?Ui.T("FullParametersOnTheRight"):""),Ui.T("ConfirmDataSharing")))return;
        reply.Text=Ui.T("WaitingForAReply");
        string result=await client.Ask(text,picture,t=>host.Dispatcher.BeginInvoke(new Action(()=>{if(n==epoch)reply.Text=t;})));
        if(n==epoch){reply.Text=result;ask.Clear();picture=null;hint.Text=Ui.T("ReplyReceivedVerifyTheResultDrawing");}
       }
      }catch(Exception e){if(n==epoch){Stop();hint.Text=e.Message;}}
      finally{if(n==epoch)busy=false;}
    }
    Add(buttons,Ui.T("Connect312"),()=>_=Run(true));Add(buttons,Ui.T("Send"),()=>_=Run(false),true);Add(buttons,Ui.T("Stop"),Stop);
    Add(buttons,Ui.T("UseParameters"),()=>{
      var match=Regex.Match(reply.Text,@"(?is)"+"```"+@"(?:json)?\s*(\{.*?\})\s*"+"```");
      string source=match.Success?match.Groups[1].Value:reply.Text.Trim();
      var item=Store.Parse<Spec>(source);item.asset=null;item.sw=false;item.author=null;item.Validate();
      if(item.layers.Any(l=>l.top!=0||l.cut!=0||l.bore!="round"||l.shape=="profile"))throw new Exception(Ui.T("AIDraftsSupportBasicExtrusionsAnd"));
      assetPath=null;Change(item);Validate();
    });
    Add(tools,Ui.T("ChooseApp"),()=>{if(busy)return;var dlg=new OpenFileDialog{Filter=Ui.T("OfficialCodexCodexExe")};if(dlg.ShowDialog(host)==true){Stop();cli=dlg.FileName;hint.Text=Ui.T("Selected319")+cli;}});
    Add(tools,Ui.T("AttachDrawing"),()=>{if(busy)return;var dlg=new OpenFileDialog{Filter=Ui.T("DrawingPngJpgJpeg")};if(dlg.ShowDialog(host)==true){picture=dlg.FileName;hint.Text=Ui.T("PendingDrawing")+dlg.SafeFileName;}});
    Add(tools,Ui.T("Remove"),()=>{picture=null;hint.Text=Ui.T("DrawingRemoved");});
    Add(tools,Ui.T("CopyPrompt"),async ()=>{hint.Text=Ui.T(await CopyText.Try(Codex.Rules+"\n"+ask.Text)?"PromptAndFormatCopiedPasteThe":"CopyBusy");});
   }
   host.ShowDialog();
 }
}
