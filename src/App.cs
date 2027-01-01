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
[assembly:System.Reflection.AssemblyTitle("Talvori")]
[assembly:System.Reflection.AssemblyProduct("Talvori")]
[assembly:System.Reflection.AssemblyCompany("Talvori")]
[assembly:System.Reflection.AssemblyCopyright("© 2026 Talvori")]
[assembly:System.Reflection.AssemblyVersion("1.5.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("1.5.0.0")]
partial class Entry:INotifyPropertyChanged {
 public BitmapSource Thumb{get;set;} public string Path,Ext; public bool Dir,Link,Hidden,Partial;  public long Bytes=-1,Files; public DateTime Time; public double Share; public int Width=132;public string Note="";
 public string Name {get;set;}
 public Entry(FileSystemInfo f){
 Path=f.FullName;Name=f.Name;Ext=f.Extension.ToLowerInvariant();Time=f.LastWriteTime;
 Dir=(f.Attributes&FileAttributes.Directory)!=0;Link=(f.Attributes&FileAttributes.ReparsePoint)!=0;Hidden=(f.Attributes&(FileAttributes.Hidden|FileAttributes.System))!=0;
 if(!Dir)Bytes=((FileInfo)f).Length;
 }
 string kind;
 public string Kind {get{return kind??(kind=Classify());}}
 string Classify(){
 if(Dir)return "Folders";
 if(In(".png .jpg .jpeg .bmp .gif .webp .ico .tiff .tif .heic .avif .jfif"))return "Images";
 if(In(".mp4 .mov .avi .wmv .mkv .webm .m4v .mpg"))return "Videos";
 if(In(".mp3 .wav .flac .aac .m4a .ogg .wma"))return "Audio";
 if(In(".zip .gz .7z .tar .rar .bz2"))return "Archives";
 if(In(".exe .msi .bat .cmd .lnk .appx"))return "Applications";
 if(In(".pdf .doc .docx .pptx .xlsx .txt .md .ipynb .rtf .csv .odt"))return "Documents";return "Other";}
 public bool In(string set){
  if(Ext.Length<2)return false;
  int i=0;
  while((i=set.IndexOf(Ext,i,StringComparison.Ordinal))>=0){
   int end=i+Ext.Length;
   if((i==0||set[i-1]==' ')&&(end==set.Length||set[end]==' '))return true;
   i++;
  }
  return false;
 }
 public string Color{get{switch(Kind){case "Images":return "#D37840";case "Videos":return "#9B63DB";case "Audio":return "#E06394";case "Archives":return "#D99136";case "Documents":return Ext==".pdf"?"#E75C58":"#4785DB";case "Applications":return "#6472DC";default:return "#8391AA";}}}

 internal bool ThumbPending,ThumbFailed;
 static readonly Dictionary<string,string> badges=new Dictionary<string,string>{
 {".py","35689BPy"},
 {".pyw","35689BPy"},
 {".md","33465DM↓"},
 {".markdown","33465DM↓"},
 {".js","AD7311JS"},
 {".mjs","AD7311JS"},
 {".cjs","AD7311JS"},
 {".ts","2472BCTS"},
 {".tsx","087E97⚛"},
 {".jsx","087E97⚛"},
 {".json","946125{ }"},
 {".jsonc","946125{ }"},
 {".html","D55128</>"},
 {".htm","D55128</>"},
 {".css","6640BE#"},
 {".scss","6640BE#"},
 {".sass","6640BE#"},
 {".xml","008679<>"},
 {".xaml","008679<>"},
 {".svg","008679<>"},
 {".cs","7044B8C#"},
 {".cpp","204E92C++"},
 {".hpp","204E92C++"},
 {".rs","AE4125Rs"},
 {".go","087E97Go"},
 {".java","BF4336Jv"},
 {".rb","B32846Rb"},
 {".php","6569ABphp"},
 {".ps1","245EAD>_"},
 {".psm1","245EAD>_"},
 {".sh","37455A$_"},
 {".bash","37455A$_"},
 {".bat","37455A$_"},
 {".cmd","37455A$_"},
 {".sql","157C91DB"},
 {".db","157C91DB"},
 {".sqlite","157C91DB"},
 {".yaml","586280⚙"},
 {".yml","586280⚙"},
 {".toml","586280⚙"},
 {".ini","586280⚙"},
 {".config","586280⚙"},
 {".env","586280⚙"},
 {".pdf","CE343DPDF"},
 {".doc","245BB7W"},
 {".docx","245BB7W"},
 {".xls","16754DX"},
 {".xlsx","16754DX"},
 {".ppt","C74728P"},
 {".pptx","C74728P"},
 {".csv","098368▦"},
 {".tsv","098368▦"},
 {".txt","526580TXT"},
 {".zip","A76514ZIP"},
 {".rar","A76514RAR"},
 {".7z","A765147Z"},
 {".gz","A76514GZ"},
 {".tar","A76514TAR"},
 };
 public string Badge{get{
 string v;if(badges.TryGetValue(Ext,out v))return v.Substring(6);
 if(Ext.Length<2)return "•";
 return Ext.Substring(1,Math.Min(4,Ext.Length-1)).ToUpperInvariant();
 }}
 public string BadgeColor{get{string v;return badges.TryGetValue(Ext,out v)?"#"+v.Substring(0,6):Color;}}
 public string Glyph{get{switch(Kind){case "Images":return "\uEB9F";case "Videos":return "\uE714";case "Audio":return "\uE8D6";case "Archives":return "\uE7B8";case "Applications":return "\uECAA";default:return "\uE8A5";}}}
 public Visibility FolderVis{get{return Dir&&ShellIcon==null?Visibility.Visible:Visibility.Collapsed;}}
 public Visibility FileVis{get{return Dir||Thumb!=null||ShellIcon!=null?Visibility.Collapsed:Visibility.Visible;}}
 public double Alpha{get{return Hidden?.56:1;}}
 public string Size{get{return Bytes<0?(Link?"Link":"…"):(Partial?"≥ ":"")+App.Size(Bytes);}}
 public string Modified{get{return Time.ToString("MMM d, yyyy",CultureInfo.InvariantCulture);}}
 public string Hint{get{return Path+"\n"+(Bytes>=0?Bytes.ToString("N0")+" bytes   ":"")+Time+(Partial?"\nPartial size • "+Note:Link?"\nLink target skipped":"");}}
 public GridLength DateWidth{get{return new GridLength(Width);}}
 public double Fraction{get{return Share;}}
 public Visibility Bar{get{return Share>0?Visibility.Visible:Visibility.Collapsed;}}
 public event PropertyChangedEventHandler PropertyChanged;
 public void Changed(){if(PropertyChanged!=null)PropertyChanged(this,new PropertyChangedEventArgs(""));}
}
class Pane{
 public bool Overview;
 public string Location{get{return Overview?App.Dashboard:Path;}}
 public ScrollViewer Cards;
 public string Path,Filter="All",Sort="Name",Search="";public bool Desc,Deep;
 public Stack<string> Back=new Stack<string>(),Next=new Stack<string>();
 public System.Collections.Concurrent.ConcurrentDictionary<string,byte> Dirty;public bool Tiles;public DockPanel Head;public Grid Frame;public ListBox List; public TextBlock Empty;public Button Label,Name,Size,Date; public List<Entry> All=new List<Entry>();
 public CancellationTokenSource Work;public FileSystemWatcher Watch;public int Pending,Errors;public bool Busy;public DispatcherTimer Reload;
 public Entry Selected{get{return List.SelectedItem as Entry;}}
 public Entry[] Selection{get{return List.SelectedItems.Cast<Entry>().ToArray();}}
 public void Stop(){if(Work!=null)Work.Cancel();if(Watch!=null)Watch.Dispose();Watch=null;Reload.Stop();}
}
class Tab{public Pane One,Two,Active;}
partial class App {
 Window win; List<Tab> tabs=new List<Tab>();Tab tab;Pane cur{get{return tab.Active;}}
 string home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
 string config=P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrbitExplorer");
 List<string> pins=new List<string>();bool dark,hidden,info=true,changing; Button galleryBtn,previewBtn,splitBtn,filterBtn;
 DispatcherTimer delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(170)};
 static SemaphoreSlim workers=new SemaphoreSlim(3);
 static string[] types={"All","Folders","Images","Videos","Audio","Documents","Archives","Applications","Other","Over 100 MiB","Over 1 GiB","Today","Last 7 days","Empty"};
 T Get<T>(string s) where T:class{return (T)win.FindName(s);}
 StackPanel S(string n){return Get<StackPanel>(n);}
 Brush B(string s){return (Brush)win.FindResource(s);}
 static Brush Paint(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
 public static string Size(long n){double x=n;int i=0;while(x>=1024&&i<6){x/=1024;i++;}return x.ToString("0.##",CultureInfo.InvariantCulture)+" "+new[]{"B","KiB","MiB","GiB","TiB","PiB","EiB"}[i];}
 static string Short(string p){return P.GetFileName(p)==""?p:P.GetFileName(p);}
 void Error(Exception e){Dialog(win,e.GetBaseException().Message.StartsWith("This location")?"Location unavailable":"Unable to complete action",e.GetBaseException().Message,"Got it",null);}
 void Safe(A a){try{a();}catch(Exception e){Error(e);}}
 bool Ask(string msg){return Dialog(win,L("Confirm action"),msg,L("Continue"),L("Cancel"));}
 TextBlock Text(string s,double size=13,string brush="Ink"){var t=new TextBlock{Text=s,FontSize=size};t.SetResourceReference(TextBlock.ForegroundProperty,brush);return t;}
 TextBlock Icon(string s,double size=16){return new TextBlock{Text=s,FontFamily=new FontFamily("Segoe Fluent Icons"),FontSize=size,VerticalAlignment=VerticalAlignment.Center};}
 Button Btn(Panel p,string glyph,string name,string tip,A action){
 var b=new Button{ToolTip=L(tip)};var line=new DockPanel{LastChildFill=true,VerticalAlignment=VerticalAlignment.Center};
 if(glyph!="")line.Children.Add(Icon(glyph));if(name!="")line.Children.Add(new TextBlock{Text=p==S("Places")||p!=null&&p.Parent==S("Info")||p==S("Tools")||p==S("Views")||p==S("Pins")&&tip=="Pin this location"?L(name):name,Margin=new Thickness(glyph==""?0:8,0,0,0),VerticalAlignment=VerticalAlignment.Center});
 b.Content=line;b.Click+=(s,e)=>Safe(action);if(p!=null)p.Children.Add(b);return b;}
 void Mark(Button b,bool on){b.SetResourceReference(Button.BackgroundProperty,on?"Tint":"Rail");if(!on)b.Background=Brushes.Transparent;b.SetResourceReference(Button.ForegroundProperty,on?"Brand":"Ink");}
 void Menu(FrameworkElement el,params object[] pairs){
 var m=new ContextMenu{MinWidth=196,MaxHeight=Math.Max(240,SystemParameters.WorkArea.Height-50)};for(int i=0;i<pairs.Length;i+=2){var act=(A)pairs[i+1];if(act==null){m.Items.Add(new Separator());continue;}var item=new MenuItem{Header=L((string)pairs[i]),Padding=new Thickness(8,6,12,6)};item.Click+=(s,e)=>Safe(act);m.Items.Add(item);}
 m.PlacementTarget=el;m.Placement=el==null?System.Windows.Controls.Primitives.PlacementMode.MousePoint:System.Windows.Controls.Primitives.PlacementMode.Bottom;m.IsOpen=true;}
 void Fade(UIElement e){if(!On("motion")&&SystemParameters.ClientAreaAnimation)e.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.48,1,TimeSpan.FromMilliseconds(160)));}
 void Theme(){
 string[] keys={"Ink","Muted","Paper","Rail","Edge","Tint","Brand"};
 string[] colors=dark?new[]{"#E6F4EF","#A0B9B2","#162C2B","#0D2121","#284341","#214D44","#80EBC3"}:new[]{"#142F2D","#566E69","#FFFFFF","#EEF4F1","#DCE8E3","#D6F4E8","#08735E"};
 win.Resources["RowHeight"]=On("compact")?34d:46d;
 int ix=prefs["accent"];
 if(ix>0){
  colors[6]=(dark?new[]{"","#94CBFF","#C5B8FF","#FFB5CA"}:new[]{"","#125CA3","#6742BA","#AC295F"})[ix];
  colors[5]=(dark?new[]{"","#193F60","#40345B","#5C2F44"}:new[]{"","#DCEEFF","#EDE7FF","#FFE2EC"})[ix];
 }
 for(int i=0;i<keys.Length;i++)win.Resources[keys[i]]=Paint(colors[i]);}
 static readonly Dictionary<string,string> words=new Dictionary<string,string>();
 void Localize(){
  if(!On("fa"))return;
  foreach(var pair in "Confirm action|تأیید عملیات;Continue|ادامه;Cancel|انصراف;Copying|در حال کپی;Moving|در حال انتقال;Deleting|در حال حذف;Paused|متوقف شده;Pause|توقف;Resume|ادامه;Cancel operation|لغو عملیات;Cancelling…|در حال لغو…;New file|فایل جدید;Rename|تغییر نام;Create ZIP|ساخت فایل ZIP;Extract to new folder|استخراج در پوشهٔ جدید;Edit|ویرایش;Pin|سنجاق;Cut     Ctrl+X|برش     Ctrl+X;Copy     Ctrl+C|کپی     Ctrl+C;Rename     F2|تغییر نام     F2;Show in Explorer|نمایش در اکسپلورر;Select all    Ctrl+A|انتخاب همه    Ctrl+A;Copy to other pane|کپی به پنل دیگر;New folder    Ctrl+Shift+N|پوشه جدید    Ctrl+Shift+N;Over 100 MiB|بیش از ۱۰۰ مگابایت;Over 1 GiB|بیش از ۱ گیگابایت;Gallery / details   Ctrl+G|گالری و جزئیات   Ctrl+G;Split view  F6|نمای دوپنلی  F6;Inspector  Alt+P|جزئیات  Alt+P;New tab  Ctrl+T|زبانهٔ جدید  Ctrl+T;Close tab|بستن زبانه;Minimize|کمینه;Maximize|بیشینه;Close|بستن;Back  Alt+Left|بازگشت  Alt+Left;Forward  Alt+Right|جلو  Alt+Right;Up  Alt+Up|پوشهٔ والد  Alt+Up;Refresh sizes  F5|محاسبهٔ دوباره  F5;Compare folders|مقایسه پوشه‌ها;Appearance • Switch light / dark|حالت روشن یا تیره;Space breakdown|تفکیک فضا;Largest items|بزرگ‌ترین موارد;Type|نوع;PLACES|مکان‌ها;PINNED|سنجاق‌شده;DRIVES|درایوها;Inspector|جزئیات;Search this folder|جست‌وجو در پوشه;Home|خانه;Desktop|دسکتاپ;Downloads|دانلودها;Documents|اسناد;Pictures|تصاویر;Music|موسیقی;Videos|ویدیوها;Recycle Bin|سطل بازیافت;Pin current folder|سنجاق پوشه;New|جدید;Filter|فیلتر;Name|نام;Size|حجم;Modified|تغییر یافته;Settings|تنظیمات;Compare folders…|مقایسه پوشه‌ها;Find duplicates here|یافتن فایل‌های تکراری;Show hidden items|نمایش موارد پنهان;Hide hidden items|پنهان کردن موارد مخفی;Pin folder|سنجاق پوشه;Open terminal|باز کردن ترمینال;Open in Explorer|نمایش در اکسپلورر;Light / dark|روشن / تیره;Shortcuts and search|میان‌برها و جست‌وجو;Open|باز کردن;Open in new tab|باز کردن در زبانهٔ جدید;Pin to sidebar|سنجاق به نوار کناری;Open with…|باز کردن با…;Copy path|کپی مسیر;Compress to ZIP|فشرده‌سازی ZIP;Move to Recycle Bin|انتقال به سطل بازیافت;Properties|ویژگی‌ها;Text file|فایل متنی;New folder|پوشهٔ جدید;Paste|چسباندن;Refresh|تازه‌سازی;Unpin|برداشتن سنجاق;Settings   Ctrl+,|تنظیمات   Ctrl+,;No matches|نتیجه‌ای نیست;This folder is empty|پوشه خالی است;Searching…|جست‌وجو…;More tools|ابزارهای بیشتر;Filter items|فیلتر موارد;All|همه;Folders|پوشه‌ها;Images|تصاویر;Archives|بایگانی‌ها;Audio|صدا;Other|سایر;Applications|برنامه‌ها;Today|امروز;Empty|خالی;Last 7 days|۷ روز اخیر".Split(';')){
   var p=pair.Split('|');words[p[0]]=p[1];
  }
  Translate(win);
 }
 void Translate(DependencyObject parent){
  foreach(var x in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>()){
   var label=x as TextBlock;if(label!=null&&!string.IsNullOrEmpty(label.Text))label.Text=L(label.Text);
   else Translate(x);
  }
 }
 string L(string key){string value;return key!=null&&words.TryGetValue(key,out value)?value:key;}
 void Side(){
 var places=S("Places");places.Children.Clear();
 Action<Panel,string,string,string> add=(p,g,n,path)=>{
 var b=Btn(p,g,n,path==Dashboard?L("Home"):path,()=>Go(cur,path));b.Height=37;b.HorizontalContentAlignment=HorizontalAlignment.Left;Mark(b,cur!=null&&path==cur.Location);
 if(p==S("Pins"))b.MouseRightButtonUp+=(s,e)=>Menu(null,"Unpin",(A)(()=>{pins.Remove(path);Save();Side();RedrawHome();}));};
 add(places,"\uE80F","Home",Dashboard);
 var folders=new[]{Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.MyDocuments,Environment.SpecialFolder.MyPictures,Environment.SpecialFolder.MyMusic,Environment.SpecialFolder.MyVideos};
 string[] names={"Desktop","Documents","Pictures","Music","Videos"},icons={"\uE7F4","\uE8A5","\uEB9F","\uE8D6","\uE714"};
 for(int i=0;i<folders.Length;i++){if(i==1)add(places,"\uE896","Downloads",P.Combine(home,"Downloads"));add(places,icons[i],names[i],Environment.GetFolderPath(folders[i]));}
 Btn(places,"\uE74D","Recycle Bin","Recycle Bin",Recycle).HorizontalContentAlignment=HorizontalAlignment.Left;
 var drives=S("Drives");drives.Children.Clear();foreach(var disk in disks){
 add(drives,"\uEDA2",disk.Label,disk.Path);
 var b=(Button)drives.Children[drives.Children.Count-1];
 b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
 DiskContent(b,disk,true);
 }
 var pinned=S("Pins");pinned.Children.Clear();foreach(var pin in pins)add(pinned,"\uE718",Short(pin),pin);
 if(!cur.Overview)Btn(pinned,"\uE710","Pin current folder","Pin this location",()=>Pin(cur.Path)).HorizontalContentAlignment=HorizontalAlignment.Left;
 }
 void Pin(string path){if(!pins.Contains(path,StringComparer.OrdinalIgnoreCase))pins.Add(path);Save();Side();RedrawHome();}
 void NewTab(string path){
 if(tab!=null){tab.One.Stop();if(tab.Two!=null)tab.Two.Stop();}
 tab=new Tab{One=Make()};tab.Active=tab.One;tabs.Add(tab);tab.One.Overview=path==Dashboard;tab.One.Path=tab.One.Overview?home:path;Mount();}
 void Switch(Tab t){if(tab==t)return;tab.One.Stop();if(tab.Two!=null)tab.Two.Stop();tab=t;Mount();}
 void CloseTab(Tab t){if(tabs.Count==1){win.Close();return;}closedFolders.Push(t.Active.Location);tabs.Remove(t);if(t==tab)Switch(tabs.Last());else Header();}
 void Mount(){
 Grid g=Get<Grid>("Panes");g.Children.Clear();g.Children.Add(tab.One.Frame);
 bool two=tab.Two!=null;Get<ColumnDefinition>("Second").Width=two?new GridLength(1,GridUnitType.Star):new GridLength(0);
 if(two){Grid.SetColumn(tab.Two.Frame,1);g.Children.Add(tab.Two.Frame);Load(tab.Two);}
 Load(tab.One);Focus(cur);Layout();Fade(g);}
 void Split(){
 if(tab.Two==null){tab.Two=Make();tab.Two.Path=cur.Path;tab.Two.Overview=cur.Overview;tab.Active=tab.Two;info=false;}
 else{tab.Two.Stop();tab.Two=null;tab.Active=tab.One;info=true;}Mount();}
 void Focus(Pane p){prefix="";tab.Active=p;changing=true;delay.Stop();Get<TextBox>("Query").Text=p.Search;changing=false;Header();Side();Layout();Stats();Preview();Mark(galleryBtn,p.Tiles);Mark(filterBtn,p.Filter!="All");}
 void Layout(){
 if(tab==null)return;bool two=tab.Two!=null;
 bool showSide=win.ActualWidth>=(two&&info?1090:1030);
 Get<System.Windows.Controls.Primitives.Thumb>("SideGrip").Visibility=showSide?Visibility.Visible:Visibility.Collapsed;
 Get<ColumnDefinition>("SideWidth").Width=new GridLength(showSide?Math.Min(win.ActualWidth-810,Math.Max(208,prefs["side"])):0);
 S("Tools").Visibility=cur.Overview?Visibility.Collapsed:Visibility.Visible;
 filterBtn.Visibility=galleryBtn.Visibility=previewBtn.Visibility=cur.Overview?Visibility.Collapsed:Visibility.Visible;
 Get<Border>("SearchBox").Width=Math.Min(370,Math.Max(243,win.ActualWidth*.25));
 Get<TextBlock>("Placeholder").Text=cur.Overview?T("Search user folder","جست‌وجوی پوشهٔ کاربر"):L("Search this folder");
 ResizeInfo();
 Get<TextBlock>("FolderTitle").Visibility=win.ActualWidth-Get<ColumnDefinition>("SideWidth").Width.Value-Get<ColumnDefinition>("InfoWidth").Width.Value<466?Visibility.Collapsed:Visibility.Visible;
 Mark(previewBtn,info);Mark(splitBtn,two);
 foreach(var p in new[]{tab.One,tab.Two})if(p!=null)p.Label.Visibility=two?Visibility.Visible:Visibility.Collapsed;}
 void Header(){
 Get<TextBlock>("FolderTitle").Text=Caption(cur);
 var panel=S("Tabs");panel.Children.Clear();foreach(var t in tabs){
 var line=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(2,0,2,0)};
 var b=Btn(line,"\uE8B7",Caption(t.Active),t.Active.Location,()=>Switch(t));b.MaxWidth=181;Mark(b,t==tab);
 b.MouseRightButtonUp+=(s,e)=>Menu(null,T("Duplicate tab","تکثیر زبانه"),(A)(()=>NewTab(t.Active.Location)),T("Close other tabs","بستن سایر زبانه‌ها"),(A)(()=>{Switch(t);foreach(var other in tabs.Where(x=>x!=t).ToArray())CloseTab(other);}),"Close tab",(A)(()=>CloseTab(t)));
 b.PreviewMouseDown+=(s,e)=>{if(e.ChangedButton==MouseButton.Middle){e.Handled=true;CloseTab(t);}};
 Btn(line,"","×","Close tab",()=>CloseTab(t));panel.Children.Add(line);if(t==tab)line.Loaded+=(s,e)=>line.BringIntoView();}
 var crumbs=S("Crumbs");crumbs.Children.Clear();if(cur.Overview)Btn(crumbs,"\uE80F",L("Home"),home,()=>Go(cur,home));var d=cur.Overview?null:new DirectoryInfo(cur.Path);var stack=new Stack<DirectoryInfo>();
 while(d!=null){stack.Push(d);d=d.Parent;}
 var parts=stack.ToList();int keep=win.ActualWidth<1150?2:4;
 for(int i=0;i<parts.Count;i++){if(parts.Count>keep&&i>0&&i<parts.Count-keep+1)continue;
 var dir=parts[i];if(i>0)crumbs.Children.Add(Text(parts.Count>keep&&i==parts.Count-keep+1?"…":"›",16,"Muted"));
 var b=Btn(crumbs,i==0?"\uEDA2":"",dir.Name,dir.FullName,()=>Go(cur,dir.FullName));b.MaxWidth=Math.Max(58,Math.Min(157,(win.ActualWidth-Get<ColumnDefinition>("SideWidth").Width.Value-550)/Math.Min(keep,parts.Count)));if(i==parts.Count-1)b.FontWeight=FontWeights.SemiBold;}
 foreach(var p in new[]{tab.One,tab.Two})if(p!=null){p.Label.Content=p.Overview?L("Home"):p.Path;p.Label.ToolTip=p.Path;Mark(p,p==cur);}
 win.Title=Caption(cur)+"  •  Talvori";}
 void Mark(Pane p,bool on){Mark(p.Label,on);}
 void Go(Pane p,string path,bool record=true){
 bool overview=path==Dashboard;if(overview)path=home;
 path=P.GetFullPath(Environment.ExpandEnvironmentVariables(path.Trim('"')));if(path.Length>P.GetPathRoot(path).Length)path=path.TrimEnd('\\');
 if(!D.Exists(path)){if(F.Exists(path)){Open(path);return;}throw new IOException("This location is unavailable. Check the drive connection and folder permissions.\n\n"+path);}
 if(record&&(p.Path!=path||p.Overview!=overview)){p.Back.Push(p.Location);p.Next.Clear();if(!overview)Visit(path);}
 p.Overview=overview;
 p.Path=path;p.Search="";p.Filter="All";p.Deep=false;p.All.Clear();p.List.ItemsSource=null;Load(p);Focus(p);Fade(p.Frame);}
 void History(bool back){var src=back?cur.Back:cur.Next;var dest=back?cur.Next:cur.Back;if(src.Count>0){var path=src.Peek();string prev=cur.Location;Go(cur,path,false);dest.Push(prev);src.Pop();}}
 void Up(){if(cur.Overview)return;var d=D.GetParent(cur.Path);if(d!=null)Go(cur,d.FullName);}
 static string FindCode(){
  var roots=new List<string>{
   P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs"),
   Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
   Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)};
  foreach(var root in roots){
   if(!P.IsPathRooted(root))continue;
   var file=P.Combine(root,"Microsoft VS Code","Code.exe");
   if(F.Exists(file))return file;
  }
  foreach(var item in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')){
   try{
    var bin=item.Trim().Trim('"');
    if(!P.IsPathRooted(bin)||!F.Exists(P.Combine(bin,"code.cmd")))continue;
    var file=P.GetFullPath(P.Combine(bin,"..","Code.exe"));
    if(F.Exists(file))return file;
   }catch(ArgumentException){}catch(IOException){}catch(NotSupportedException){}
  }
  return null;
 }
 readonly string codeExe=FindCode();
 ProcessStartInfo FolderTool(string input){
  string exe,args="";
  switch(input.Trim().ToLowerInvariant()){
   case "cmd":case "cmd.exe":exe=P.Combine(Environment.SystemDirectory,"cmd.exe");break;
   case "powershell":case "powershell.exe":exe=P.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");break;
   case "wt":case "wt.exe":exe=P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WindowsApps\wt.exe");args="-d .";break;
   case "code":case "code .":case "code.exe":
    if(codeExe==null)throw new IOException(On("fa")?"برنامهٔ VS Code پیدا نشد.":"VS Code was not found.");
    exe=codeExe;args=".";break;
   case "explorer":case "explorer.exe":exe=P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");args="\""+P.Combine(cur.Path,".")+"\"";break;
   default:return null;
  }
  return new ProcessStartInfo(exe,args){WorkingDirectory=cur.Path,UseShellExecute=false};
 }
 void SubmitLocation(string input){
  var start=FolderTool(input);
  if(start!=null){Process.Start(start);return;}
  var path=Environment.ExpandEnvironmentVariables(input.Trim().Trim('"'));
  if(path.Length==0)return;
  Go(cur,P.Combine(cur.Path,path));
 }
 void FolderButtons(Panel panel){
  var cmd=Btn(panel,"","","Command Prompt  Ctrl+Shift+P",()=>SubmitLocation("cmd"));
  cmd.Width=33;cmd.Padding=new Thickness(4,0,4,0);
  cmd.Content=new TextBlock{Text=">_",FontFamily=new FontFamily("Consolas"),FontWeight=FontWeights.Bold,FontSize=15};
  if(codeExe==null)return;
  var code=Btn(panel,"","","VS Code  Ctrl+Shift+K",()=>SubmitLocation("code"));
  code.Width=33;code.Padding=cmd.Padding;
  code.Content=new System.Windows.Shapes.Path{Data=Geometry.Parse("M1,5 L3,4 8,8 15,1 19,3 19,17 15,19 8,12 3,16 1,15 6,10 Z M10,10 L15,14 15,6 Z"),Fill=new SolidColorBrush(Color.FromRgb(24,146,224)),Width=17,Height=17,Stretch=Stretch.Uniform};
 }
 void Address(){var l=Get<TextBox>("Location");l.Visibility=Visibility.Visible;l.Text=cur.Path;l.Focus();l.SelectAll();}
 void Filters(){
 var items=new List<object>();foreach(var t in types){items.Add((cur.Filter==t?"✓  ":"    ")+L(t));items.Add((A)(()=>{cur.Filter=t;Mark(filterBtn,t!="All");Refresh(cur);}));}
 Menu(filterBtn,items.ToArray());}
 void Setup(){
 EventManager.RegisterClassHandler(typeof(TextBox),ContextMenuService.ContextMenuOpeningEvent,new ContextMenuEventHandler((sender,e)=>{
 var field=(TextBox)sender;
 if(field.ContextMenu!=null)return;
 e.Handled=true;
 var menu=new ContextMenu{MinWidth=164,PlacementTarget=field};
 Action<string,RoutedUICommand> command=(title,action)=>menu.Items.Add(new MenuItem{Header=title,Command=action,CommandTarget=field});
 if(!field.IsReadOnly){
 command(T("Undo","واگرد"),ApplicationCommands.Undo);command(T("Redo","بازگردانی"),ApplicationCommands.Redo);
 command(T("Cut","برش"),ApplicationCommands.Cut);
 }
 command(T("Copy","کپی"),ApplicationCommands.Copy);
 if(!field.IsReadOnly)command(L("Paste"),ApplicationCommands.Paste);
 command(L("Select all    Ctrl+A"),ApplicationCommands.SelectAll);
 menu.IsOpen=true;
 }));
 var p=S("WindowButtons");Btn(p,"\uE921","","Minimize",()=>win.WindowState=WindowState.Minimized);
 A max=()=>win.WindowState=win.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
 Btn(p,"\uE922","","Maximize",max);Btn(p,"\uE8BB","","Close",win.Close);
 Get<DockPanel>("TitleBar").MouseLeftButtonDown+=(s,e)=>{if(e.ClickCount==2)max();else if(e.LeftButton==MouseButtonState.Pressed)win.DragMove();};
 Btn(S("AddTab"),"\uE710","","New tab  Ctrl+T",()=>NewTab(cur.Location));
 Get<DockPanel>("TabArea").SizeChanged+=(s,e)=>Get<ScrollViewer>("TabScroll").MaxWidth=Math.Max(60,e.NewSize.Width-48);
 Get<ScrollViewer>("TabScroll").PreviewMouseWheel+=(s,e)=>{var sc=(ScrollViewer)s;sc.ScrollToHorizontalOffset(sc.HorizontalOffset-e.Delta);e.Handled=true;};p=S("Navigation");Btn(p,"\uE80F","","Home",()=>Go(cur,Dashboard));Btn(p,"\uE72B","","Back  Alt+Left",()=>History(true));Btn(p,"\uE72A","","Forward  Alt+Right",()=>History(false));Btn(p,"\uE74A","","Up  Alt+Up",Up);Btn(p,"\uE72C","","Refresh sizes  F5",()=>ReloadSizes());
 p=S("Tools");var create=Btn(p,"\uE710","New","Create a folder or file",()=>{});create.Click+=(s,e)=>Menu(create,"New folder    Ctrl+Shift+N",(A)(()=>Create(true)),"Text file",(A)(()=>Create(false)),"Markdown",(A)(()=>Create(false,"README.md")),"Python",(A)(()=>Create(false,"main.py")),"JSON",(A)(()=>Create(false,"data.json")),"HTML",(A)(()=>Create(false,"index.html")));create.Background=Paint("#08735E");create.Foreground=Brushes.White;create.Padding=new Thickness(15,0,15,0);create.FontWeight=FontWeights.SemiBold;
 Btn(p,"\uE8C6","","Cut  Ctrl+X",()=>Copy(true));Btn(p,"\uE8C8","","Copy  Ctrl+C",()=>Copy(false));Btn(p,"\uE77F","","Paste  Ctrl+V",Paste);Btn(p,"\uE8AC","","Rename  F2",Rename);Btn(p,"\uE74D","","Recycle  Delete",Delete);
 FolderButtons(S("Navigation"));
 p=S("Views");filterBtn=Btn(p,"\uE71C","Filter","Filter items",Filters);
 galleryBtn=Btn(p,"\uECA5","","Gallery / details   Ctrl+G",()=>Gallery(cur));splitBtn=Btn(p,"\uE89F","","Split view  F6",Split);previewBtn=Btn(p,"\uE8A1","","Inspector  Alt+P",TogglePreview);
 var more=Btn(p,"\uE712","","More tools",()=>{});more.Click+=(s,e)=>More(more);
 p=S("SideTools");Btn(p,"\uE8AB","","Compare folders",Compare).HorizontalContentAlignment=HorizontalAlignment.Left;
 Btn(p,"\uE793","","Appearance • Switch light / dark",()=>{dark=!dark;Theme();RedrawHome();Side();Save();Preview();}).HorizontalContentAlignment=HorizontalAlignment.Left;
 SetupGrip();
 Btn(p,"\uE713","","Settings   Ctrl+,",Settings).HorizontalContentAlignment=HorizontalAlignment.Left;
 Get<Button>("CloseInfo").Click+=(s,e)=>TogglePreview();
 Get<Border>("Address").MouseLeftButtonDown+=(s,e)=>Address();
 var l=Get<TextBox>("Location");l.LostKeyboardFocus+=(s,e)=>l.Visibility=Visibility.Collapsed;
 l.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;Safe(()=>SubmitLocation(l.Text));l.Visibility=Visibility.Collapsed;}if(e.Key==Key.Escape)l.Visibility=Visibility.Collapsed;};
 var q=Get<TextBox>("Query");q.TextChanged+=(s,e)=>{Get<TextBlock>("Placeholder").Visibility=q.Text==""?Visibility.Visible:Visibility.Collapsed;if(changing)return;delay.Stop();delay.Start();};
 delay.Tick+=(s,e)=>{delay.Stop();if(cur.Overview){if(q.Text=="")return;SearchHome(q,false);return;}cur.Search=q.Text;if(cur.Deep){cur.Deep=false;Load(cur);}else Refresh(cur);};
 q.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){delay.Stop();if(cur.Overview){SearchHome(q,true);return;}cur.Search=q.Text;cur.Deep=q.Text!="";Load(cur);}if(e.Key==Key.Escape){q.Clear();cur.List.Focus();}};
 Get<Button>("Clear").Click+=(s,e)=>q.Clear();
 win.SizeChanged+=(s,e)=>Layout();win.PreviewKeyDown+=Keys;
 win.PreviewTextInput+=JumpByName;
 var search=Get<Border>("SearchBox");
 search.MouseLeftButtonDown+=(s,e)=>{q.Focus();e.Handled=true;};
 q.GotKeyboardFocus+=(s,e)=>search.SetResourceReference(Border.BorderBrushProperty,"Brand");
 q.LostKeyboardFocus+=(s,e)=>search.SetResourceReference(Border.BorderBrushProperty,"Edge");
 win.ContentRendered+=(s,e)=>{if(disks.Count==0)ReadDrives();};
 win.PreviewMouseDown+=(s,e)=>{if(e.ChangedButton==MouseButton.XButton1||e.ChangedButton==MouseButton.XButton2){e.Handled=true;Safe(()=>History(e.ChangedButton==MouseButton.XButton1));}};win.Closed+=(s,e)=>{StoreVisits();foreach(var t in tabs){t.One.Stop();if(t.Two!=null)t.Two.Stop();}ResetPreview();};
 win.MouseDown+=(s,e)=>{if(e.ChangedButton==MouseButton.XButton1||e.ChangedButton==MouseButton.XButton2)Safe(()=>History(e.ChangedButton==MouseButton.XButton1));};
 }
 void TogglePreview(){if(cur.Overview)return;info=!info;Layout();Preview();}
 [STAThread]static void Main(string[] args){
 var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};var a=new App();
 try{using(var x=typeof(App).Assembly.GetManifestResourceStream("Main.xaml"))a.win=(Window)System.Windows.Markup.XamlReader.Load(x);
 a.win.Width=Math.Min(a.win.Width,SystemParameters.WorkArea.Width-30);a.win.Height=Math.Min(a.win.Height,SystemParameters.WorkArea.Height-30);
 System.Windows.Shell.WindowChrome.SetWindowChrome(a.win,new System.Windows.Shell.WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(5),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(10),UseAeroCaptionButtons=false});
 try{var lines=F.ReadAllLines(P.Combine(a.config,"settings.txt"));a.dark=lines.First()=="dark";a.ReadOptions(lines.Skip(1));}catch{}
 app.Resources=a.win.Resources;a.Theme();a.Localize();a.Setup();a.Smooth(a.win);
 using(var stream=typeof(App).Assembly.GetManifestResourceStream("mark.png")){var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=stream;b.EndInit();a.Get<Image>("Logo").Source=b;}
if(a.On("max"))a.win.WindowState=WindowState.Maximized;
a.win.Loaded+=(s,e)=>{if(a.tab==null)a.NewTab(args.Length>0&&D.Exists(args[0])?P.GetFullPath(args[0]):a.StartFolder());if(a.On("split")){a.Split();a.info=!a.On("noinfo");a.Preview();}a.Layout();};
 app.DispatcherUnhandledException+=(s,e)=>{e.Handled=true;a.Error(e.Exception);};app.Run(a.win);
 }catch(Exception ex){MessageBox.Show(ex.GetBaseException().Message,"Talvori");}
 }
}








