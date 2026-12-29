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
 void Open(string path){if(D.Exists(path))Go(cur,path);else Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
 void Context(){
 var f=cur.Selected;if(f==null){Menu(null,"New folder",(A)(()=>Create(true)),"Paste",(A)Paste,"Refresh",(A)ReloadSizes,"Pin this folder",(A)(()=>Pin(cur.Path)),"Open terminal",(A)Terminal,"Open in Explorer",(A)(()=>Process.Start("explorer.exe","\""+cur.Path+"\"")));return;}
 var m=new List<object>{"Open",(A)(()=>Open(f.Path))};
 if(f.Dir)m.AddRange(new object[]{"Open in new tab",(A)(()=>NewTab(f.Path)),"Pin to sidebar",(A)(()=>Pin(f.Path))});
 else m.AddRange(new object[]{"Open with…",(A)(()=>Process.Start("rundll32.exe","shell32.dll,OpenAs_RunDLL \""+f.Path+"\""))});
 if(f.Ext==".zip")m.AddRange(new object[]{"Extract to new folder",(A)Extract});
 if(tab.Two!=null)m.AddRange(new object[]{"Copy to other pane",(A)(()=>Transfer(cur.Selection.Select(x=>x.Path).ToArray(),(cur==tab.One?tab.Two:tab.One).Path,false))});
 m.AddRange(new object[]{"",null,"Cut     Ctrl+X",(A)(()=>Copy(true)),"Copy     Ctrl+C",(A)(()=>Copy(false)),"Copy path",(A)(()=>Clipboard.SetText(string.Join(Environment.NewLine,cur.Selection.Select(x=>x.Path)))),"Rename     F2",(A)Rename,"Compress to ZIP",(A)Zip,"Move to Recycle Bin",(A)Delete,"",null,"Show in Explorer",(A)(()=>Process.Start("explorer.exe","/select,\""+f.Path+"\"")),"Properties",(A)(()=>Properties(f.Path))});
 Menu(null,m.ToArray());}
 void More(Button b){Menu(b,"Settings",(A)Settings,"Compare folders…",(A)Compare,"Find duplicates here",(A)Duplicates,"Select all    Ctrl+A",(A)(()=>cur.List.SelectAll()),hidden?"Hide hidden items":"Show hidden items",(A)(()=>{hidden=!hidden;prefs["hidden"]=hidden?1:0;Save();Load(tab.One);if(tab.Two!=null)Load(tab.Two);}),"Pin folder",(A)(()=>Pin(cur.Path)),"Open terminal",(A)Terminal,"Open in Explorer",(A)(()=>Process.Start("explorer.exe","\""+cur.Path+"\"")),"Light / dark",(A)(()=>{dark=!dark;Theme();Save();Preview();}),"Shortcuts and search",(A)(()=>MessageBox.Show(win,"Ctrl+T / W   New / close tab\nCtrl+L   Path    •    Ctrl+F   Search\nEnter in search    Include subfolders\next:pdf    type:image    >50mb    <1gb    -exclude\nCtrl+G   Gallery    •    F6   Split    •    Alt+P   Inspector\nCtrl+Shift+N   New folder    •    F2   Rename\nF5   Refresh sizes    •    Ctrl+H   Hidden files\nDrag to copy, Shift+drag to move.\n≥ means unreadable items or skipped links.\nSize bars are relative to the largest item.","Talvori  •  Quick guide")));}
 void Terminal(){Process.Start(new ProcessStartInfo("powershell.exe"){WorkingDirectory=cur.Path,UseShellExecute=false});}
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
 try{ProgressWindow(paths,dest,move,same);}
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
 var ok=new Button{Content="OK",IsDefault=true,Height=32,Width=86,HorizontalAlignment=HorizontalAlignment.Right};ok.Click+=(o,e)=>w.DialogResult=true;s.Children.Add(ok);w.Loaded+=(o,e)=>{t.Focus();t.SelectAll();};return w.ShowDialog()==true?t.Text:null;}
 string Target(string dir,string name){if(name==null)return null;if(string.IsNullOrWhiteSpace(name)||name.IndexOfAny(P.GetInvalidFileNameChars())>=0||name.EndsWith(".")||name!=name.Trim()||Regex.IsMatch(name,@"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)",RegexOptions.IgnoreCase))throw new IOException("Invalid name.");return P.Combine(dir,name);}
 void Create(bool folder){var path=Target(cur.Path,Prompt(folder?"New folder":"New file",folder?"New folder":"Note.txt"));if(path==null)return;if(D.Exists(path)||F.Exists(path))throw new IOException("Name already exists.");if(folder)D.CreateDirectory(path);else F.Open(path,FileMode.CreateNew).Dispose();Load(cur);}
 void Rename(){var f=cur.Selected;if(f==null||cur.Selection.Length!=1)return;var path=Target(P.GetDirectoryName(f.Path),Prompt("Rename",f.Name));if(path==null||path==f.Path)return;if(f.Dir)D.Move(f.Path,path);else F.Move(f.Path,path);Load(cur);}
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
 if(mods==ModifierKeys.Control)switch(k){case Key.OemComma:a=Settings;break;case Key.G:a=()=>Gallery(cur);break;case Key.T:a=()=>NewTab(cur.Path);break;case Key.W:a=()=>CloseTab(tab);break;case Key.Tab:a=()=>Switch(tabs[(tabs.IndexOf(tab)+1)%tabs.Count]);break;case Key.F:a=()=>{Get<TextBox>("Query").Focus();Get<TextBox>("Query").SelectAll();};break;case Key.L:a=Address;break;case Key.A:a=()=>cur.List.SelectAll();break;case Key.C:a=()=>Copy(false);break;case Key.X:a=()=>Copy(true);break;case Key.V:a=Paste;break;case Key.H:a=()=>{hidden=!hidden;prefs["hidden"]=hidden?1:0;Save();Load(tab.One);if(tab.Two!=null)Load(tab.Two);};break;}
 else if(mods==ModifierKeys.Alt)switch(k){case Key.Up:a=Up;break;case Key.Left:a=()=>History(true);break;case Key.Right:a=()=>History(false);break;case Key.P:a=TogglePreview;break;case Key.Enter:if(cur.Selected!=null)a=()=>Properties(cur.Selected.Path);break;}
 else if(mods==(ModifierKeys.Control|ModifierKeys.Shift)&&k==Key.N)a=()=>Create(true);
 else if(mods==ModifierKeys.None)switch(k){case Key.F1:a=Guide;break;case Key.Back:a=Up;break;case Key.F2:a=Rename;break;case Key.F5:a=ReloadSizes;break;case Key.F6:a=Split;break;case Key.Delete:a=Delete;break;case Key.Space:a=TogglePreview;break;case Key.Enter:if(cur.Selected!=null)a=()=>Open(cur.Selected.Path);break;case Key.Escape:a=()=>{cur.Filter="All";Mark(filterBtn,false);Get<TextBox>("Query").Clear();cur.List.UnselectAll();Refresh(cur);};break;}
 if(a!=null){e.Handled=true;Safe(a);}}
}


