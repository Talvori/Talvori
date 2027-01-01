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
partial class App {
 Pane Make(){
 var p=new Pane{Sort=sorts[prefs["sort"]],Desc=On("desc"),Frame=new Grid(),Reload=new DispatcherTimer{Interval=RefreshInterval()}};
 p.Reload.Tick+=(s,e)=>{if(operating||p.Pending>0||p.Busy)return;p.Reload.Stop();Load(p,true);};
 var dock=new DockPanel{Margin=new Thickness(5,5,5,0)};p.Frame.Children.Add(dock);
 p.Label=Btn(null,"","","",()=>Focus(p));DockPanel.SetDock(p.Label,Dock.Top);dock.Children.Add(p.Label);
 var head=p.Head=new DockPanel{Margin=new Thickness(6,0,38,1)};DockPanel.SetDock(head,Dock.Top);dock.Children.Add(head);
 Func<string,Button> col=k=>{var b=Btn(null,"",k,"Sort by "+k,()=>{p.Desc=p.Sort==k?!p.Desc:k!="Name";p.Sort=k;Refresh(p);});b.HorizontalContentAlignment=HorizontalAlignment.Left;b.FontSize=12;b.SetResourceReference(Button.ForegroundProperty,"Muted");return b;};
 p.Date=col("Modified");p.Date.Width=132;p.Size=col("Size");p.Size.Width=107;p.Name=col("Name");
 foreach(var c in new[]{p.Date,p.Size}){DockPanel.SetDock(c,Dock.Right);head.Children.Add(c);}head.Children.Add(p.Name);
 var l=p.List=new ListBox{Background=Brushes.Transparent,BorderThickness=new Thickness(0),SelectionMode=SelectionMode.Extended,ItemTemplate=(DataTemplate)win.Resources["Row"],AllowDrop=true};
 l.AddHandler(ScrollViewer.ScrollChangedEvent,new ScrollChangedEventHandler((sender,args)=>{if(!p.Tiles&&p.Work!=null)Thumbs(p);}));
 ScrollViewer.SetHorizontalScrollBarVisibility(l,ScrollBarVisibility.Disabled);VirtualizingPanel.SetScrollUnit(l,ScrollUnit.Pixel);VirtualizingPanel.SetVirtualizationMode(l,VirtualizationMode.Recycling);
 dock.Children.Add(l);p.Empty=Text("",14,"Muted");p.Empty.IsHitTestVisible=false;p.Empty.HorizontalAlignment=HorizontalAlignment.Center;p.Empty.VerticalAlignment=VerticalAlignment.Center;p.Frame.Children.Add(p.Empty);
 p.Frame.PreviewMouseDown+=(s,e)=>{if(cur!=p)Focus(p);};
 l.IsTextSearchEnabled=false;bool dateVisible=true;
 l.SizeChanged+=(s,e)=>{if(dateVisible==(l.ActualWidth>480))return;dateVisible=!dateVisible;int w=dateVisible?132:0;p.Date.Visibility=w>0?Visibility.Visible:Visibility.Collapsed;foreach(var f in p.All)if(f.Width!=w){f.Width=w;f.Changed();}};
 l.SelectionChanged+=(s,e)=>{if(!rebinding&&tab!=null&&cur==p){Stats();Preview();}};
 Func<DependencyObject,Entry> hit=o=>{var item=ItemsControl.ContainerFromElement(l,o) as ListBoxItem;return item==null?null:item.DataContext as Entry;};
 l.MouseDoubleClick+=(s,e)=>{var r=hit(e.OriginalSource as DependencyObject);if(e.ChangedButton==MouseButton.Left&&r!=null)Safe(()=>Open(r.Path));};
 l.PreviewMouseRightButtonDown+=(s,e)=>{var r=hit(e.OriginalSource as DependencyObject);if(r==null)l.UnselectAll();else if(!l.SelectedItems.Contains(r))l.SelectedItem=r;};
 l.MouseRightButtonUp+=(s,e)=>Context();
 Point? start=null;
 l.PreviewMouseLeftButtonDown+=(s,e)=>{if(hit(e.OriginalSource as DependencyObject)!=null)start=e.GetPosition(l);else start=null;};
 l.PreviewMouseMove+=(s,e)=>{if(e.LeftButton!=MouseButtonState.Pressed){start=null;return;}if(start!=null&&(e.GetPosition(l)-start.Value).Length>9&&p.Selected!=null){start=null;DragDrop.DoDragDrop(l,new DataObject(DataFormats.FileDrop,p.Selection.Select(f=>f.Path).ToArray()),DragDropEffects.Copy|DragDropEffects.Move);}};
 l.DragOver+=(s,e)=>{e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?((Keyboard.Modifiers&ModifierKeys.Shift)!=0?DragDropEffects.Move:DragDropEffects.Copy):DragDropEffects.None;e.Handled=true;};
 l.Drop+=(s,e)=>{var data=e.Data.GetData(DataFormats.FileDrop) as string[];if(data!=null){var r=hit(e.OriginalSource as DependencyObject);string to=r!=null&&r.Dir?r.Path:p.Path;bool move=(Keyboard.Modifiers&ModifierKeys.Shift)!=0;e.Effects=move?DragDropEffects.Move:DragDropEffects.Copy;e.Handled=true;Safe(()=>Transfer(data,to,move));}};
 return p;
 }
 static bool WildcardName(string name,string pattern){
 if(pattern=="*.*")return true;
 int i=0,j=0,star=-1,retry=0;
 while(i<name.Length){
 if(j<pattern.Length&&(pattern[j]=='?'||name[i]==pattern[j])){i++;j++;}
 else if(j<pattern.Length&&pattern[j]=='*'){star=j++;retry=i;}
 else if(star>=0){i=++retry;j=star+1;}
 else return false;
 }
 while(j<pattern.Length&&pattern[j]=='*')j++;
 return j==pattern.Length;
 }
 bool Match(Entry f,string q){
 return MatchTerms(f,Terms(q));}
 static string[] Terms(string query){return query.ToLowerInvariant().Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);}
 bool MatchTerms(Entry f,string[] terms){
 foreach(var x in terms){
 if(x.StartsWith("ext:")){if(f.Ext!="."+x.Substring(4).TrimStart('.'))return false;}
 else if(x.StartsWith("type:")){if(!f.Kind.ToLowerInvariant().StartsWith(x.Substring(5)))return false;}
 else if(x.StartsWith(">")||x.StartsWith("<")){
 var m=Regex.Match(x,@"^[<>](\d+(?:\.\d+)?)([kmgt]?)b?$");double n;
 if(!m.Success||!double.TryParse(m.Groups[1].Value,NumberStyles.Float,CultureInfo.InvariantCulture,out n))return false;
 n*=Math.Pow(1024,m.Groups[2].Value==""?0:"kmgt".IndexOf(m.Groups[2].Value)+1);
 if(f.Bytes<0||(x[0]=='>'?f.Bytes<=n:f.Bytes>=n))return false;}
 else if(x.StartsWith("-")&&x.Length>1){if(f.Name.IndexOf(x.Substring(1),StringComparison.OrdinalIgnoreCase)>=0)return false;}
 else if(x.StartsWith("modified:")){
 DateTime day;
 if(!DateTime.TryParseExact(x.Substring(9),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out day)||f.Time.Date!=day.Date)return false;
 }
 else if(x.StartsWith("kind:")){if(!f.Kind.StartsWith(x.Substring(5),StringComparison.OrdinalIgnoreCase))return false;}
 else if(x.Contains("*")||x.Contains("?")){
 if(!WildcardName(f.Name.ToLowerInvariant(),x))return false;
 }
 else if(f.Name.IndexOf(x,StringComparison.OrdinalIgnoreCase)<0)return false;
 }return true;}
 [DllImport("shlwapi.dll",CharSet=CharSet.Unicode)]static extern int StrCmpLogicalW(string s,string t);
 void Gallery(Pane p){
 if(p.Overview)return;
 if(!p.Tiles&&p.List.Items.Count>1200){Dialog(win,"Gallery","Filter to 1,200 items or fewer for gallery view.","OK",null);return;}
 p.Tiles=!p.Tiles;p.Head.Visibility=p.Tiles?Visibility.Collapsed:Visibility.Visible;
 p.List.ItemsPanel=(ItemsPanelTemplate)win.Resources[p.Tiles?"Tiles":"Rows"];
 ScrollViewer.SetCanContentScroll(p.List,!p.Tiles);
 p.List.ItemTemplate=(DataTemplate)win.Resources[p.Tiles?"Tile":"Row"];
 Mark(galleryBtn,p.Tiles);Thumbs(p);Fade(p.List);}
 static SemaphoreSlim images=new SemaphoreSlim(2);
 async void Thumbs(Pane p){
 if(On("nothumb")||p.Work==null)return;
 var ct=p.Work.Token;
 var view=Child<ScrollViewer>(p.List);
 int first=p.Tiles||view==null?0:Math.Max(0,(int)(view.VerticalOffset/(On("compact")?36:48))-8);
 int end=p.Tiles?p.List.Items.Count:Math.Min(p.List.Items.Count,first+24+(int)(p.List.ActualHeight/36));
 for(int i=first;i<end&&i<p.List.Items.Count;i++){
 if(ct.IsCancellationRequested||On("nothumb"))return;
 var f=(Entry)p.List.Items[i];
 if(f.ThumbPending||f.ThumbFailed||f.Thumb!=null||f.Link||f.Kind!="Images")continue;
 f.ThumbPending=true;
 try{
 await images.WaitAsync(ct);
 try{
 var thumb=await Task.Run(()=>{using(var stream=F.OpenRead(f.Path)){
 var frame=BitmapFrame.Create(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
 int width=frame.PixelWidth,height=frame.PixelHeight;
 stream.Position=0;
 var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;
 if(width>=height)b.DecodePixelWidth=Math.Min(width,190);else b.DecodePixelHeight=Math.Min(height,190);
 b.StreamSource=stream;b.EndInit();b.Freeze();return b;}},ct);
 if(ct.IsCancellationRequested)return;
 f.Thumb=thumb;f.Changed();
 }finally{images.Release();}
 }catch(OperationCanceledException){return;}catch{f.ThumbFailed=true;}
 finally{f.ThumbPending=false;}
 }
 } void Refresh(Pane p,bool sorted=false){
 if(p.Overview){DrawHome(p);return;}
 var terms=Terms(p.Search);var sel=p.Selection;var items=(terms.Length==0?p.All:p.All.Where(f=>MatchTerms(f,terms))).Where(f=>{
 switch(p.Filter){case "All":return true;case "Today":return f.Time.Date==DateTime.Today;case "Last 7 days":return f.Time>=DateTime.Now.AddDays(-7);case "Over 100 MiB":return f.Bytes>104857600;case "Over 1 GiB":return f.Bytes>1073741824;case "Empty":return f.Bytes==0;default:return f.Kind==p.Filter;}}).ToList();
 bool foldersFirst=On("folders")||p.Sort=="Name";
 if(!sorted)items.Sort((x,y)=>{if(foldersFirst&&x.Dir!=y.Dir)return x.Dir?-1:1;int k=p.Sort=="Type"?StringComparer.OrdinalIgnoreCase.Compare(x.Ext,y.Ext):p.Sort=="Size"?x.Bytes.CompareTo(y.Bytes):p.Sort=="Modified"?x.Time.CompareTo(y.Time):0;if(k==0)k=StrCmpLogicalW(x.Name,y.Name);return p.Desc?-k:k;});
 p.Name.Content=L("Name")+Arrow(p,"Name");p.Size.Content=L("Size")+Arrow(p,"Size");p.Date.Content=L("Modified")+Arrow(p,"Modified");
 p.Empty.Text=items.Count>0?"":p.Busy?"Searching…":p.Errors>0?"Some items were inaccessible":p.Filter!="All"||p.Search!=""?"No matches":"This folder is empty";
 p.Empty.Text=L(p.Empty.Text);var view=Child<ScrollViewer>(p.List);double offset=view==null?0:view.VerticalOffset;
 var before=p.Selected;var oldItems=p.List.ItemsSource as List<Entry>;int rowHeight=On("compact")?36:48;int anchor=(int)(offset/rowHeight);
 if(!p.Tiles&&oldItems!=null&&anchor>0&&anchor<oldItems.Count){var k=items.FindIndex(x=>x.Path==oldItems[anchor].Path);if(k>=0)offset+=(k-anchor)*rowHeight;}
 bool same=oldItems!=null&&oldItems.SequenceEqual(items);
 if(!same){rebinding=true;try{p.List.ItemsSource=items;if(sel.Length==items.Count&&sel.Length>0&&new HashSet<string>(sel.Select(f=>f.Path)).SetEquals(items.Select(f=>f.Path))){p.List.SelectAll();}else if(sel.Length>0){var keep=new HashSet<string>(sel.Select(f=>f.Path));foreach(var f in items)if(keep.Contains(f.Path))p.List.SelectedItems.Add(f);}}finally{rebinding=false;}if(view!=null)view.ScrollToVerticalOffset(offset);}
 if(p.Tiles&&items.Count>1200)Gallery(p);else Thumbs(p);if(p==cur){Stats();if(before==null||before!=p.Selected||sel.Length>1)Preview();}
 }
 bool rebinding;
 string Arrow(Pane p,string sort){return p.Sort==sort?(p.Desc?"  ↓":"  ↑"):"";}
 string LItems(){return words.Count>0?" مورد":" items";}
 void Stats(){
 if(cur==null||rebinding)return;var p=cur;if(p.Overview){Get<TextBlock>("Status").Text=L("Home");Get<TextBlock>("Hint").Text=T("Ctrl + F   Search user folder","Ctrl + F   جست‌وجوی پوشهٔ کاربر");return;}var sel=p.Selection;
 Get<TextBlock>("Status").Text="  "+p.List.Items.Count.ToString("N0")+LItems()+(p.Deep?T("  •  Subfolders","  •  زیرپوشه‌ها"):"")+(sel.Length==0?"":"     "+sel.Length+T(" selected   "," انتخاب شده   ")+Size(sel.Sum(f=>Math.Max(0,f.Bytes))))+(p.Errors==0?"":"    "+p.Errors+T(" skipped"," رد شده"))+(p.Filter=="All"?"":"    "+L(p.Filter))+(hidden?T("   •   Hidden on","   •   نمایش موارد مخفی"):"");
 Get<TextBlock>("Hint").Text=p.Busy?L("Searching…"):p.Pending>0?T("Calculating sizes  ·  ","محاسبه حجم  ·  ")+p.Pending:T("Ctrl + L   Path       F6   Split       Space   Preview   ","Ctrl + L   مسیر       F6   دو پنل       Space   پیش‌نمایش");}
 void Watch(Pane p,CancellationToken ct){
 var changed=p.Dirty=new System.Collections.Concurrent.ConcurrentDictionary<string,byte>(StringComparer.OrdinalIgnoreCase);
 if(p.Deep)return;
 bool nested=refreshSeconds>0;bool user=p.Path.Equals(home,StringComparison.OrdinalIgnoreCase);bool showHidden=hidden;
 try{var w=p.Watch=new FileSystemWatcher(p.Path){IncludeSubdirectories=nested,InternalBufferSize=32768,NotifyFilter=NotifyFilters.FileName|NotifyFilters.DirectoryName|NotifyFilters.Size|NotifyFilters.LastWrite};
 int flag=0;Action<string> tick=name=>{
 if(ct.IsCancellationRequested)return;name=name??"";int n=name.IndexOf('\\');string top=n<0?name:name.Substring(0,n);
 if(user&&!showHidden&&top.Equals("AppData",StringComparison.OrdinalIgnoreCase))return;
 if(!nested||changed.Count>=4096)changed.TryAdd("",0);
 else if(!changed.ContainsKey(""))changed.TryAdd(top,0);
 if(Interlocked.Exchange(ref flag,1)!=0)return;
 win.Dispatcher.BeginInvoke((A)(()=>{if(!ct.IsCancellationRequested)p.Reload.Start();}));};
 w.Created+=(s,e)=>tick(e.Name);w.Deleted+=(s,e)=>tick(e.Name);w.Renamed+=(s,e)=>{tick(e.Name);tick(e.OldName);};w.Changed+=(s,e)=>tick(e.Name);w.Error+=(s,e)=>tick("");w.EnableRaisingEvents=true;
 }catch{changed.TryAdd("",0);}}
 async void Load(Pane p,bool incremental=false){
 if(p.Overview){p.Stop();p.Busy=false;p.Pending=p.Errors=0;DrawHome(p);return;}
 if(p.Cards!=null){p.Frame.Children.Remove(p.Cards);p.Cards=null;p.Frame.Children[0].Visibility=Visibility.Visible;}
 var dirty=p.Dirty;
 bool timed=refreshSeconds>0;
 bool invalidateAll=timed&&incremental&&dirty!=null&&dirty.ContainsKey("");
 p.Stop();var ct=(p.Work=new CancellationTokenSource()).Token;string root=p.Path,q=p.Search;bool deep=p.Deep,show=hidden;
 p.Pending=0;p.Errors=0;p.Busy=true;if(!incremental)p.Empty.Text="Loading…";int errors=0;Watch(p,ct);
 bool byName=p.Sort=="Name",descending=p.Desc;
 var terms=Terms(q);var entries=new List<Entry>();
 try{
 await Task.Run(()=>{
 var dirs=new Stack<DirectoryInfo>();dirs.Push(new DirectoryInfo(root));
 while(dirs.Count>0){ct.ThrowIfCancellationRequested();var d=dirs.Pop();
 try{foreach(var file in d.EnumerateFileSystemInfos()){
 ct.ThrowIfCancellationRequested();try{var f=new Entry(file);if(!show&&f.Hidden)continue;
 if(deep&&f.Dir&&!f.Link)dirs.Push((DirectoryInfo)file);
 if(!deep||MatchTerms(f,terms)||f.Dir&&(q.Contains(">")||q.Contains("<")))entries.Add(f);
 }catch(IOException){errors++;}}
 }catch(UnauthorizedAccessException){errors++;}catch(IOException){errors++;}
 }
 // Do the default natural sort on the enumeration thread.
 if(byName)entries.Sort((a,b)=>{
  if(a.Dir!=b.Dir)return a.Dir?-1:1;
  int result=StrCmpLogicalW(a.Name,b.Name);return descending?-result:result;
 });
 },ct);
 if(ct.IsCancellationRequested)return;p.Errors=errors;
 var rescan=new HashSet<Entry>();
 if(incremental&&!deep){var prior=p.All.ToDictionary(x=>x.Path);
 for(int i=0;i<entries.Count;i++){var fresh=entries[i];Entry old;
 if(!prior.TryGetValue(fresh.Path,out old)||fresh.Dir!=old.Dir||fresh.Link!=old.Link||fresh.Hidden!=old.Hidden)continue;
 if(!fresh.Dir&&(old.Time!=fresh.Time||old.Bytes!=fresh.Bytes))continue;
 if(fresh.Dir&&!fresh.Link){
 if(invalidateAll||timed&&dirty!=null&&dirty.ContainsKey(old.Name))rescan.Add(old);
 if(old.Time!=fresh.Time){old.Time=fresh.Time;old.Changed();}
 }
 entries[i]=old;}}
 p.All=entries;p.Busy=false;
 foreach(var f in entries){
 f.Width=p.List.ActualWidth>480?132:0;
 if(!timed&&f.Dir&&!f.Link&&f.Bytes<0)RestoreSize(f);
 }
 var jobs=entries.Where(f=>f.Dir&&!f.Link&&(f.Bytes<0||rescan.Contains(f))).ToList();p.Pending=jobs.Count;
 Refresh(p,byName&&p.Sort=="Name"&&p.Desc==descending);if(jobs.Count==0){Shares(p,false);return;}
 int index=-1;var updates=new System.Collections.Concurrent.ConcurrentQueue<Tuple<Entry,Scan.Result>>();
 var tasks=Enumerable.Range(0,Math.Min(On("threads")?prefs["threads"]:3,jobs.Count)).Select(i=>Task.Run(async ()=>{
 await workers.WaitAsync(ct);try{int j;while((j=Interlocked.Increment(ref index))<jobs.Count){ct.ThrowIfCancellationRequested();var f=jobs[j];updates.Enqueue(Tuple.Create(f,Scan.Count(f.Path,ct)));}}finally{workers.Release();}},ct)).ToArray();
 var work=Task.WhenAll(tasks);
 do{await Task.WhenAny(work,Task.Delay(140));if(ct.IsCancellationRequested)return;
 Tuple<Entry,Scan.Result> pair;
 while(updates.TryDequeue(out pair)){var f=pair.Item1;var r=pair.Item2;if(!timed)RememberSize(f,r);
 bool changed=ApplySize(f,r);p.Pending--;
 if(changed){f.Changed();if(p==cur&&p.Selected==f&&info)Preview();}}
 if(p==cur)Stats();
 }while(!work.IsCompleted||!updates.IsEmpty);
 await work;if(ct.IsCancellationRequested)return;Shares(p);if(p.Sort=="Size"||p.Filter!="All"||p.Search.Contains(">")||p.Search.Contains("<"))Refresh(p);
 }catch(OperationCanceledException){}catch(Exception e){if(!ct.IsCancellationRequested){p.Pending=0;p.Busy=false;p.Empty.Text=e.GetBaseException().Message;}}
 }
 void Shares(Pane p,bool updateSummary=true){long max=p.All.Select(f=>f.Bytes).DefaultIfEmpty().Max();foreach(var f in p.All){double frac=!On("bars")&&max>0&&f.Bytes>0?(double)f.Bytes/max:0;if(f.Share!=frac){f.Share=frac;f.Changed();}}if(p==cur){Stats();if(updateSummary&&p.Selection.Length!=1)Preview();}}
}





