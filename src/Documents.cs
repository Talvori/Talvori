using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

partial class App {
 void DocumentPreview(Entry f,string text){
  bool markdown=f.In(".md .markdown");
  if(!markdown&&f.In(".txt .log .srt")){ShowText(text);return;}
  var card=new DockPanel();
  S("Info").Children.Add(new Border{Background=B("Rail"),BorderBrush=B("Edge"),BorderThickness=new Thickness(1),
   CornerRadius=new CornerRadius(12),Child=card,Padding=new Thickness(9)});
  var top=new DockPanel{Margin=new Thickness(2,0,2,8)};
  DockPanel.SetDock(top,Dock.Top);card.Children.Add(top);
  var modes=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(modes,Dock.Right);top.Children.Add(modes);
  var label=Text(markdown?"MD":f.Ext.TrimStart('.').ToUpperInvariant(),11,"Brand");
  label.FontWeight=FontWeights.Bold;top.Children.Add(label);
  var view=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  card.Children.Add(new Border{Child=view,Background=B("Paper"),CornerRadius=new CornerRadius(7),Padding=new Thickness(6,9,4,9)});
  card.SizeChanged+=(s,e)=>view.Height=Math.Min(550,Math.Max(270,card.ActualWidth*.94));
  view.Height=305;
  var excerpt=text.Substring(0,Math.Min(24000,text.Length));
  bool clipped=text.Length>excerpt.Length;
  Button read=null,source=null;
  Action<bool> show=reader=>{
   if(read!=null){Mark(read,reader);Mark(source,!reader);}
   var body=new StackPanel{Margin=new Thickness(7,2,7,4)};
   if(reader)ReadingView(body,excerpt);
   else CodeView(body,excerpt);
   if(clipped)body.Children.Add(Text("… Preview limited to 24,000 characters",11,"Muted"));
   view.Content=body;view.ScrollToTop();
  };
  if(markdown){
   read=Btn(modes,"","Read","Formatted text",()=>show(true));
   source=Btn(modes,"","Source","View original markup",()=>show(false));
  }
  show(read!=null);
 }
 void ReadingView(StackPanel body,string input){
  // Only create native text controls. Never navigate or load external resources.
  bool code=false;int count=0;
  foreach(var raw in input.Split('\n')){
   string line=raw.Trim();if(line.Length==0)continue;
   if(++count>180){body.Children.Add(Text("… See Source for more",12,"Muted"));break;}
   if(line.StartsWith("```")){code=!code;continue;}
   var heading=Regex.Match(line,@"^(#{1,6})\s+");
   bool quote=line.StartsWith("> ");
   int level=heading.Groups[1].Length;
   if(code)line=raw;
   else if(level>0)line=line.Substring(heading.Length);
   else if(quote)line=line.Substring(2);
   else line=Regex.Replace(line,@"^[-*+] ","•  ");
   var t=Text("",code?12:level==1?23:level==2?19:level>0?16:14,quote?"Brand":"Ink");
   t.TextWrapping=TextWrapping.Wrap;t.TextTrimming=TextTrimming.None;t.LineHeight=t.FontSize*1.48;
   t.Margin=new Thickness(0,count==1?0:level>0?15:code?0:7,0,0);
   if(level>0)t.FontWeight=FontWeights.SemiBold;
   if(!code&&(Regex.IsMatch(line,@"^[^\p{L}]*[\u0590-\u08ff]")))t.FlowDirection=FlowDirection.RightToLeft;
   if(code){t.FontFamily=new FontFamily("Consolas");t.Background=B("Rail");t.Text=line;}
   else{
    var parts=line.Split(new[]{"**"},33,StringSplitOptions.None);
    for(int i=0;i<parts.Length;i++)t.Inlines.Add(new Run(parts[i]){FontWeight=i%2==1?FontWeights.Bold:t.FontWeight});
   }
   body.Children.Add(t);
  }
  if(body.Children.Count==0)CodeView(body,input.Length==0?"No readable text. Select Source.":input);
 }
 void CodeView(StackPanel body,string content){
  var block=Text("",12.5);block.FontFamily=new FontFamily("Consolas");block.TextWrapping=TextWrapping.Wrap;
  block.TextTrimming=TextTrimming.None;block.LineHeight=19;
  int pos=0,n=0;
  foreach(Match token in Regex.Matches(content,@"(?m)<!--[\s\S]*?-->|//[^\n]*|""[^""\n]*""|'[^'\n]*'|</?[\w:-]+|\b(?:true|false|null|class|return|if|else|var|const|let|function|import|def|public|void|new|\d+)\b")){
   if(n++>=550)break;
   if(token.Index>pos)block.Inlines.Add(new Run(content.Substring(pos,token.Index-pos)));
   char c=token.Value[0];
   var brush=c=='/'||token.Value.StartsWith("<!--")?B("Muted"):c=='"'||c=='\''?Paint(dark?"#7ADCC5":"#087568"):B("Brand");
   block.Inlines.Add(new Run(token.Value){Foreground=brush});pos=token.Index+token.Length;
  }
  block.Inlines.Add(new Run(content.Substring(pos)));body.Children.Add(block);
 }
}
