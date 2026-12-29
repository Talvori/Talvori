using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Threading.Tasks;
using A=System.Action;

[ComImport,Guid("973810AE-9599-4B88-9E4D-6EE98C9552DA"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface HandlerEnumerator {
 [PreserveSig] int Next(uint count,out FileHandler handler,out uint fetched);
}
[ComImport,Guid("F04061AC-1659-4A3F-A954-775AA57FC083"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface FileHandler {
 void GetName([MarshalAs(UnmanagedType.LPWStr)]out string name);
 void GetUIName([MarshalAs(UnmanagedType.LPWStr)]out string name);
 void GetIconLocation(out IntPtr path,out int index);
 [PreserveSig]int IsRecommended();
 void MakeDefault([MarshalAs(UnmanagedType.LPWStr)]string description);
 void Invoke(IntPtr data);
}
[ComImport,Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ShellSource {
 void BindToHandler(IntPtr context,ref Guid handler,ref Guid iid,out IntPtr data);
}

partial class App {
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,PreserveSig=false)]
 static extern void SHAssocEnumHandlers(string extension,uint filter,out HandlerEnumerator handlers);
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,PreserveSig=false)]
 static extern void SHCreateItemFromParsingName(string path,IntPtr context,ref Guid iid,out ShellSource source);
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
 static extern int SHEmptyRecycleBinW(IntPtr owner,string root,uint flags);

 class ToolView {
  public Window Window;
  public TextBlock Note;
  public ListBox Items;
  public WrapPanel Actions;
  public TextBox Search;
  public object Selected {get {var row=Items.SelectedItem as ListBoxItem;return row==null?null:row.Tag;}}
 }
 ToolView Tool(string title,string note,int width=740){
  var w=new Window{Owner=win,Title=title,Width=width,Height=524,MinWidth=510,MinHeight=360,Background=B("Paper"),WindowStartupLocation=WindowStartupLocation.CenterOwner};
  var root=new DockPanel{Margin=new Thickness(20,14,20,18)};w.Content=root;
  var hint=Text(note,13,"Muted");hint.TextWrapping=TextWrapping.Wrap;hint.Margin=new Thickness(0,0,0,12);
  DockPanel.SetDock(hint,Dock.Top);root.Children.Add(hint);
  var search=new TextBox{Height=35,Margin=new Thickness(0,0,0,10),ToolTip=T("Filter list","جست‌وجو در فهرست")};
  DockPanel.SetDock(search,Dock.Top);root.Children.Add(search);
  var actions=new WrapPanel{Margin=new Thickness(0,12,0,0)};
  DockPanel.SetDock(actions,Dock.Bottom);root.Children.Add(actions);
  var list=new ListBox{Background=B("Rail"),BorderThickness=new Thickness(0),Padding=new Thickness(5)};
  ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
  root.Children.Add(list);
  search.TextChanged+=(s,e)=>{
   list.UnselectAll();
   list.Items.Filter=x=>((string)((ListBoxItem)x).ToolTip).IndexOf(search.Text,StringComparison.CurrentCultureIgnoreCase)>=0;
  };
  w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)w.Close();};
  FrameDialog(w);Smooth(w);
  return new ToolView{Window=w,Note=hint,Search=search,Items=list,Actions=actions};
 }
 void ToolRow(ToolView view,string glyph,string title,string detail,object tag){
  var row=new DockPanel{Margin=new Thickness(10,6,10,6)};
  var icon=Icon(glyph,21);icon.Foreground=B("Brand");icon.Margin=new Thickness(2,0,15,0);row.Children.Add(icon);
  var labels=new StackPanel();row.Children.Add(labels);
  var label=Text(title,14);label.FontWeight=FontWeights.SemiBold;labels.Children.Add(label);
  var info=Text(detail,12,"Muted");info.Margin=new Thickness(0,3,0,0);labels.Children.Add(info);
  view.Items.Items.Add(new ListBoxItem{Content=row,Tag=tag,ToolTip=title+"\n"+detail});
 }
 Button ToolAction(ToolView view,string glyph,string label,A run,bool primary=false){
  var b=Btn(view.Actions,glyph,label,label,()=>{try{run();}catch(Exception ex){Dialog(view.Window,label,ex.GetBaseException().Message,"OK",null);}});
  if(primary)Mark(b,true);return b;
 }
 static IEnumerable<Tuple<string,string,FileHandler>> Handlers(string ext){
  if(string.IsNullOrEmpty(ext))yield break;
  HandlerEnumerator handlers;SHAssocEnumHandlers(ext,0,out handlers);
  try{
   FileHandler handler;uint count;
   while(handlers.Next(1,out handler,out count)==0&&count==1){
    string name,id;
    try{handler.GetUIName(out name);handler.GetName(out id);}catch(COMException){continue;}
    if(!string.IsNullOrEmpty(name))yield return Tuple.Create(name,id,handler);
   }
  }finally{Marshal.ReleaseComObject(handlers);}
 }
 static void WithShellData(string path,Action<IntPtr> invoke){
  var iid=typeof(ShellSource).GUID;
  var dataId=new Guid("0000010E-0000-0000-C000-000000000046");
  var binding=new Guid("B8C0BD9F-ED24-455C-83E6-D5390C4FE8C4");
  ShellSource item;SHCreateItemFromParsingName(path,IntPtr.Zero,ref iid,out item);
  IntPtr data=IntPtr.Zero;
  try{item.BindToHandler(IntPtr.Zero,ref binding,ref dataId,out data);invoke(data);}
  finally{if(data!=IntPtr.Zero)Marshal.Release(data);Marshal.ReleaseComObject(item);}
 }
 void OpenWith(Entry f){
  var view=Tool(L("Open with…"),f.Name+"    ·    "+T("Choose an app for this time only","انتخاب برنامه فقط برای این بار"));
  try{foreach(var h in Handlers(f.Ext))ToolRow(view,"\uECAA",h.Item1,h.Item2,h.Item3);}
  catch(COMException ex){view.Note.Text=ex.Message;}
  if(view.Items.Items.Count==0)view.Note.Text=T("No registered apps. Browse for an executable.","برنامه‌ای ثبت نشده است. فایل اجرایی را انتخاب کنید.");
  A launch=()=>{
   var exe=view.Selected as string;
   if(exe!=null){
    if(Dialog(view.Window,L("Open with…"),exe+"\n\n"+f.Path,L("Open"),L("Cancel"))){
     Process.Start(new ProcessStartInfo(exe,"\""+f.Path+"\""){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)});view.Window.Close();
    }
    return;
   }
   var handler=view.Selected as FileHandler;if(handler==null)return;
   WithShellData(f.Path,handler.Invoke);view.Window.Close();
  };
  var open=ToolAction(view,"\uE8E5",L("Open"),launch,true);
  view.Items.MouseDoubleClick+=(s,e)=>{if(ItemsControl.ContainerFromElement(view.Items,e.OriginalSource as DependencyObject)!=null)open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));};
  ToolAction(view,"\uE8B7",T("Browse for app","انتخاب برنامه"),()=>{
   var dir=PickFolder(view.Window,Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),T("Application folder","پوشه برنامه"));
   if(dir==null)return;
   view.Search.Clear();view.Items.Items.Clear();view.Note.Text=dir;
   foreach(var exe in Directory.EnumerateFiles(dir,"*.exe").Where(p=>Path.GetExtension(p).Equals(".exe",StringComparison.OrdinalIgnoreCase)))
    ToolRow(view,"\uECAA",Path.GetFileName(exe),exe,exe);
  });
  ToolAction(view,"\uE713",T("Default apps","برنامه‌های پیش‌فرض"),()=>Process.Start("ms-settings:defaultapps"));
  view.Window.ShowDialog();
 }
 class BinEntry {
  public string Name,Folder,Date,Size;
  public object Item;
 }
 static IEnumerable<BinEntry> BinItems(){
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
  dynamic bin=shell.NameSpace(10);
  foreach(dynamic item in bin.Items()){
   yield return new BinEntry{Name=item.Name,Folder=bin.GetDetailsOf(item,1),Date=bin.GetDetailsOf(item,2),Size=bin.GetDetailsOf(item,3),Item=item};
  }
 }
 void Recycle(){
  var v=Tool(L("Recycle Bin"),"");
  v.Items.SelectionMode=SelectionMode.Extended;
  int generation=0;
  A refresh=async ()=>{
   int ticket=++generation;v.Items.Items.Clear();v.Note.Text=T("Loading…","در حال بارگذاری…");
   try{
    int n=0;
    foreach(var entry in BinItems()){
     if(ticket!=generation)return;
     ToolRow(v,"\uE74D",entry.Name,entry.Folder+"    ·    "+entry.Date+"    "+entry.Size,entry);
     if(++n%40==0)await Task.Yield();
    }
    if(ticket==generation)v.Note.Text=n+LItems()+"    ·    "+T("Original location, deletion date and size","مکان اصلی، تاریخ حذف و اندازه");
   }catch(Exception ex){v.Note.Text=ex.Message;}
  };
  Action<bool> apply=restore=>{
   var selected=v.Items.SelectedItems.Cast<ListBoxItem>().Select(x=>(BinEntry)x.Tag).ToArray();
   if(selected.Length==0)return;
   string title=restore?T("Restore to original folder","بازیابی در پوشهٔ اصلی"):T("Delete permanently","حذف دائمی");
   if(!Dialog(v.Window,title,selected.Length+LItems()+"\n"+string.Join("\n",selected.Take(6).Select(x=>x.Name+"    "+x.Folder)),title,L("Cancel")))return;
   try{foreach(var entry in selected)((dynamic)entry.Item).InvokeVerb(restore?"undelete":"delete");}
   finally{
    refresh();Load(cur,true);
    var delayed=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(1200)};
    delayed.Tick+=(s,e)=>{delayed.Stop();if(v.Window.IsVisible)refresh();};delayed.Start();
   }
  };
  ToolAction(v,"\uE7A7",T("Restore","بازیابی"),()=>apply(true),true);
  ToolAction(v,"\uE74D",T("Delete permanently","حذف دائمی"),()=>apply(false));
  ToolAction(v,"\uE72C",L("Refresh"),refresh);
  ToolAction(v,"\uE74D",T("Empty bin","تخلیه سطل"),()=>{
   if(!Dialog(v.Window,L("Recycle Bin"),T("Permanently delete all items on all drives, including filtered items?","همه موارد تمام درایوها، حتی موارد خارج از نتایج جست‌وجو، برای همیشه حذف شوند؟"),T("Delete all","حذف همه"),L("Cancel")))return;
   int result=SHEmptyRecycleBinW(new System.Windows.Interop.WindowInteropHelper(v.Window).Handle,null,7);
   refresh();Marshal.ThrowExceptionForHR(result);
  });
  v.Window.Loaded+=(s,e)=>refresh();v.Window.Closed+=(s,e)=>generation++;v.Window.ShowDialog();
 }
}
partial class App {
 static FileSystemSecurity ReadPermissions(string path){
  var attr=File.GetAttributes(path);
  if((attr&FileAttributes.ReparsePoint)!=0)throw new IOException("Open the link target to manage permissions.");
  var sections=AccessControlSections.Access|AccessControlSections.Owner|AccessControlSections.Group;
  return (attr&FileAttributes.Directory)!=0?(FileSystemSecurity)Directory.GetAccessControl(path,sections):File.GetAccessControl(path,sections);
 }
 static string Account(IdentityReference sid){
  try{return sid.Translate(typeof(NTAccount)).Value;}catch(IdentityNotMappedException){return sid.Value;}
 }
 static void WritePermissions(string path,FileSystemSecurity acl,string original){
  if(ReadPermissions(path).GetSecurityDescriptorSddlForm(AccessControlSections.Access)!=original)
   throw new IOException("Permissions changed. Refresh before editing.");
  if(acl is DirectorySecurity)Directory.SetAccessControl(path,(DirectorySecurity)acl);
  else File.SetAccessControl(path,(FileSecurity)acl);
 }
 void Permissions(Entry f){
  var v=Tool(T("Access permissions","مجوزهای دسترسی")+"    ·    "+f.Name,"",820);
  FileSystemSecurity acl=null;string original=null;
  A refresh=()=>{
   v.Items.Items.Clear();acl=ReadPermissions(f.Path);original=acl.GetSecurityDescriptorSddlForm(AccessControlSections.Access);
   v.Note.Text=T("Owner  ","مالک  ")+Account(acl.GetOwner(typeof(SecurityIdentifier)))+"    ·    "+
    T("Group  ","گروه  ")+Account(acl.GetGroup(typeof(SecurityIdentifier)))+"    ·    "+
    (acl.AreAccessRulesProtected?T("Inheritance off","ارث‌بری غیرفعال"):T("Inheritance on","ارث‌بری فعال"))+"\n"+f.Path;
   foreach(FileSystemAccessRule rule in acl.GetAccessRules(true,true,typeof(SecurityIdentifier))){
    string type=rule.AccessControlType==AccessControlType.Allow?T("Allow","مجاز"):T("Deny","رد");
    ToolRow(v,rule.IsInherited?"\uE8D7":"\uE72E",Account(rule.IdentityReference)+"    ·    "+type+"    ·    "+
     (rule.IsInherited?T("Inherited","ارثی"):T("Explicit","مستقیم")),rule.FileSystemRights+"    ·    "+rule.InheritanceFlags+"    ·    "+rule.PropagationFlags,rule);
   }
  };
  Action<string,A> commit=(summary,change)=>{
   if(!Dialog(v.Window,v.Window.Title,f.Path+"\n\n"+summary,T("Apply","اعمال"),L("Cancel")))return;
   try{change();WritePermissions(f.Path,acl,original);}finally{refresh();}
  };
  ToolAction(v,"\uE710",T("Add access","افزودن دسترسی"),()=>{
   var w=new Window{Owner=v.Window,Title=T("Access rule","قانون دسترسی"),Width=510,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=B("Paper")};
   var panel=new StackPanel{Margin=new Thickness(22)};w.Content=panel;
   panel.Children.Add(Text(T("Windows account or group","حساب یا گروه ویندوز")));
   var account=new TextBox{Height=36,Margin=new Thickness(0,8,0,12)};panel.Children.Add(account);
   var mode=new ComboBox{Style=(Style)win.Resources["Choice"],ItemsSource=new[]{T("Allow","مجاز"),T("Deny","رد دسترسی")},Height=38,SelectedIndex=0,Margin=new Thickness(0,0,0,10)};panel.Children.Add(mode);
   var rights=new[]{FileSystemRights.Read,FileSystemRights.ReadAndExecute,FileSystemRights.Write,FileSystemRights.Modify,FileSystemRights.FullControl};
   var choice=new ComboBox{Style=(Style)win.Resources["Choice"],ItemsSource=rights,SelectedIndex=0,Height=38};panel.Children.Add(choice);
   var inherit=new CheckBox{Style=(Style)win.Resources["Check"],Content=T("Apply to child files and folders","اعمال روی فایل‌ها و پوشه‌های زیرمجموعه"),Margin=new Thickness(0,12,0,12),Visibility=f.Dir?Visibility.Visible:Visibility.Collapsed};
   panel.Children.Add(inherit);
   FileSystemAccessRule grant=null;
   Btn(panel,"\uE73E",T("Review","بررسی"),"",()=>{
    try{
     var sid=(SecurityIdentifier)new NTAccount(account.Text.Trim()).Translate(typeof(SecurityIdentifier));
     grant=new FileSystemAccessRule(sid,rights[choice.SelectedIndex],inherit.IsChecked==true?InheritanceFlags.ContainerInherit|InheritanceFlags.ObjectInherit:InheritanceFlags.None,PropagationFlags.None,mode.SelectedIndex==0?AccessControlType.Allow:AccessControlType.Deny);
     w.DialogResult=true;
    }catch(Exception ex){Dialog(w,w.Title,ex.Message,"OK",null);}
   });
   FrameDialog(w);if(w.ShowDialog()==true)commit((grant.AccessControlType==AccessControlType.Deny?T("Deny can block your own access.","رد مجوز ممکن است دسترسی خودتان را مسدود کند.")+"\n":"")+Account(grant.IdentityReference)+"\n"+grant.AccessControlType+"    "+grant.FileSystemRights+"\n"+grant.InheritanceFlags,()=>acl.AddAccessRule(grant));
  },true);
  ToolAction(v,"\uE74D",T("Remove rule","حذف مجوز"),()=>{
   var rule=v.Selected as FileSystemAccessRule;if(rule==null)return;
   if(rule.IsInherited){Dialog(v.Window,v.Window.Title,T("Edit inherited rules on the parent folder.","مجوز ارثی را در پوشهٔ والد ویرایش کنید."),"OK",null);return;}
   commit(T("Removing this rule may change or block access.","حذف این مجوز ممکن است دسترسی را تغییر دهد یا مسدود کند.")+"\n"+Account(rule.IdentityReference)+"\n"+rule.AccessControlType+"    "+rule.FileSystemRights+"    "+rule.InheritanceFlags,()=>acl.RemoveAccessRuleSpecific(rule));
  });
  ToolAction(v,"\uE8D7",T("Inheritance","ارث‌بری"),()=>{
   bool protect=!acl.AreAccessRulesProtected;
   commit(protect?T("Disable inheritance and keep inherited rules as explicit entries?","ارث‌بری غیرفعال و مجوزهای فعلی به مجوز مستقیم تبدیل شوند؟"):T("Enable inheritance from the parent folder?","ارث‌بری از پوشهٔ والد فعال شود؟"),()=>acl.SetAccessRuleProtection(protect,true));
  });
  ToolAction(v,"\uE72C",L("Refresh"),refresh);
  ToolAction(v,"\uE713",T("Windows","ویندوز"),()=>Properties(f.Path));
  refresh();v.Window.ShowDialog();
 }

