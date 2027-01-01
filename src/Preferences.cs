using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Imaging;

partial class App {
 int refreshSeconds;
 double preferredWidth,maximumWidth;
 bool widePlayer;
 readonly Dictionary<string,Tuple<DateTime,Scan.Result>> sizes=
     new Dictionary<string,Tuple<DateTime,Scan.Result>>(StringComparer.OrdinalIgnoreCase);

 static readonly int[] times={0,5,10,20,30,60,120}, waits={170,0,350,600}, levels={45,0,10,25,50,75,100};
 static readonly string[] sorts={"Name","Size","Modified","Type"};
 static readonly Dictionary<string,int> limits=new Dictionary<string,int>{
  {"side",340},{"editor",2},{"fa",1},{"accent",3},{"compact",1},{"motion",1},{"start",4},{"max",1},{"split",1},{"noinfo",1},
  {"hidden",1},{"sort",3},{"desc",1},{"folders",1},{"wait",3},{"threads",2},{"nothumb",1},{"source",1},{"volume",6},{"bars",1}
 };
 Dictionary<string,int> prefs=limits.ToDictionary(x=>x.Key,x=>0);
 string custom="";
 bool On(string key){return prefs[key]!=0;}
 string T(string en,string fa){return On("fa")?fa:en;}
 string StartFolder(){
  if(!On("start"))return Dashboard;
  var paths=new[]{home,Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),Path.Combine(home,"Downloads"),Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),custom};
  var path=paths[prefs["start"]];return Directory.Exists(path)?path:home;
 }
 void ReadOptions(IEnumerable<string> lines){
  foreach(var line in lines){
   int n,max;int i=line.IndexOf('=');
   if(line.Length>2&&Path.IsPathRooted(line)){if(!pins.Contains(line))pins.Add(line);continue;}
   if(i<1)continue;string k=line.Substring(0,i),v=line.Substring(i+1);
   if(k=="custom"){if(Path.IsPathRooted(v))custom=v;continue;}
   if(!int.TryParse(v,out n)||n<0)continue;
   if(k=="refresh"&&times.Contains(n))refreshSeconds=n;
   if(k=="width"&&n>=260&&n<=10000)preferredWidth=n;
   if(limits.TryGetValue(k,out max)&&n<=max)prefs[k]=n;
  }
  hidden=On("hidden");info=!On("noinfo");delay.Interval=TimeSpan.FromMilliseconds(waits[prefs["wait"]]);
 }
 void Save(){
  string temp=null;
  try{
   Directory.CreateDirectory(config);var file=Path.Combine(config,"settings.txt");temp=file+"."+Guid.NewGuid().ToString("N");
   File.WriteAllLines(temp,new[]{dark?"dark":"light","refresh="+refreshSeconds,"width="+(int)preferredWidth,"custom="+custom}.Concat(prefs.Select(x=>x.Key+"="+x.Value)).Concat(pins));
   if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
  }catch(Exception e){Error(e);}finally{try{if(temp!=null&&File.Exists(temp))File.Delete(temp);}catch{}}
 }
 TimeSpan RefreshInterval(){return TimeSpan.FromSeconds(refreshSeconds==0?2:refreshSeconds);}
 void Settings(){
  var draft=new Dictionary<string,int>(prefs);draft["dark"]=dark?1:0;draft["refresh"]=Array.IndexOf(times,refreshSeconds);
  string path=custom;bool resetWidth=false;
  var w=new Window{Title=T("Talvori settings","تنظیمات Talvori"),Owner=win,Width=Math.Min(730,SystemParameters.WorkArea.Width-16),Height=Math.Min(590,SystemParameters.WorkArea.Height-18),
   WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,Background=B("Paper"),Foreground=B("Ink"),FontFamily=win.FontFamily};
  int section=0;
  Action draw=null;
  draw=()=>{
   bool fa=draft["fa"]==1;
   Func<string,string,string> tr=(en,ir)=>fa?ir:en;
   w.FlowDirection=fa?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
   var root=new DockPanel{Margin=new Thickness(22)};w.Content=root;
   var title=Text(tr("Settings","تنظیمات"),24);title.FontWeight=FontWeights.SemiBold;title.Margin=new Thickness(0,0,0,16);DockPanel.SetDock(title,Dock.Top);root.Children.Add(title);
   var footer=new DockPanel{Margin=new Thickness(0,18,0,0)};DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
   var nav=new StackPanel{Width=180};DockPanel.SetDock(nav,Dock.Left);root.Children.Add(nav);
   var labels=fa?new[]{"ظاهر و زبان","شروع برنامه","فایل‌ها و جست‌وجو","حجم و عملکرد","پیش‌نمایش","دربارهٔ برنامه"}:new[]{"Appearance","Startup","Files & search","Sizes & speed","Preview","About"};
   for(int i=0;i<labels.Length;i++){
    int j=i;var b=Btn(nav,new[]{"\uE790","\uE80F","\uE721","\uE9D2","\uE8A1","\uE946"}[i],labels[i],labels[i],()=>{section=j;draw();});
    b.Height=43;b.HorizontalContentAlignment=HorizontalAlignment.Left;Mark(b,i==section);
   }
   var body=new StackPanel{Margin=new Thickness(18,14,18,14)};
   root.Children.Add(new Border{Background=B("Rail"),CornerRadius=new CornerRadius(14),Margin=new Thickness(12,0,0,0),Child=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}});
   var h=Text(labels[section],18);h.FontWeight=FontWeights.SemiBold;h.Margin=new Thickness(0,0,0,10);body.Children.Add(h);
   Action<string> hint=s=>{var t=Text(s,13,"Muted");t.TextWrapping=TextWrapping.Wrap;t.Margin=new Thickness(0,9,0,9);body.Children.Add(t);};
   Action<string,string,string> check=(k,en,ir)=>{
    var c=new CheckBox{Style=(Style)win.Resources["Check"],Content=tr(en,ir),Foreground=B("Ink"),Margin=new Thickness(0,10,0,10),IsChecked=draft[k]==1};
    c.Click+=(s,e)=>draft[k]=c.IsChecked==true?1:0;body.Children.Add(c);
   };
   Action<string,string,string,string,string> list=(k,en,ir,opts,local)=>{
    var row=new DockPanel{Margin=new Thickness(0,7,0,7)};
    var c=new ComboBox{ItemsSource=tr(opts,local).Split('|'),SelectedIndex=draft[k],Width=176,Height=38,VerticalContentAlignment=VerticalAlignment.Center,Style=(Style)win.Resources["Choice"]};
    System.Windows.Automation.AutomationProperties.SetName(c,tr(en,ir));
    DockPanel.SetDock(c,Dock.Right);row.Children.Add(c);row.Children.Add(Text(tr(en,ir)));body.Children.Add(row);
    c.SelectionChanged+=(s,e)=>{if(c.SelectedIndex<0)return;draft[k]=c.SelectedIndex;if(k=="fa"||k=="start")draw();};
   };
   switch(section){
    case 0:
     list("fa","Language","زبان","English|فارسی","English|فارسی");
     list("dark","Theme","پوسته","Light|Dark","روشن|تیره");
     list("accent","Accent","رنگ تأکیدی","Jade|Ocean|Iris|Rose","یشمی|آبی|بنفش|رز");
     check("compact","Compact rows","ردیف‌های فشرده");check("motion","Reduce animations","کاهش حرکت‌ها");
     hint(tr("Restart Talvori after changing the interface language.","برای تغییر زبان محیط، برنامه را دوباره اجرا کنید."));break;
    case 1:
     list("start","Open at","پوشهٔ آغازین","Home|Desktop|Downloads|Documents|Choose folder","خانه|دسکتاپ|دانلودها|اسناد|انتخاب پوشه");
     if(draft["start"]==4){hint(path);Btn(body,"\uE8B7",tr("Browse…","انتخاب…"),path,()=>{
      var chosen=PickFolder(w,path,tr("Startup folder","پوشهٔ آغازین"));if(chosen!=null){path=chosen;draw();}
     });}
     check("max","Start maximized","شروع با پنجرهٔ بزرگ");check("split","Start in split view","شروع با دو پنل");check("noinfo","Hide inspector on launch","پنهان کردن جزئیات در شروع");break;
    case 2:
     list("sort","Sort by","مرتب‌سازی","Name|Size|Modified|Type","نام|حجم|تاریخ تغییر|نوع");
     check("desc","Descending order","ترتیب نزولی");check("folders","Keep folders first for every sort","نمایش پوشه‌ها در ابتدا برای همهٔ ترتیب‌ها");
     check("hidden","Show hidden and system items","نمایش موارد پنهان و سیستمی");
     list("wait","Search delay","تأخیر جست‌وجو","170 ms|Instant|350 ms|600 ms","۱۷۰ میلی‌ثانیه|فوری|۳۵۰ میلی‌ثانیه|۶۰۰ میلی‌ثانیه");
     hint(tr("Press Enter in search to include subfolders.","برای جست‌وجو در زیرپوشه‌ها Enter بزنید."));break;
    case 3:
     list("refresh","After changes","پس از تغییر","Manual · F5|5 s|10 s|20 s|30 s|60 s|120 s","دستی · F5|۵ ثانیه|۱۰ ثانیه|۲۰ ثانیه|۳۰ ثانیه|۶۰ ثانیه|۱۲۰ ثانیه");
     list("threads","Parallel scans per pane","اسکن هم‌زمان هر پنل","3|1|2","۳|۱|۲");
     check("bars","Hide size bars","پنهان کردن نوارهای حجم");
     hint(tr("F5 recalculates folder sizes. Choose one scan for slower disks. Linked folders are skipped.","F5 حجم پوشه‌ها را دوباره محاسبه می‌کند. برای دیسک کند یک اسکن انتخاب کنید. پیوندهای پوشه دنبال نمی‌شوند."));break;
    case 4:
     list("editor","Code files","فایل‌های کد","Ask once|Talvori Studio|System default","یک بار بپرس|استودیو|برنامهٔ پیش‌فرض");
     list("volume","Initial volume","صدای اولیه","45%|0%|10%|25%|50%|75%|100%","۴۵٪|۰٪|۱۰٪|۲۵٪|۵۰٪|۷۵٪|۱۰۰٪");
     check("source","Open HTML as source first","شروع پیش‌نمایش HTML با کد منبع");check("nothumb","Disable image thumbnails","غیرفعال کردن بندانگشتی تصاویر");
     CheckWidth(body,tr("Reset inspector width","بازنشانی عرض جزئیات"),resetWidth,v=>resetWidth=v);break;
    default:
     hint("Talvori   1.5.0   ·   Windows x64\n© 2026 Talvori");
     hint(tr("Settings and pins are stored on this PC.","تنظیمات و پوشه‌های سنجاق‌شده روی همین رایانه ذخیره می‌شوند."));
     Btn(body,"\uE82D",tr("Open guide","راهنمای برنامه"),"F1",Guide);break;
   }
   var save=Btn(footer,"",tr("Apply","اعمال"),"Enter",()=>{
    if(draft["start"]==4&&!Directory.Exists(path)){Dialog(w,w.Title,tr("Choose an available folder.","یک پوشهٔ در دسترس انتخاب کنید."),"OK",null);section=1;draw();return;}w.DialogResult=true;
   });save.IsDefault=true;save.Width=108;Mark(save,true);DockPanel.SetDock(save,Dock.Right);
   var cancel=Btn(footer,"",tr("Cancel","انصراف"),"Esc",()=>w.Close());cancel.IsCancel=true;cancel.Width=90;DockPanel.SetDock(cancel,Dock.Right);
   var reset=Btn(footer,"\uE777",tr("Restore defaults","تنظیمات پیش‌فرض"),"",()=>{foreach(var k in draft.Keys.ToArray())draft[k]=0;path="";resetWidth=true;draw();});reset.HorizontalAlignment=HorizontalAlignment.Left;
   FrameDialog(w);
  };
  draw();if(w.ShowDialog()!=true)return;
  bool reorder=draft["sort"]!=prefs["sort"]||draft["desc"]!=prefs["desc"];
  foreach(var k in limits.Keys)prefs[k]=draft[k];
  dark=draft["dark"]==1;refreshSeconds=times[draft["refresh"]];custom=On("start")&&prefs["start"]==4?path:"";
  hidden=On("hidden");if(resetWidth){preferredWidth=0;widePlayer=false;}
  delay.Interval=TimeSpan.FromMilliseconds(waits[prefs["wait"]]);Theme();Save();Layout();sizes.Clear();
  foreach(var t in tabs)foreach(var p in new[]{t.One,t.Two})if(p!=null){
   if(reorder){p.Sort=sorts[prefs["sort"]];p.Desc=On("desc");}
   p.Reload.Interval=RefreshInterval();if(t==tab)Load(p);
  }
  Preview();
 }
 void CheckWidth(StackPanel panel,string label,bool value,Action<bool> changed){
  var c=new CheckBox{Style=(Style)win.Resources["Check"],Content=label,IsChecked=value,Foreground=B("Ink"),Margin=new Thickness(0,10,0,10)};panel.Children.Add(c);c.Click+=(s,e)=>changed(c.IsChecked==true);
 }
 void Guide(){System.Diagnostics.Process.Start(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Guide.html"));}

 void ReloadSizes(){ReadDrives();sizes.Clear();Load(cur);}
 void RememberSize(Entry f,Scan.Result result){
  if(sizes.Count>=8192)sizes.Clear();
  sizes[f.Path]=Tuple.Create(f.Time,result);
 }
 void RestoreSize(Entry f){
  Tuple<DateTime,Scan.Result> item;
  if(sizes.TryGetValue(f.Path,out item)&&item.Item1==f.Time)ApplySize(f,item.Item2);
 }
 static bool ApplySize(Entry f,Scan.Result r){
  string note=r.errors+" inaccessible • "+r.links+" links skipped";
  bool changed=f.Bytes!=r.bytes||f.Files!=r.files||f.Note!=note;
  f.Bytes=r.bytes;f.Files=r.files;f.Partial=r.errors+r.links>0;f.Note=note;
  return changed;
 }
 void ResizeInfo(){
  double room=win.ActualWidth-Get<ColumnDefinition>("SideWidth").Width.Value;
  maximumWidth=Math.Max(286,room-(tab.Two==null?355:586));
  double width=widePlayer?Math.Min(win.ActualWidth*.55,780):
     preferredWidth>0?preferredWidth:Math.Min(345,Math.Max(286,win.ActualWidth*.25));
  Get<ColumnDefinition>("InfoWidth").Width=new GridLength(info&&!cur.Overview?Math.Max(286,Math.Min(width,maximumWidth)):0);
  Get<Thumb>("InfoGrip").Visibility=info&&!cur.Overview?Visibility.Visible:Visibility.Collapsed;
 }
 void SetupGrip(){
  var grip=Get<Thumb>("InfoGrip");
  var side=Get<Thumb>("SideGrip");
  // Translate only the handle during capture. Reflow the list once on release.
  foreach(var handle in new[]{grip,side}){
   bool left=handle==side;
   var transform=new System.Windows.Media.TranslateTransform();
   handle.RenderTransform=transform;
   double start=0,target=0,origin=0;
   Func<double> width=()=>Get<ColumnDefinition>(left?"SideWidth":"InfoWidth").ActualWidth;
   Action apply=()=>{if(left)prefs["side"]=(int)target;else{widePlayer=false;preferredWidth=target;}Layout();};
   handle.DragStarted+=(s,e)=>{start=target=width();origin=System.Windows.Input.Mouse.GetPosition(win).X;if(left)handle.Opacity=.65;};
   handle.DragDelta+=(s,e)=>{
    double delta=handle.IsDragging?System.Windows.Input.Mouse.GetPosition(win).X-origin:e.HorizontalChange;
    if(!handle.IsDragging)start=width();
    target=left?Math.Max(208,Math.Min(340,start+delta)):Math.Max(286,Math.Min(maximumWidth,start-delta));
    if(handle.IsDragging)transform.X=left?target-start:start-target;else apply();
   };
   handle.DragCompleted+=(s,e)=>{transform.X=0;if(left)handle.Opacity=0;if(!e.Canceled){apply();Save();}};
  }
  side.PreviewMouseDoubleClick+=(s,e)=>{prefs["side"]=0;Layout();Save();};
  grip.PreviewMouseDoubleClick+=(s,e)=>{e.Handled=true;preferredWidth=0;widePlayer=false;ResizeInfo();Save();};
 }
}

partial class Entry {
 [StructLayout(LayoutKind.Sequential,Pack=1,CharSet=CharSet.Unicode)]
 struct ShellInfo {
  public IntPtr handle;
  public int index;
  public uint attributes;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string name;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)] public string type;
 }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
 static extern IntPtr SHGetFileInfo(string path,uint attrs,out ShellInfo data,uint size,uint flags);
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
 static readonly SemaphoreSlim shellSlots=new SemaphoreSlim(2);
 BitmapSource shellIcon;
 bool requested;
 public BitmapSource ShellIcon{
  get{
   if(Thumb!=null)return null;
   if(!requested){requested=true;FetchIcon();}
   return shellIcon;
  }
 }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
 static extern uint GetPrivateProfileString(string section,string key,string fallback,System.Text.StringBuilder value,uint capacity,string file);
 BitmapSource LocalIcon(){
  string ini=System.IO.Path.Combine(Path,"desktop.ini");
  if(Link||!File.Exists(ini))return null;
  var value=new System.Text.StringBuilder(1024);
  if(GetPrivateProfileString(".ShellClassInfo","IconResource","",value,1024,ini)==0)
   GetPrivateProfileString(".ShellClassInfo","IconFile","",value,1024,ini);
  string name=System.Text.RegularExpressions.Regex.Replace(value.ToString(),@",\s*-?\d+\s*$","").Trim().Trim('"');
  name=Environment.ExpandEnvironmentVariables(name);
  if(!name.EndsWith(".ico",StringComparison.OrdinalIgnoreCase)||name.StartsWith(@"\"))return null;
  string file=System.IO.Path.GetFullPath(System.IO.Path.Combine(Path,name));
  if(file.StartsWith(@"\\")||new FileInfo(file).Length>4194304)return null;
  using(var stream=File.OpenRead(file)){
   var decoder=new IconBitmapDecoder(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
   var frame=decoder.Frames.OrderBy(x=>Math.Abs(x.PixelWidth-64)).First();
   frame.Freeze();return frame;
  }
 }
 async void FetchIcon(){
  await shellSlots.WaitAsync();
  try{
   shellIcon=await Task.Run(()=>{
    if(Dir){
     try{var local=LocalIcon();if(local!=null)return local;}catch{}
     if(!File.Exists(System.IO.Path.Combine(Path,"desktop.ini"))&&!Link)return null;
    }
    ShellInfo data;
    const uint iconFlag=0x100, linkOverlay=0x8000;
    uint flags=Ext==".lnk"||Ext==".url"?iconFlag|linkOverlay:iconFlag;
    if(SHGetFileInfo(Path,0,out data,(uint)Marshal.SizeOf(typeof(ShellInfo)),flags)==IntPtr.Zero||data.handle==IntPtr.Zero)return null;
    try{
     var icon=System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(data.handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
     icon.Freeze();return icon;
    }finally{DestroyIcon(data.handle);}
   });
   if(shellIcon!=null)Changed();
  }catch{}finally{shellSlots.Release();}
 }
}



