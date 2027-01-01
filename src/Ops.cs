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

 readonly Stack<string> closedFolders=new Stack<string>();
 void RestoreFolder(){
 while(closedFolders.Count>0){
 string path=closedFolders.Pop();
 if(path==Dashboard||D.Exists(path)){NewTab(path);return;}
 }
 Dialog(win,L("New tab  Ctrl+T"),T("No closed folders available.","پوشهٔ بسته‌شده‌ای در دسترس نیست."),"OK",null);
 }
 void FrameDialog(Window w){
 bool resize=w.ResizeMode==ResizeMode.CanResize||w.ResizeMode==ResizeMode.CanResizeWithGrip;
 if(System.Windows.Shell.WindowChrome.GetWindowChrome(w)==null)System.Windows.Shell.WindowChrome.SetWindowChrome(w,new System.Windows.Shell.WindowChrome{
 CaptionHeight=0,ResizeBorderThickness=new Thickness(resize?5:0),GlassFrameThickness=new Thickness(0),UseAeroCaptionButtons=false});
 var body=(UIElement)w.Content;w.Content=null;
 var root=new DockPanel();
 var bar=new DockPanel{Background=B("Rail"),Height=42,FlowDirection=FlowDirection.LeftToRight};
 DockPanel.SetDock(bar,Dock.Top);root.Children.Add(bar);
 var close=Btn(null,"\uE8BB","","Close",w.Close);DockPanel.SetDock(close,Dock.Right);bar.Children.Add(close);
 A toggle=()=>w.WindowState=w.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
 if(resize){var max=Btn(null,"\uE922","","Maximize",toggle);DockPanel.SetDock(max,Dock.Right);bar.Children.Add(max);}
 var logo=new Image{Source=Get<Image>("Logo").Source,Width=22,Margin=new Thickness(14,0,9,0)};bar.Children.Add(logo);
 var label=Text(w.Title,13);label.FontWeight=FontWeights.SemiBold;bar.Children.Add(label);
 bar.MouseLeftButtonDown+=(o,e)=>{if(e.ClickCount==2&&resize)toggle();else if(e.LeftButton==MouseButtonState.Pressed)w.DragMove();};
 root.Children.Add(body);
 w.Content=new Border{BorderBrush=B("Edge"),BorderThickness=new Thickness(1),Child=root};
 }
 string PickFolder(Window owner,string start,string title){
 var w=new Window{Owner=owner,Title=title,Width=690,Height=525,MinWidth=490,MinHeight=350,Background=B("Paper"),WindowStartupLocation=WindowStartupLocation.CenterOwner};
 var root=new DockPanel{Margin=new Thickness(16)};w.Content=root;
 var nav=new DockPanel{Margin=new Thickness(0,0,0,12)};DockPanel.SetDock(nav,Dock.Top);root.Children.Add(nav);
 var path=new TextBox{Height=35};
 var foot=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
 DockPanel.SetDock(foot,Dock.Bottom);root.Children.Add(foot);
 var note=Text("",12,"Muted");DockPanel.SetDock(note,Dock.Bottom);root.Children.Add(note);
 var side=new StackPanel();var scroll=new ScrollViewer{Content=side,Width=156,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
 root.Children.Add(scroll);
 var list=new ListBox{Background=B("Rail"),BorderThickness=new Thickness(0),Padding=new Thickness(6)};
 list.ItemTemplate=(DataTemplate)win.Resources["FolderChoice"];list.SelectedValuePath="Path";ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);root.Children.Add(list);
 string current=null,chosen=null;int version=0;
 Action<string> visit=async dest=>{
 int ticket=++version;list.ItemsSource=null;current=null;note.Text=T("Loading…","در حال بارگذاری…");
 try{
 string full=P.GetFullPath(Environment.ExpandEnvironmentVariables(dest.Trim('"')));
 path.Text=full;
 var showHidden=hidden;var dirs=await Task.Run(()=>D.EnumerateDirectories(full).Where(x=>showHidden||(F.GetAttributes(x)&FileAttributes.Hidden)==0).OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase).ToArray());
 if(ticket!=version)return;current=full;
 list.ItemsSource=dirs.Select(child=>new {Path=child,Name=P.GetFileName(child)}).ToArray();
 note.Text=dirs.Length+"   "+L("Folders");
 }catch(Exception ex){if(ticket==version)note.Text=ex.Message;}
 };
 Btn(nav,"\uE74A","","Up  Alt+Up",()=>{if(current!=null){var parent=D.GetParent(current);if(parent!=null)visit(parent.FullName);}});
 Btn(nav,"\uE72A","",L("Open"),()=>visit(path.Text));nav.Children.Add(path);
 foreach(var folder in new[]{home,cur.Path,Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)}.Concat(pins).Concat(DriveInfo.GetDrives().Select(d=>d.Name)).Distinct(StringComparer.OrdinalIgnoreCase)){
 var b=Btn(side,"\uE8B7",Short(folder),folder,()=>visit(folder));b.HorizontalContentAlignment=HorizontalAlignment.Left;
 }
 A enter=()=>{if(list.SelectedValue!=null)visit((string)list.SelectedValue);};
 list.MouseDoubleClick+=(s,e)=>{if(ItemsControl.ContainerFromElement(list,e.OriginalSource as DependencyObject)!=null)enter();};
 list.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;enter();}};
 path.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;visit(path.Text);}};
 Btn(foot,"",L("Cancel"),"Esc",w.Close).IsCancel=true;
 var ok=Btn(foot,"\uE73E",T("Choose folder","انتخاب پوشه"),title,()=>{
 if(current==null||path.Text!=current){visit(path.Text);return;}
 chosen=list.SelectedValue as string??current;w.DialogResult=true;
 });Mark(ok,true);
 w.Closed+=(s,e)=>version++;FrameDialog(w);visit(string.IsNullOrEmpty(start)?cur.Path:start);
 return w.ShowDialog()==true?chosen:null;
 }
 void PickTransfer(bool move){
 var files=cur.Selection.Select(f=>f.Path).ToArray();if(files.Length==0)return;
 string dest=PickFolder(win,cur.Path,move?T("Move to…","انتقال به…"):T("Copy to…","کپی در…"));
 if(dest!=null)Transfer(files,dest,move);
 }
 void SelectInverse(){
 var before=new HashSet<Entry>(cur.Selection);
 var after=cur.List.Items.Cast<Entry>().Where(x=>!before.Contains(x)).ToArray();
 rebinding=true;
 try{cur.List.UnselectAll();foreach(var x in after)cur.List.SelectedItems.Add(x);}
 finally{rebinding=false;Stats();Preview();}
 }
 void Details(){
 var files=cur.Selection;if(files.Length==0)return;
 var f=files[0];
 string message=files.Length==1?f.Path+"\n\n"+L("Type")+"    "+L(f.Kind)+"   "+f.Ext+"\n"+L("Size")+"    "+f.Size+
 "\n"+T("Created","ایجاد")+"    "+F.GetCreationTime(f.Path).ToString("g")+"\n"+L("Modified")+"    "+f.Time.ToString("g")+"\n"+T("Attributes","ویژگی‌ها")+"    "+F.GetAttributes(f.Path):
 files.Length+T(" selected"," انتخاب شده")+"\n"+T("Files only","فقط فایل‌ها")+"    "+Size(files.Where(x=>!x.Dir).Sum(x=>Math.Max(0L,x.Bytes)))+"\n\n"+
 string.Join("\n",files.GroupBy(x=>x.Kind).Select(g=>L(g.Key)+"    "+g.Count()));
 if(Dialog(win,L("Properties"),message,T("Copy details","کپی مشخصات"),L("Close")))Clipboard.SetText(message);
 }
 void RenameMany(){
 var files=cur.List.Items.Cast<Entry>().Where(new HashSet<Entry>(cur.Selection).Contains).ToArray();
 string stem=Prompt(T("Batch rename · base name","تغییر نام گروهی · نام پایه"),"Item");if(stem==null)return;
 var targets=new List<string>();var sources=new HashSet<string>(files.Select(x=>x.Path),StringComparer.OrdinalIgnoreCase);
 for(int i=0;i<files.Length;i++){
 var f=files[i];string dir=P.GetDirectoryName(f.Path);
 for(var d=D.GetParent(f.Path);d!=null;d=d.Parent)if(sources.Contains(d.FullName))throw new IOException(T("Select parents or children separately.","پوشه و محتوای آن را جدا انتخاب کنید."));
 Target(dir,stem);
 string target=Target(dir,stem+" ("+(i+1)+")"+(f.Dir?"":P.GetExtension(f.Name)));
 if(F.Exists(target)||D.Exists(target))throw new IOException(target+" — "+T("Already exists","موجود است"));
 targets.Add(target);
 }
 if(!Ask(string.Join("\n",files.Select((x,i)=>x.Name+"   →   "+P.GetFileName(targets[i])))))return;
 int done=0;
 try{for(;done<files.Length;done++){
 var f=files[done];if(f.Dir)D.Move(f.Path,targets[done]);else F.Move(f.Path,targets[done]);
 }}catch(Exception ex){throw new IOException(done+" / "+files.Length+"\n"+ex.Message);}
 finally{Load(cur);}
 }
 static bool Notes(Entry f){return f.In(".txt .md .markdown .ipynb .log");}
 static bool Code(Entry f){
  return f.In(".json .xml .yaml .yml .ini .csv .js .jsx .ts .tsx .css .py .cs .cpp .c .h .java .go .rs .sql .ps1 .bat .cmd .svg .toml .srt .config .xaml .sh .php .rb .vue .mjs .cjs .jsonc .env .scss .sass .hpp .swift .kt .dart .lua .tsv .psm1 .bash .gradle .gitignore .tex .html .htm .xhtml .csproj .fs .r .vb .pl .jsx .psd1");
 }
 void Open(string path){
  if(D.Exists(path)){Go(cur,path);return;}
  var file=new Entry(new FileInfo(path));
  if(!file.Link&&(Notes(file)||Code(file))){
   if(Code(file)&&!On("editor")){
    bool external=false;
    bool studio=Dialog(win,"Talvori Studio",T("Where should code files open? You can change this in Settings › Preview. Your default app may run scripts.","فایل‌های کد کجا باز شوند؟ در تنظیمات پیش‌نمایش قابل تغییر است. برنامهٔ پیش‌فرض ممکن است اسکریپت را اجرا کند."),"Talvori Studio",T("System default","پیش‌فرض سیستم"),()=>external=true);
    if(!studio&&!external)return;
    prefs["editor"]=studio?1:2;Save();
   }
   if(Notes(file)||prefs["editor"]==1){
    if(file.Bytes<=2097152){Edit(file);return;}
    if(!Dialog(win,"Talvori Studio",T("Over the 2 MiB editor limit. Open with the system default?","حجم بیش از ۲ مگابایت است. با برنامهٔ پیش‌فرض باز شود؟"),L("Open"),L("Cancel")))return;
   }
  }
  Process.Start(new ProcessStartInfo(path){UseShellExecute=true});
 }
 void Context(){
 var f=cur.Selected;if(f==null){Menu(null,"New folder",(A)(()=>Create(true)),"Paste",(A)Paste,"Refresh",(A)ReloadSizes,"Pin this folder",(A)(()=>Pin(cur.Path)),"Open terminal",(A)Terminal,"Open in Explorer",(A)(()=>Process.Start("explorer.exe","\""+cur.Path+"\"")));return;}
 var m=new List<object>{"Open",(A)(()=>Open(f.Path))};
 m.AddRange(new object[]{T("Copy to…","کپی در…"),(A)(()=>PickTransfer(false)),T("Move to…","انتقال به…"),(A)(()=>PickTransfer(true))});
 if(f.Dir)m.AddRange(new object[]{"Open in new tab",(A)(()=>NewTab(f.Path)),"Pin to sidebar",(A)(()=>Pin(f.Path))});
 else m.AddRange(new object[]{T("Pin to sidebar","سنجاق به نوار کناری"),(A)(()=>Pin(f.Path)),"Open with…",(A)(()=>OpenWith(f))});
 if(!f.Dir&&!f.Link&&(Notes(f)||Code(f)))m.AddRange(new object[]{"Talvori Studio",(A)(()=>Edit(f))});
 if(cur.Selection.Length==1){
  m.AddRange(new object[]{T("Create shortcut","ساخت میان‌بر"),(A)(()=>Shortcut(f))});
  if(!f.Link)m.AddRange(new object[]{T("Attributes","ویژگی‌ها"),(A)(()=>FileFlags(f))});
  if(!f.Dir&&!f.Link)m.AddRange(new object[]{"SHA-256",(A)(()=>Checksum(f))});
 }
 if(f.Ext==".zip")m.AddRange(new object[]{"Extract to new folder",(A)Extract});
 if(tab.Two!=null)m.AddRange(new object[]{"Copy to other pane",(A)(()=>Transfer(cur.Selection.Select(x=>x.Path).ToArray(),(cur==tab.One?tab.Two:tab.One).Path,false))});
 m.AddRange(new object[]{"",null,"Cut     Ctrl+X",(A)(()=>Copy(true)),"Copy     Ctrl+C",(A)(()=>Copy(false)),"Copy path",(A)(()=>Clipboard.SetText(string.Join(Environment.NewLine,cur.Selection.Select(x=>x.Path)))),"Rename     F2",(A)Rename,"Compress to ZIP",(A)Zip,"Move to Recycle Bin",(A)Delete,"",null,"Show in Explorer",(A)(()=>Process.Start("explorer.exe","/select,\""+f.Path+"\"")),"Properties",(A)Details,T("Permissions","مجوزها"),(A)(()=>Permissions(f)),T("Windows properties","ویژگی‌های ویندوز"),(A)(()=>Properties(f.Path))});
 Menu(null,m.ToArray());}
 void More(Button b){Menu(b,"Recycle Bin",(A)Recycle,T("Invert selection   Ctrl+I","وارون کردن انتخاب   Ctrl+I"),(A)SelectInverse,T("Select none","لغو انتخاب"),(A)(()=>cur.List.UnselectAll()),T("Reopen folder   Ctrl+Shift+T","بازگشایی پوشه   Ctrl+Shift+T"),(A)RestoreFolder,T("Sort by type","مرتب‌سازی بر اساس نوع")+Arrow(cur,"Type"),(A)(()=>{cur.Desc=cur.Sort=="Type"&&!cur.Desc;cur.Sort="Type";Refresh(cur);}),"Settings",(A)Settings,"Compare folders…",(A)Compare,"Find duplicates here",(A)Duplicates,"Select all    Ctrl+A",(A)(()=>cur.List.SelectAll()),hidden?"Hide hidden items":"Show hidden items",(A)(()=>{hidden=!hidden;prefs["hidden"]=hidden?1:0;Save();Load(tab.One);if(tab.Two!=null)Load(tab.Two);}),"Pin folder",(A)(()=>Pin(cur.Path)),"Open terminal",(A)Terminal,"Open in Explorer",(A)(()=>Process.Start("explorer.exe","\""+cur.Path+"\"")),"Light / dark",(A)(()=>{dark=!dark;Theme();RedrawHome();Side();Save();Preview();}),"Shortcuts and search",(A)(()=>Dialog(win,L("Shortcuts and search"),"Ctrl+T / W   New / close tab\nCtrl+L   Path    •    Ctrl+F   Search\nEnter in search    Include subfolders\next:pdf    type:image    >50mb    <1gb    -exclude\nCtrl+G   Gallery    •    F6   Split    •    Alt+P   Inspector\nCtrl+Shift+N   New folder    •    F2   Rename\nF5   Refresh sizes    •    Ctrl+H   Hidden files\nDrag to copy, Shift+drag to move.\n≥ means unreadable items or skipped links.\nSize bars are relative to the largest item.","OK",null)));}
 void Terminal(){SubmitLocation("powershell");}
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Exec{public int cb,mask;public IntPtr hwnd;public string verb,file,parameters,dir;public int show;public IntPtr instance,id,cls,key;public uint hot;public IntPtr icon,process;}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern bool ShellExecuteEx(ref Exec e);
 void Properties(string path){var e=new Exec{cb=Marshal.SizeOf(typeof(Exec)),mask=12,verb="properties",file=path,show=1};if(!ShellExecuteEx(ref e))throw new IOException("Properties unavailable.");}
 void Copy(bool cut){if(cur.Selected==null)return;var data=new DataObject();data.SetData(DataFormats.FileDrop,cur.Selection.Select(x=>x.Path).ToArray());data.SetData("Preferred DropEffect",new MemoryStream(BitConverter.GetBytes(cut?2:1)));Clipboard.SetDataObject(data,true);}
 void Paste(){var data=Clipboard.GetDataObject();if(data==null)return;var src=data.GetData(DataFormats.FileDrop) as string[];if(src==null)return;var eff=data.GetData("Preferred DropEffect") as MemoryStream;bool move=eff!=null&&eff.Length>=4&&BitConverter.ToInt32(eff.ToArray(),0)==2;Transfer(src,cur.Path,move);}
 bool operating;
 void Transfer(string[] paths,string dest,bool move){
 if(paths.Length==0||operating)return;
 if(dest!=null&&(!D.Exists(dest)||paths.Any(x=>D.Exists(x)&&(dest+"\\").StartsWith(x.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase))))throw new IOException("Invalid destination.");
 if(paths.Any(x=>!P.IsPathRooted(x)||x.IndexOfAny(new[]{'*','?'})>=0||x.Length>=260||x.Length<=P.GetPathRoot(x).Length))throw new IOException("Unsupported path. Use Windows Explorer for this selection.");
 bool same=dest!=null&&paths.All(x=>string.Equals(P.GetDirectoryName(x),dest,StringComparison.OrdinalIgnoreCase));if(same&&move)return;
 operating=true;
 try{TransferPlan(paths,dest,move,same);}
 finally{
  operating=false;
  var affected=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var path in paths.Concat(dest==null?new string[0]:new[]{dest})){
   for(string dir=path;!string.IsNullOrEmpty(dir)&&affected.Add(dir);dir=P.GetDirectoryName(dir))sizes.Remove(dir);
  }
  foreach(var pane in new[]{tab.One,tab.Two})if(pane!=null){
   foreach(var entry in pane.All)
    if(entry.Dir&&!entry.Link&&affected.Contains(entry.Path))entry.Bytes=-1;
   Load(pane,true);
  }
 }
 }
 void Delete(){var paths=cur.Selection.Select(x=>x.Path).ToArray();if(paths.Length>0&&Ask(T("Delete "+paths.Length+" item(s)?","حذف "+paths.Length+" مورد؟")+"\n\n"+string.Join("\n",paths.Take(4))+T("\n\nWindows will use the Recycle Bin where available. Some drives or large items may be deleted permanently.","\n\nویندوز در صورت امکان از سطل بازیافت استفاده می‌کند. فایل‌های بزرگ یا موارد روی بعضی درایوها ممکن است برای همیشه حذف شوند.")))Transfer(paths,null,false);}
 string Prompt(string title,string initial){
 var w=new Window{Owner=win,Title=L(title),Width=435,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,Background=B("Paper")};
 var s=new StackPanel{Margin=new Thickness(20)};w.Content=s;var t=new TextBox{Text=initial,FontSize=15,Height=38,Margin=new Thickness(0,0,0,14),Foreground=B("Ink"),Background=B("Paper")};s.Children.Add(t);
 FrameDialog(w);var ok=new Button{Content=T("OK","تأیید"),IsDefault=true,Height=32,Width=86,HorizontalAlignment=HorizontalAlignment.Right};Mark(ok,true);ok.Click+=(o,e)=>w.DialogResult=true;
 var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
 Btn(actions,"",L("Cancel"),"Esc",w.Close).IsCancel=true;actions.Children.Add(ok);s.Children.Add(actions);w.Loaded+=(o,e)=>{t.Focus();if(title=="Rename"&&cur.Selected!=null&&!cur.Selected.Dir&&P.GetFileNameWithoutExtension(initial).Length>0)t.Select(0,P.GetFileNameWithoutExtension(initial).Length);else t.SelectAll();};return w.ShowDialog()==true?t.Text:null;}
 string Target(string dir,string name){if(name==null)return null;if(string.IsNullOrWhiteSpace(name)||name.IndexOfAny(P.GetInvalidFileNameChars())>=0||name.EndsWith(".")||name!=name.Trim()||Regex.IsMatch(name,@"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)",RegexOptions.IgnoreCase))throw new IOException("Invalid name.");return P.Combine(dir,name);}
 void Create(bool folder,string initial="Note.txt"){var path=Target(cur.Path,Prompt(folder?"New folder":"New file",folder?"New folder":initial));if(path==null)return;if(D.Exists(path)||F.Exists(path))throw new IOException("Name already exists.");if(folder)D.CreateDirectory(path);else F.Open(path,FileMode.CreateNew).Dispose();Load(cur);}
 void Rename(){if(cur.Selection.Length>1){RenameMany();return;}var f=cur.Selected;if(f==null||cur.Selection.Length!=1)return;var path=Target(P.GetDirectoryName(f.Path),Prompt("Rename",f.Name));if(path==null||path==f.Path)return;if(f.Dir)D.Move(f.Path,path);else F.Move(f.Path,path);Load(cur);}
 async void Zip(){
 try{var files=cur.Selection;if(files.Length==0)return;string path=Target(cur.Path,Prompt("Create ZIP","Archive.zip"));if(path==null)return;
 Get<TextBlock>("Hint").Text="Compressing…";
 await Task.Run(()=>{
 string temp=P.Combine(P.GetDirectoryName(path),".talvori-"+Guid.NewGuid().ToString("N")+".tmp");
 bool created=false;
 try{using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write)){
 created=true;using(var zip=new ZipArchive(stream,ZipArchiveMode.Create)){
 var jobs=new Stack<Tuple<string,string>>(files.Select(x=>Tuple.Create(x.Path,x.Name)));
 while(jobs.Count>0){var j=jobs.Pop();if(string.Equals(j.Item1,temp,StringComparison.OrdinalIgnoreCase))continue;var at=F.GetAttributes(j.Item1);if((at&FileAttributes.ReparsePoint)!=0)throw new IOException("Cannot archive links. The ZIP is incomplete.");
 if((at&FileAttributes.Directory)!=0){zip.CreateEntry(j.Item2+"/");foreach(var x in D.EnumerateFileSystemEntries(j.Item1))jobs.Push(Tuple.Create(x,j.Item2+"/"+P.GetFileName(x)));}
 else zip.CreateEntryFromFile(j.Item1,j.Item2,CompressionLevel.Fastest);}
 }}
 F.Move(temp,path);
 }finally{if(created&&F.Exists(temp))F.Delete(temp);}
 });Load(cur);}catch(Exception e){Stats();Error(e);}}
 async void Extract(){try{var f=cur.Selected;string path=Target(cur.Path,Prompt("Extract to new folder",P.GetFileNameWithoutExtension(f.Name)));if(path==null)return;if(D.Exists(path)||F.Exists(path))throw new IOException("Name already exists.");await Task.Run(()=>ZipFile.ExtractToDirectory(f.Path,path));Load(cur);}catch(Exception e){Error(e);}}
 void Keys(object sender,KeyEventArgs e){
 if(e.OriginalSource is TextBox||page!=null&&page.IsKeyboardFocusWithin)return;var k=e.Key==Key.System?e.SystemKey:e.Key;var mods=Keyboard.Modifiers;A a=null;
 if(mods==ModifierKeys.Control)switch(k){case Key.I:a=SelectInverse;break;case Key.E:a=()=>{Get<TextBox>("Query").Focus();Get<TextBox>("Query").SelectAll();};break;
 case Key.N:a=()=>Process.Start(typeof(App).Assembly.Location,"\""+P.Combine(cur.Path,".")+"\"");break;
 case Key.OemComma:a=Settings;break;case Key.G:a=()=>Gallery(cur);break;case Key.T:a=()=>NewTab(cur.Location);break;case Key.W:a=()=>CloseTab(tab);break;case Key.Tab:a=()=>Switch(tabs[(tabs.IndexOf(tab)+1)%tabs.Count]);break;case Key.F:a=()=>{Get<TextBox>("Query").Focus();Get<TextBox>("Query").SelectAll();};break;case Key.L:a=Address;break;case Key.A:a=()=>cur.List.SelectAll();break;case Key.C:a=()=>Copy(false);break;case Key.X:a=()=>Copy(true);break;case Key.V:a=Paste;break;case Key.H:a=()=>{hidden=!hidden;prefs["hidden"]=hidden?1:0;Save();Load(tab.One);if(tab.Two!=null)Load(tab.Two);};break;}
 else if(mods==ModifierKeys.Alt)switch(k){case Key.D:a=Address;break;case Key.Home:a=()=>Go(cur,Dashboard);break;case Key.Up:a=Up;break;case Key.Left:a=()=>History(true);break;case Key.Right:a=()=>History(false);break;case Key.P:a=TogglePreview;break;case Key.Enter:if(cur.Selected!=null)a=Details;break;}
 else if(mods==(ModifierKeys.Control|ModifierKeys.Shift)&&k==Key.P)a=()=>SubmitLocation("cmd");
 else if(mods==(ModifierKeys.Control|ModifierKeys.Shift)&&k==Key.K&&codeExe!=null)a=()=>SubmitLocation("code");
 else if(mods==(ModifierKeys.Control|ModifierKeys.Shift)&&k==Key.N)a=()=>Create(true);
 else if(mods==(ModifierKeys.Control|ModifierKeys.Shift)&&k==Key.T)a=RestoreFolder;
 else if(mods==(ModifierKeys.Control|ModifierKeys.Shift)&&k==Key.C&&cur.Selected!=null)a=()=>Clipboard.SetText(string.Join(Environment.NewLine,cur.Selection.Select(x=>x.Path)));
 else if(mods==(ModifierKeys.Control|ModifierKeys.Shift)&&k==Key.Tab)a=()=>Switch(tabs[(tabs.IndexOf(tab)+tabs.Count-1)%tabs.Count]);
 else if(mods==ModifierKeys.None)switch(k){case Key.OemQuestion:case Key.F3:a=()=>Get<TextBox>("Query").Focus();break;case Key.F4:a=Address;break;case Key.F1:a=Guide;break;case Key.Back:a=Up;break;case Key.F2:a=Rename;break;case Key.F5:a=ReloadSizes;break;case Key.F6:a=Split;break;case Key.Delete:a=Delete;break;case Key.Space:a=TogglePreview;break;case Key.Enter:if(cur.Selected!=null)a=()=>Open(cur.Selected.Path);break;case Key.Escape:a=()=>{cur.Filter="All";Mark(filterBtn,false);Get<TextBox>("Query").Clear();cur.List.UnselectAll();Refresh(cur);};break;}
 if(cur.Overview&&(a==(A)Paste||a==(A)Rename||a==(A)Delete||k==Key.N&&mods==(ModifierKeys.Control|ModifierKeys.Shift)))return;
 if(a!=null){e.Handled=true;Safe(a);}}
}


