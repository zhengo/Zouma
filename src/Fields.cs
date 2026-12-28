using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Win32;
using System.IO;

partial class Desk {
 static FrameworkElement Form(Spec s,Action edited){
   var box=new StackPanel{Margin=new Thickness(1,0,10,0)};
   TextBlock Caption(string t)=>new TextBlock{Text=t,FontSize=12,Foreground=Ink("#52697B"),Margin=new Thickness(0,5,0,4)};
   void Row(Panel p,string key,string val,Action<string> set){
     var stack=new StackPanel{Margin=new Thickness(0,0,7,0)};p.Children.Add(stack);stack.Children.Add(Caption(key));
     var value=new TextBox{Text=val,Height=33,Padding=new Thickness(6,4,6,4)};stack.Children.Add(value);
     value.TextChanged+=(a,b)=>{set(value.Text);edited();};
   }
   System.Windows.Controls.Primitives.UniformGrid GridOf(Panel p,int cols){
    var g=new System.Windows.Controls.Primitives.UniformGrid{Columns=cols};p.Children.Add(g);return g;
   }
   Row(box,"中文名称 / 规格",s.name,t=>s.name=t);
   var tags=GridOf(box,2);Row(tags,"代号",s.code,t=>s.code=t.Trim().ToUpperInvariant());Row(tags,"标准 / 供应商型号",s.standard,t=>s.standard=t);
   Row(box,"来源与简化说明",s.source,t=>s.source=t);
   s.Defaults();
   var material=GridOf(box,3);
   Row(material,"材料",s.material,t=>s.material=t.Trim());
   Row(material,"密度 g/cm³",s.density.ToString(System.Globalization.CultureInfo.InvariantCulture),t=>{try{s.density=Number(t);}catch{s.density=double.NaN;}});
   Row(material,"指定单重 g（可空）",s.grams>0?s.grams.ToString(System.Globalization.CultureInfo.InvariantCulture):"",t=>{try{s.grams=string.IsNullOrWhiteSpace(t)?0:Number(t);}catch{s.grams=double.NaN;}});
   var layers=new StackPanel();box.Children.Add(layers);
   void Draw(){
     layers.Children.Clear();int ix=0;
     foreach(var layer in s.layers){
       var body=new StackPanel();
       var border=new Border{Background=Ink("#F0F5F8"),CornerRadius=new CornerRadius(6),Padding=new Thickness(10,7,5,12),Margin=new Thickness(0,12,0,0),Child=body};
       layers.Children.Add(border);
       var line=new DockPanel();
       var del=new Button{Content="移除此层",Padding=new Thickness(6,3,6,3),FontSize=11,IsEnabled=s.layers.Count>1,Background=Brushes.White};
       del.Click+=(a,b)=>{s.layers.Remove(layer);edited();Draw();};DockPanel.SetDock(del,Dock.Right);line.Children.Add(del);
       line.Children.Add(new TextBlock{Text="截面 "+(++ix)+"    /    mm",FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center});body.Children.Add(line);
       var g=GridOf(body,2);Row(g,"特征名称",layer.label,t=>layer.label=t);
       var pick=new StackPanel{Margin=new Thickness(0,0,7,0)};g.Children.Add(pick);pick.Children.Add(Caption("轮廓"));
       var opts=new Dictionary<string,string>{{"round","圆形"},{"rect","矩形"},{"hex","正六角"},{"slot","圆头长条"},{"profile","型材"}};
       var shape=new ComboBox{ItemsSource=opts,DisplayMemberPath="Value",SelectedValuePath="Key",SelectedValue=layer.shape,IsEnabled=layer.top==0&&layer.cut==0};
       pick.Children.Add(shape);shape.SelectionChanged+=(a,b)=>{layer.shape=(string)shape.SelectedValue;edited();Draw();};
       void Num(Panel dest,string label,double n,Action<double> apply)=>Row(dest,label,n.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture),v=>{try{apply(Number(v));}catch{apply(double.NaN);}});
       var size=GridOf(body,3);Num(size,layer.shape=="round"?"直径":"宽 / 对边",layer.width,n=>layer.width=n);
       if(layer.shape=="rect"||layer.shape=="slot"||layer.shape=="profile")Num(size,"截面纵深",layer.depth,n=>layer.depth=n);
       Num(size,"拉伸长度",layer.height,n=>layer.height=n);Num(size,layer.cut>0?"槽宽":"孔径（0 无孔）",layer.hole,n=>layer.hole=n);
       var pos=GridOf(body,3);Num(pos,"中心 X",layer.x,n=>layer.x=n);Num(pos,"中心 Y",layer.y,n=>layer.y=n);Num(pos,"起点 Z",layer.z,n=>layer.z=n);
       if(layer.top>0)Num(pos,"锥顶直径",layer.top,n=>layer.top=n);
       if(layer.cut>0)Num(pos,"凹槽深度",layer.cut,n=>layer.cut=n);
     }
     var add=new Button{Content="＋   追加截面",Margin=new Thickness(0,10,0,4),IsEnabled=s.layers.Count<48};
     layers.Children.Add(add);
     add.Click+=(a,b)=>{var last=s.layers.Last();s.layers.Add(new Layer{width=last.width,height=10,x=last.x,y=last.y,z=last.z+last.height});edited();Draw();};
   }
   Draw();
   return new ScrollViewer{Content=box,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
 }
}