 enum Collision {Cancel,Skip,Keep,Replace}
 static bool RegularFile(string path){
  return File.Exists(path)&&(File.GetAttributes(path)&(FileAttributes.Directory|FileAttributes.ReparsePoint|FileAttributes.ReadOnly|FileAttributes.System))==0;
 }
 Collision ResolveCollision(string source,string target,bool allowReplace,ref bool repeat){
  var w=new Window{Owner=win,Title=T("Name conflict","تداخل نام"),Width=590,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=B("Paper")};
  var body=new StackPanel{Margin=new Thickness(20)};w.Content=body;
  var title=Text(Path.GetFileName(target),18,"Brand");title.FontWeight=FontWeights.SemiBold;title.ToolTip=target;body.Children.Add(title);
  foreach(var path in new[]{source,target}){
   var item=new StackPanel{Margin=new Thickness(12)};
   item.Children.Add(Text(path==source?T("Incoming","ورودی"):T("Existing","موجود"),13,"Brand"));
   var name=Text(path);name.TextWrapping=TextWrapping.Wrap;item.Children.Add(name);
   item.Children.Add(Text((Directory.Exists(path)?L("Folders"):Size(new FileInfo(path).Length))+"    ·    "+File.GetLastWriteTime(path).ToString("g"),12,"Muted"));
   body.Children.Add(new Border{Child=item,CornerRadius=new CornerRadius(9),Background=B("Rail"),Margin=new Thickness(0,9,0,0)});
  }
  var all=new CheckBox{Style=(Style)win.Resources["Check"],Content=T("Repeat Skip or Keep both for remaining conflicts","تکرار رد کردن یا نگه داشتن هر دو برای تداخل‌های بعدی"),Margin=new Thickness(0,15,0,15)};body.Children.Add(all);
  var row=new WrapPanel();body.Children.Add(row);var result=Collision.Cancel;
  Action<string,Collision> add=(label,value)=>{var b=Btn(row,"",label,label,()=>{result=value;w.DialogResult=true;});if(value==Collision.Keep)Mark(b,true);};
  add(T("Keep both","هر دو بمانند"),Collision.Keep);add(T("Skip","رد کردن"),Collision.Skip);
  if(allowReplace)add(T("Replace file","جایگزینی فایل"),Collision.Replace);
  Btn(row,"",L("Cancel"),"Esc",w.Close).IsCancel=true;
  FrameDialog(w);w.ShowDialog();repeat=all.IsChecked==true&&result!=Collision.Replace;return result;
 }
 void TransferPlan(string[] paths,string dest,bool move,bool same){
  if(dest==null||same){ProgressWindow(paths,dest,move,same);return;}
  var normal=new List<string>();var replace=new List<Tuple<string,string,DateTime,long>>();
  var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  bool repeat=false;var decision=Collision.Cancel;
  foreach(var path in paths){
   string target=Path.Combine(dest,Path.GetFileName(path));
   bool duplicate=!seen.Add(target);
   if(string.Equals(path,target,StringComparison.OrdinalIgnoreCase)){if(!move)normal.Add(path);continue;}
   if(!duplicate&&(File.Exists(target)||Directory.Exists(target))){
    bool canReplace=RegularFile(path)&&RegularFile(target)&&!paths.Contains(target,StringComparer.OrdinalIgnoreCase);
    var snapshot=canReplace?new FileInfo(target):null;
    if(snapshot!=null)snapshot.Refresh();
    if(!repeat)decision=ResolveCollision(path,target,canReplace,ref repeat);
    if(decision==Collision.Cancel)return;
    if(decision==Collision.Skip)continue;
    if(decision==Collision.Replace){
     replace.Add(Tuple.Create(path,target,snapshot.LastWriteTimeUtc,snapshot.Length));continue;
    }
   }
   normal.Add(path);
  }
  foreach(var pair in replace){
   var info=new FileInfo(pair.Item2);
   if(!RegularFile(pair.Item1)||!RegularFile(pair.Item2)||info.LastWriteTimeUtc!=pair.Item3||info.Length!=pair.Item4)
    throw new IOException(T("File changed. Retry the transfer.","فایل تغییر کرده است. انتقال را دوباره انجام دهید."));
   if(!ProgressWindow(new[]{pair.Item1},dest,move,false,true))return;
  }
  if(normal.Count>0)ProgressWindow(normal.ToArray(),dest,move,true);
 }
}
partial class App {
 static void WriteShortcut(string target,string file){
  if(!Path.GetExtension(file).Equals(".lnk",StringComparison.OrdinalIgnoreCase))throw new IOException("Expected .lnk");
  string temp=Path.Combine(Path.GetDirectoryName(file),".talvori-"+Guid.NewGuid().ToString("N")+".lnk");
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  try{
   dynamic link=shell.CreateShortcut(temp);
   try{
    link.TargetPath=target;
    link.WorkingDirectory=Directory.Exists(target)?target:Path.GetDirectoryName(target);
    link.Save();
   }finally{Marshal.ReleaseComObject(link);}
   File.Move(temp,file);
  }finally{Marshal.ReleaseComObject(shell);if(File.Exists(temp))File.Delete(temp);}
 }
 void Shortcut(Entry f){
  string name=Prompt(T("Create shortcut","ساخت میان‌بر"),f.Name+T(" - Shortcut"," - میان‌بر"));
  if(name==null)return;
  Target(cur.Path,name);
  string file=Target(cur.Path,name.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)?name:name+".lnk");
  WriteShortcut(f.Path,file);Load(cur);
 }
 static void UpdateFlags(string path,FileAttributes initial,bool hide,bool readOnly){
  var now=File.GetAttributes(path);
  if(now!=initial||(now&(FileAttributes.ReparsePoint|FileAttributes.System))!=0)throw new IOException("File changed, linked or protected.");
  var flags=hide?now|FileAttributes.Hidden:now&~FileAttributes.Hidden;
  if((now&FileAttributes.Directory)==0)flags=readOnly?flags|FileAttributes.ReadOnly:flags&~FileAttributes.ReadOnly;
  if(flags!=now)File.SetAttributes(path,flags);
 }
 void FileFlags(Entry f){
  var flags=File.GetAttributes(f.Path);
  var w=new Window{Owner=win,Title=T("Attributes","ویژگی‌ها"),Width=475,Background=B("Paper"),SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  var root=new StackPanel{Margin=new Thickness(20)};w.Content=root;
  var file=Text(f.Path,14,"Brand");file.TextWrapping=TextWrapping.Wrap;root.Children.Add(file);
  Func<string,FileAttributes,CheckBox> option=(text,bit)=>{
   var check=new CheckBox{Content=text,IsChecked=(flags&bit)!=0,Style=(Style)win.Resources["Check"],Margin=new Thickness(0,15,0,4)};
   root.Children.Add(check);return check;
  };
  var hide=option(T("Hidden","مخفی"),FileAttributes.Hidden);
  var read=option(T("Read-only","فقط خواندنی"),FileAttributes.ReadOnly);
  if(f.Dir)read.Visibility=Visibility.Collapsed;
  var row=new WrapPanel{Margin=new Thickness(0,18,0,0)};root.Children.Add(row);
  Mark(Btn(row,"\uE73E",T("Apply","اعمال"),"",()=>w.DialogResult=true),true);
  Btn(row,"",L("Cancel"),"Esc",w.Close).IsCancel=true;
  FrameDialog(w);if(w.ShowDialog()!=true)return;
  UpdateFlags(f.Path,flags,hide.IsChecked==true,read.IsChecked==true);Load(cur);
 }
 async void Checksum(Entry f){
  try{
   string value=await Task.Run(()=>BitConverter.ToString(Convert.FromBase64String(Hash(f.Path,System.Threading.CancellationToken.None))).Replace("-","").ToLowerInvariant());
   if(Dialog(win,"SHA-256",f.Name+"\n\n"+value,T("Copy","کپی"),L("Close")))Clipboard.SetText(value);
  }catch(Exception ex){Error(ex);}
 }
}
