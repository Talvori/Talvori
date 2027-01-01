using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using W=System.Windows;
using F=System.IO.File;
using D=System.IO.Directory;
using P=System.IO.Path;
using A=System.Action;
using Forms=System.Windows.Forms;
partial class App{
 int version;MediaElement player;
 void ResetPreview(){if(widePlayer){widePlayer=false;ResizeInfo();}version++;ClosePage();if(progress!=null){progress.Stop();progress=null;}if(track!=null){track.Dispose();track=null;}if(player!=null){player.Close();player=null;}S("Info").Children.Clear();}
 TextBlock Line(string content,double size=13,string color="Muted",int margin=9){
 var t=Text(content,size,color);t.TextWrapping=TextWrapping.Wrap;t.Margin=new Thickness(0,margin,0,0);S("Info").Children.Add(t);return t;}
 void Field(string label,string val){
 var p=new DockPanel{Margin=new Thickness(0,11,0,0)};var l=Text(L(label),12,"Muted");l.Width=78;p.Children.Add(l);var t=Text(val,12.5);t.TextAlignment=TextAlignment.Right;t.ToolTip=val;p.Children.Add(t);S("Info").Children.Add(p);}
 StackPanel Actions(){var line=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,13,0,3)};S("Info").Children.Add(line);return line;}
 void Hero(string title,string sub,string glyph){
 var b=new Border{Height=156,CornerRadius=new CornerRadius(16),Background=(Brush)win.Resources["Summit"]};
 var g=new Grid();b.Child=g;
 var s=new StackPanel{Margin=new Thickness(17,15,14,12)};g.Children.Add(s);
 var ic=Icon(glyph,20);ic.Foreground=Brushes.White;s.Children.Add(ic);
 var t=Text(title,28);t.Foreground=Brushes.White;t.FontWeight=FontWeights.SemiBold;t.Margin=new Thickness(0,35,0,3);s.Children.Add(t);
 t=Text(sub,12.5);t.Foreground=Brushes.White;t.Opacity=.84;s.Children.Add(t);S("Info").Children.Add(b);}
 void Summary(Entry[] files,bool selected){
 var p=cur;long total=files.Sum(f=>Math.Max(0,f.Bytes));bool partial=files.Any(f=>f.Partial||f.Bytes<0)||p.Errors>0;
 Hero((partial?"≥ ":"")+Size(total),selected?files.Length+" selected":p.Deep?"Search results  •  totals may overlap":files.Length+LItems()+"  •  "+files.Count(f=>f.Dir)+" "+L("Folders"),selected?"\uE762":"\uEDA2");
 if(!selected&&p.Pending>0)Line("Calculating folder sizes…",12);
 if(p.Deep){Line("Nested items can appear inside parent totals. Open a folder for an individual breakdown.");return;}
 Line(L("Space breakdown"),15,"Ink",21).FontWeight=FontWeights.SemiBold;
 var groups=files.GroupBy(f=>f.Kind).Select(g=>new{Kind=g.Key,Bytes=g.Sum(f=>Math.Max(f.Bytes,0)),Color=g.First().Dir?"#38B697":g.First().Color}).OrderByDescending(g=>g.Bytes).ToList();
 var bar=new Grid{Height=12,Margin=new Thickness(0,14,0,4)};S("Info").Children.Add(bar);
 foreach(var group in groups){
 if(group.Bytes>0){bar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(group.Bytes,GridUnitType.Star)});var slice=new Border{CornerRadius=new CornerRadius(3),Background=Paint(group.Color),Margin=new Thickness(0,0,2,0)};Grid.SetColumn(slice,bar.ColumnDefinitions.Count-1);bar.Children.Add(slice);}
 if(group.Bytes<=0)continue;var row=new DockPanel{Margin=new Thickness(0,10,0,0)};row.Children.Add(new Border{Width=9,Height=9,Background=Paint(group.Color),CornerRadius=new CornerRadius(3),Margin=new Thickness(0,0,9,0)});row.Children.Add(Text(L(group.Kind),12.5));var value=Text(Size(group.Bytes),12.5,"Muted");value.HorizontalAlignment=HorizontalAlignment.Right;row.Children.Add(value);S("Info").Children.Add(row);}
 Line(L("Largest items"),15,"Ink",23).FontWeight=FontWeights.SemiBold;
 long peak=files.Select(x=>x.Bytes).DefaultIfEmpty(0).Max();
 foreach(var f in files.Where(x=>x.Bytes>0).OrderByDescending(x=>x.Bytes).Take(4)){
 var b=Btn(S("Info"),"","",f.Hint,()=>{p.List.SelectedItem=f;p.List.ScrollIntoView(f);});b.Padding=new Thickness(0);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
 var row=new DockPanel();var value=Text(f.Size,12,"Muted");value.Margin=new Thickness(10,0,0,0);DockPanel.SetDock(value,Dock.Right);row.Children.Add(value);row.Children.Add(Text(f.Name,12.5));
 var item=new Grid{Height=35};
 var meter=new Grid{Height=3,VerticalAlignment=VerticalAlignment.Bottom};
 double ratio=(double)f.Bytes/peak;
 meter.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(ratio,GridUnitType.Star)});
 meter.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1-ratio,GridUnitType.Star)});
 meter.Children.Add(new Border{Background=Paint(f.Dir?"#38B697":f.Color),CornerRadius=new CornerRadius(2)});
 item.Children.Add(meter);item.Children.Add(row);b.Height=40;b.Content=item;}
 }
 static BitmapImage Bitmap(Stream s){var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.DecodePixelWidth=1000;b.StreamSource=s;b.EndInit();b.Freeze();return b;}
 static string ReadText(string path,out Encoding enc){
 using(var stream=F.OpenRead(path))using(var r=new StreamReader(stream,new UTF8Encoding(false,true),true)){
 if(stream.Length>2097152)throw new IOException("Text preview limit is 2 MiB.");var text=r.ReadToEnd();enc=r.CurrentEncoding;if(text.Contains('\0'))throw new IOException("Binary content.");return text;}}
 void Edit(Entry f){
 Encoding enc;var stamp=F.GetLastWriteTimeUtc(f.Path);string original=ReadText(f.Path,out enc);
 var w=new Window{Owner=win,Title=f.Name+"   •   Talvori Studio",Width=960,Height=680,MinWidth=740,MinHeight=420,Background=B("Rail"),WindowStartupLocation=WindowStartupLocation.CenterOwner};
 w.Resources.MergedDictionaries.Add(win.Resources);
 var panel=new DockPanel{Margin=new Thickness(18)};w.Content=panel;
 var header=new DockPanel{Margin=new Thickness(0,0,0,12)};
 DockPanel.SetDock(header,Dock.Top);panel.Children.Add(header);
 var button=new Button{Content=T("Save   Ctrl+S","ذخیره   Ctrl+S"),Background=B("Brand"),Foreground=B("Paper"),Padding=new Thickness(18,0,18,0)};
 DockPanel.SetDock(button,Dock.Right);header.Children.Add(button);
 header.Children.Add(new Border{Background=Paint(f.BadgeColor),CornerRadius=new CornerRadius(8),Padding=new Thickness(12,6,12,6),Child=new TextBlock{Text=f.Badge,Foreground=Brushes.White,FontWeight=FontWeights.Bold}});
 var copy=new Button{Content=T("Save a copy","ذخیرهٔ کپی"),Margin=new Thickness(0,0,8,0)};
 DockPanel.SetDock(copy,Dock.Right);header.Children.Add(copy);
 var title=Text(f.Name,17);title.FontWeight=FontWeights.SemiBold;title.Margin=new Thickness(12,0,10,0);title.ToolTip=f.Path;header.Children.Add(title);
 var bar=new WrapPanel{Margin=new Thickness(0,0,0,9)};DockPanel.SetDock(bar,Dock.Top);panel.Children.Add(bar);
 var search=new WrapPanel{Visibility=Visibility.Collapsed,Margin=new Thickness(0,0,0,10)};DockPanel.SetDock(search,Dock.Top);panel.Children.Add(search);
 var footer=new DockPanel{Margin=new Thickness(4,11,4,0)};DockPanel.SetDock(footer,Dock.Bottom);panel.Children.Add(footer);
 var format=Text(enc.WebName.ToUpperInvariant()+"    ·    "+(original.Contains("\r\n")?"CRLF":"LF"),12,"Muted");
 DockPanel.SetDock(format,Dock.Right);footer.Children.Add(format);
 var status=Text("",12,"Muted");footer.Children.Add(status);
 bool markdown=f.In(".md .markdown"),notebook=f.Ext==".ipynb";
 var editor=new ICSharpCode.AvalonEdit.TextEditor{
  Text=original,ShowLineNumbers=true,LineNumbersForeground=B("Muted"),
  FontFamily=new FontFamily("Cascadia Mono, Consolas"),FontSize=15,Background=B("Paper"),Foreground=B("Ink"),
  WordWrap=markdown||f.Ext==".txt",Padding=new Thickness(5,6,8,6)
 };
 editor.TextArea.SelectionBrush=B("Tint");
 editor.TextArea.SelectionForeground=B("Brand");
 editor.TextArea.Caret.CaretBrush=B("Brand");
 editor.Options.ConvertTabsToSpaces=true;editor.Options.HighlightCurrentLine=true;
 var manager=ICSharpCode.AvalonEdit.Highlighting.HighlightingManager.Instance;
 string ext=notebook?".json":f.In(".ts .tsx .jsx .mjs .cjs")?".js":f.Ext;
 var syntax=manager.GetDefinitionByExtension(ext);
 if(syntax!=null){
  editor.SyntaxHighlighting=syntax;
  if(dark||markdown)editor.TextArea.TextView.LineTransformers.Add(new StudioInk(dark,markdown,B("Brand")));
 }
 copy.Click+=(s,e)=>Safe(()=>{
  var picker=new Microsoft.Win32.SaveFileDialog{OverwritePrompt=false,InitialDirectory=P.GetDirectoryName(f.Path),FileName=P.GetFileNameWithoutExtension(f.Name)+" - Copy"+f.Ext,DefaultExt=f.Ext,Filter="All files|*.*"};
  if(picker.ShowDialog(w)!=true)return;
  if(F.Exists(picker.FileName)){Dialog(w,"Talvori Studio",T("Choose a new name to save a copy.","برای ذخیرهٔ کپی نامی تازه انتخاب کنید."),"OK",null);return;}
  using(var stream=new FileStream(picker.FileName,FileMode.CreateNew,FileAccess.Write))
  using(var writer=new StreamWriter(stream,enc))writer.Write(editor.Text);
  Load(cur);
 });
 var canvas=new Grid();
 canvas.ColumnDefinitions.Add(new ColumnDefinition());
 var right=new ColumnDefinition{Width=new GridLength(0)};canvas.ColumnDefinitions.Add(right);
 canvas.Children.Add(editor);
 panel.Children.Add(new Border{Background=B("Paper"),BorderBrush=B("Edge"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Padding=new Thickness(10),Child=canvas});
 var reader=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Background=B("Rail"),Padding=new Thickness(15)};
 Grid.SetColumn(reader,1);canvas.Children.Add(reader);
 bool dirty=false;
 A update=()=>{
 int pos=editor.CaretOffset,line=editor.Document.GetLineByOffset(pos).LineNumber-1;
 if(line<0)return;
 status.Text=T("Line ","خط ")+(line+1)+T("    Column ","    ستون ")+(pos-editor.Document.GetLineByNumber(line+1).Offset+1)+"    ·    "+editor.SelectionLength+T(" selected"," انتخاب شده")+"    ·    "+editor.FontSize+" px";
 };
 editor.TextArea.Caret.PositionChanged+=(s,e)=>update();editor.TextArea.SelectionChanged+=(s,e)=>update();editor.Loaded+=(s,e)=>{editor.Focus();update();};
 editor.TextChanged+=(s,e)=>{if(!dirty){dirty=true;title.Text="●  "+f.Name;}};
 Action<Panel,string,A> tool=(host,label,action)=>{
 var b=new Button{Content=label};b.Click+=(s,e)=>action();host.Children.Add(b);
 };
 var find=new TextBox{Width=155,Height=32,ToolTip=T("Find","جست‌وجو")};
 var replacement=new TextBox{Width=155,Height=32,ToolTip=T("Replace with","جایگزین")};
 var result=Text("",12,"Brand");
 A open=()=>{search.Visibility=Visibility.Visible;if(editor.SelectionLength>0&&editor.SelectionLength<200)find.Text=editor.SelectedText;find.Focus();find.SelectAll();};
 A next=()=>{
 if(find.Text.Length==0){find.Focus();return;}
 string value=editor.Text;
 int i=value.IndexOf(find.Text,editor.SelectionStart+editor.SelectionLength,StringComparison.OrdinalIgnoreCase);
 if(i<0)i=value.IndexOf(find.Text,StringComparison.OrdinalIgnoreCase);
 result.Text=i<0?T("No match","پیدا نشد"):"";
 if(i>=0){editor.Select(i,find.Text.Length);editor.ScrollToLine(editor.Document.GetLineByOffset(i).LineNumber);}
 };
 search.Children.Add(find);tool(search,T("Next","بعدی"),next);search.Children.Add(replacement);
 tool(search,T("Replace","جایگزینی"),()=>{
 if(find.Text.Length>0&&string.Equals(editor.SelectedText,find.Text,StringComparison.OrdinalIgnoreCase)){
 int start=editor.SelectionStart;editor.SelectedText=replacement.Text;editor.Select(start+replacement.Text.Length,0);}
 next();});
 tool(search,T("Replace all","جایگزینی همه"),()=>{
  string needle=find.Text;if(needle.Length==0)return;
  string text=editor.Text;int start=0,index,count=0;
  var resultText=new StringBuilder();
  while((index=text.IndexOf(needle,start,StringComparison.OrdinalIgnoreCase))>=0){
   resultText.Append(text,start,index-start).Append(replacement.Text);start=index+needle.Length;count++;
  }
  if(count>0)editor.Document.Replace(0,text.Length,resultText.Append(text,start,text.Length-start).ToString());
  result.Text=count.ToString();
 });
 tool(search,"×",()=>{search.Visibility=Visibility.Collapsed;editor.Focus();});search.Children.Add(result);
 find.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;next();}};
 tool(bar,T("Find   Ctrl+F","جست‌وجو   Ctrl+F"),open);
 tool(bar,T("Undo","واگرد"),()=>editor.Undo());tool(bar,T("Redo","بازگردانی"),()=>editor.Redo());
 tool(bar,T("Wrap lines","شکستن خطوط"),()=>{editor.WordWrap=!editor.WordWrap;editor.Focus();});
 tool(bar,"RTL / LTR",()=>{editor.FlowDirection=editor.FlowDirection==FlowDirection.LeftToRight?FlowDirection.RightToLeft:FlowDirection.LeftToRight;editor.Focus();});
 tool(bar,"A−",()=>{editor.FontSize=Math.Max(10,editor.FontSize-1);update();});
 tool(bar,"A+",()=>{editor.FontSize=Math.Min(36,editor.FontSize+1);update();});
 var refresh=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(330)};
 A render=()=>{
  refresh.Stop();if(right.Width.Value==0)return;
  var body=new StackPanel();string value=editor.Text;
  if(notebook)NotebookView(body,value);
  else ReadingView(body,value.Substring(0,Math.Min(24000,value.Length)));
  if(!notebook&&value.Length>24000)body.Children.Add(Text("… 24,000 character preview",12,"Muted"));
  reader.Content=body;
 };
 if(markdown||notebook){
  refresh.Tick+=(s,e)=>render();
  editor.TextChanged+=(s,e)=>{refresh.Stop();if(right.Width.Value>0)refresh.Start();};
  w.Closed+=(s,e)=>refresh.Stop();
  Action<bool> split=show=>{right.Width=show?new GridLength(1,GridUnitType.Star):new GridLength(0);render();};
  tool(bar,T("Preview","پیش‌نمایش"),()=>split(right.Width.Value==0));split(true);
  if(markdown){
   Action<string,string> surround=(before,after)=>{
    int offset=editor.SelectionStart,length=editor.SelectionLength;
    editor.SelectedText=before+editor.SelectedText+after;editor.Select(offset+before.Length,length);editor.Focus();
   };
   tool(bar,"H1",()=>surround("# ",""));tool(bar,"B",()=>surround("**","**"));
   tool(bar,"</>",()=>surround("`","`"));tool(bar,"☐",()=>surround("- [ ] ",""));
  }
 }
 tool(bar,T("Go to line","رفتن به خط"),()=>{
  int line;if(int.TryParse(Prompt(T("Line","خط"),"1"),out line)&&line>0&&line<=editor.LineCount){
   editor.CaretOffset=editor.Document.GetLineByNumber(line).Offset;editor.ScrollToLine(line);editor.Focus();
  }
 });
 A focusMode=()=>{
  var visibility=header.IsVisible?Visibility.Collapsed:Visibility.Visible;
  header.Visibility=bar.Visibility=footer.Visibility=visibility;editor.Focus();
 };
 tool(bar,T("Focus   F11","تمرکز   F11"),focusMode);
 w.PreviewKeyDown+=(s,e)=>{
 if(e.Key==Key.F11){e.Handled=true;focusMode();}
 if(e.Key==Key.Escape&&!search.IsVisible&&!header.IsVisible){e.Handled=true;focusMode();}
 if((e.Key==Key.F||e.Key==Key.H)&&Keyboard.Modifiers==ModifierKeys.Control){e.Handled=true;open();}
 if(e.Key==Key.F3){e.Handled=true;if(search.IsVisible)next();else open();}
 if(e.Key==Key.Escape&&search.IsVisible){e.Handled=true;search.Visibility=Visibility.Collapsed;editor.Focus();}
 };
 A save=()=>Safe(()=>{
 string content=editor.Text;if(!original.Contains("\r\n"))content=content.Replace("\r\n","\n");
 if((F.GetAttributes(f.Path)&(FileAttributes.ReparsePoint|FileAttributes.ReadOnly))!=0)throw new IOException("Read-only or linked file. Use an external editor.");string temp=P.Combine(P.GetDirectoryName(f.Path),".talvori-"+Guid.NewGuid().ToString("N")+".tmp");try{using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write)){byte[] data=enc.GetBytes(content),bom=enc.GetPreamble();output.Write(bom,0,bom.Length);output.Write(data,0,data.Length);output.Flush(true);}using(var fs=new FileStream(f.Path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
 if(F.GetLastWriteTimeUtc(f.Path)!=stamp||fs.Length>2097152)throw new IOException("File changed outside Talvori. Copy your edits before reopening.");
 using(var read=new StreamReader(fs,enc,true,4096,true))if(read.ReadToEnd()!=original)throw new IOException("File changed externally.");
 F.Replace(temp,f.Path,null);}}finally{if(F.Exists(temp))F.Delete(temp);} original=content;stamp=F.GetLastWriteTimeUtc(f.Path);dirty=false;title.Text=f.Name;Load(cur);});
 button.Click+=(s,e)=>save();w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.S&&Keyboard.Modifiers==ModifierKeys.Control){e.Handled=true;save();}};
 w.Closing+=(s,e)=>{if(dirty&&editor.Text!=original)e.Cancel=!Dialog(w,"Discard changes?","Your edits have not been saved.","Discard","Keep editing");};FrameDialog(w);Smooth(w);w.ShowDialog();}
 async void Preview(){
 if(rebinding)return;ResetPreview();if(!info||cur.Overview)return;int v=version;var p=cur;var host=S("Info");var selected=p.Selection;
 if(selected.Length!=1){Summary(selected.Length==0?p.List.Items.Cast<Entry>().ToArray():selected,selected.Length>0);return;}
 var f=selected[0];Fade(host);bool edit=false;
 try{
 if(f.Dir)Hero(f.Size,f.Link?"Link target not scanned":f.Bytes<0?"Calculating…":f.Files.ToString("N0")+" files inside","\uE8B7");
 else{
 await Task.Delay(95);if(v!=version)return;
 if(f.Link){Hero(f.Size,"Link target skipped",f.Glyph);}else if(f.Kind=="Images"){
 var b=await Task.Run(()=>{using(var s=F.OpenRead(f.Path))return Bitmap(s);});if(v!=version)return;
 var im=new Image{Source=b,MaxHeight=288,Stretch=Stretch.Uniform};host.Children.Add(new Border{Child=im,CornerRadius=new CornerRadius(11),Padding=new Thickness(6),Background=B("Rail")});
 using(var file=F.OpenRead(f.Path)){var frame=BitmapFrame.Create(file,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);Field("Resolution",frame.PixelWidth+" × "+frame.PixelHeight);Field("Depth",frame.Format.BitsPerPixel+" bits per pixel");}
 var buttons=Actions();int rot=0;Btn(buttons,"\uE7AD","Rotate view","Rotate preview only",()=>{rot=(rot+90)%360;im.LayoutTransform=new RotateTransform(rot);});
 }else if(f.Kind=="Videos"||f.Kind=="Audio"){
 Player(f,v);
 }else if(f.Ext==".pdf"){
 var doc=await Pdf.Load(f.Path);if(v!=version)return;var im=new Image{MaxHeight=360};host.Children.Add(im);
 uint num=0;int render=0;var line=Actions();var label=Text("Page 1");
 A draw=async ()=>{try{int id=++render;label.Text=(num+1)+" / "+doc.PageCount;var data=await Pdf.Page(doc,num);if(v==version&&id==render)using(var s=new MemoryStream(data))im.Source=Bitmap(s);}catch(Exception ex){if(v==version)Line(ex.Message);}};
 Btn(line,"\uE76B","","Previous page",()=>{if(num>0){num--;draw();}});line.Children.Add(label);Btn(line,"\uE76C","","Next page",()=>{if(num+1<doc.PageCount){num++;draw();}});draw();
 }else if(f.In(".zip .docx .pptx .xlsx .odt")){
 string content=await Task.Run(()=>Office(f));if(v!=version)return;ShowText(content);
 }else if(f.In(".html .htm .xhtml")){
 WebPreview(f,v);edit=f.Bytes<=2097152;
 }else if(Notes(f)||Code(f)||f.Ext==".rtf"||f.Ext==""){
 string content=await Task.Run(()=>{Encoding enc;return ReadText(f.Path,out enc);});if(v!=version)return;if(f.Ext==".ipynb"){var body=new StackPanel();host.Children.Add(body);NotebookView(body,content);}else DocumentPreview(f,content);Field("Lines",(content.Count(c=>c=='\n')+1).ToString("N0"));Field("Characters",content.Length.ToString("N0"));edit=true;
 }else Hero(f.Ext.TrimStart('.').ToUpperInvariant(),f.Size,f.Glyph);
 }
 }catch(Exception ex){if(v!=version)return;Line("Preview unavailable. "+ex.GetBaseException().Message,12);}
 if(v!=version)return;var name=Line(f.Name,17,"Ink",16);name.FontWeight=FontWeights.SemiBold;
 var actions=Actions();var open=Btn(actions,"\uE8A7","Open","Open",()=>Open(f.Path));Mark(open,true);
 if(edit)Btn(actions,"\uE70F","Edit","Edit text",()=>Edit(f));else if(f.Dir)Btn(actions,"\uE718","Pin","Pin to sidebar",()=>Pin(f.Path));
 Btn(actions,"\uE8C8","","Copy path",()=>Clipboard.SetText(f.Path));
 Field("Size",f.Bytes<0?f.Size:f.Bytes.ToString("N0")+" bytes");Field("Type",f.Dir?"Folder":f.Ext);Field("Modified",f.Time.ToString("g"));if(f.Partial)Line("Partial size • "+f.Note);Line(P.GetDirectoryName(f.Path),12);
 }
 void ShowText(string s){var box=new TextBox{IsReadOnly=true,Height=265,TextWrapping=TextWrapping.Wrap,VerticalContentAlignment=VerticalAlignment.Top,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,FontFamily=new FontFamily("Consolas"),FontSize=12.5,Padding=new Thickness(10),Text=s.Length>24000?s.Substring(0,24000)+"\n…":s};box.SetResourceReference(TextBox.BackgroundProperty,"Rail");S("Info").Children.Add(box);}
 static string Office(Entry f){
 using(var z=ZipFile.OpenRead(f.Path)){
 if(f.Ext==".zip")return z.Entries.Count+" entries\n\n"+string.Join("\n",z.Entries.Take(180).Select(e=>e.FullName+"   "+Size(e.Length)));
 var sb=new StringBuilder();foreach(var e in z.Entries.Where(x=>Regex.IsMatch(x.FullName,@"^(word/document|ppt/slides/slide\d+|xl/sharedStrings|xl/worksheets/sheet1|content)\.xml$")).Take(20)){
 using(var stream=e.Open())using(var r=System.Xml.XmlReader.Create(stream,new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,MaxCharactersInDocument=8000000})){
 while(r.Read()&&sb.Length<24000){if(r.NodeType==System.Xml.XmlNodeType.Text)sb.Append(r.Value+" ");if(r.NodeType==System.Xml.XmlNodeType.EndElement&&(r.LocalName=="p"||r.LocalName=="row"||r.LocalName=="si"))sb.AppendLine();}}}
 return sb.ToString();}
 }
}



