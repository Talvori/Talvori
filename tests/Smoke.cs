using System;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
partial class App{
 async void Smoke(){
  try{
   await Task.Delay(1200);
   if(File.Exists(Path.Combine(config,"test +# آهنگ.mp3"))){
    foreach(string ext in new[]{".mp3",".m4a",".wav"}){
     var audio=cur.All.First(x=>x.Ext==ext);cur.List.SelectedItem=audio;
     for(int i=0;i<50&&(track==null||track.Duration.TotalSeconds<1);i++)await Task.Delay(100);
     if(track==null||track.Duration.TotalSeconds<2)throw new Exception("audio duration "+ext);
     var panel=(StackPanel)((Border)S("Info").Children[0]).Child;
     var play=panel.Children.OfType<StackPanel>().SelectMany(x=>x.Children.OfType<Button>()).First(x=>(string)x.ToolTip=="Play / pause");
     var seek=panel.Children.OfType<Slider>().First();
     if(!play.IsEnabled||!seek.IsEnabled||seek.Maximum<2||panel.Children.OfType<DockPanel>().First().Children.OfType<TextBlock>().Last().Text=="–:––")throw new Exception("audio controls "+ext);
     track.Volume=0;play.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Task.Delay(650);
     if(track.Position.TotalMilliseconds<150)throw new Exception("play "+ext);
     play.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));seek.Value=1.7;await Task.Delay(300);
     if(track.Position.TotalSeconds<1.3)throw new Exception("seek "+ext);
     cur.List.UnselectAll();
    }
   }
   if(StartFolder()!=Dashboard)throw new Exception("startup");
   var cells=new StackPanel();NotebookView(cells,"{\"cells\":[{\"cell_type\":\"code\",\"source\":[\"print(42)\"]},{\"cell_type\":\"markdown\",\"source\":\"# Note\"}]}");
   if(cells.Children.Count<4)throw new Exception("notebook");
   SelectPrefix("s");var first=cur.Selected;SelectPrefix("s");
   if(first==null||cur.Selected==null||first==cur.Selected||!cur.Selected.Name.StartsWith("s"))throw new Exception("type cycle "+(first==null?"-":first.Name)+" / "+(cur.Selected==null?"-":cur.Selected.Name));
   cur.List.UnselectAll();
   var cmd=FolderTool(" CMD.exe ");
   if(cmd.WorkingDirectory!=cur.Path||cmd.UseShellExecute||cmd.FileName!=Path.Combine(Environment.SystemDirectory,"cmd.exe")||cmd.Arguments!="")throw new Exception("cmd launch");
   cmd.CreateNoWindow=true;cmd.RedirectStandardOutput=true;cmd.Arguments="/d /c cd";
   using(var process=System.Diagnostics.Process.Start(cmd)){
    if(process.StandardOutput.ReadToEnd().Trim()!=cur.Path)throw new Exception("cmd working directory");
   }
   if(FolderTool("cmd & echo test")!=null||FolderTool(@".\cmd")!=null)throw new Exception("address parsing");
   if(codeExe!=null&&FolderTool("code .").Arguments!=".")throw new Exception("code launch");
   var photo=cur.All.First(x=>x.Ext==".png");
   if(photo.Thumb==null||photo.FileVis!=Visibility.Collapsed)throw new Exception("list thumbnail");
   Gallery(cur);await Task.Delay(250);
   if(!cur.Tiles||photo.FileVis!=Visibility.Collapsed)throw new Exception("gallery thumbnail");
   Gallery(cur);
   var python=cur.All.First(x=>x.Ext==".py");
   if(python.Badge==cur.All.First(x=>x.Ext==".md").Badge)throw new Exception("file badges");
   if(!Match(python,"*.py")||Match(python,"*.md")||!Match(python,"s?mple.py"))throw new Exception("wildcard");
   cur.List.SelectedItem=python;SelectInverse();
   if(cur.Selection.Contains(python)||cur.Selection.Length!=cur.List.Items.Count-1)throw new Exception("inverse selection");
   cur.List.UnselectAll();
   var probe=win.Dispatcher.BeginInvoke(new Action(async ()=>{
    await Task.Delay(500);
    var picker=win.OwnedWindows.Cast<Window>().First(w=>w.Title=="Picker");
    var choices=Child<ListBox>(picker);
    if(choices.Items.Count<2){picker.Close();return;}
    choices.SelectedIndex=0;
    var panel=(DockPanel)((DockPanel)((Border)picker.Content).Child).Children[1];
    ((Button)((StackPanel)panel.Children[1]).Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   }),System.Windows.Threading.DispatcherPriority.ApplicationIdle);
   if(PickFolder(win,cur.Path,"Picker")==null)throw new Exception("folder picker");
   bool opened=false;
   var pending=win.Dispatcher.BeginInvoke(new Action(()=>{
    var studio=win.OwnedWindows.Cast<Window>().First(w=>w.Title.Contains("Studio"));
    studio.UpdateLayout();
    var editor=Child<ICSharpCode.AvalonEdit.TextEditor>(studio);
    opened=editor.Text.Contains("print(42)")&&editor.SyntaxHighlighting!=null;
    var layout=(DockPanel)((DockPanel)((Border)studio.Content).Child).Children[1];
    var save=(Button)((DockPanel)layout.Children[0]).Children[0];
    editor.AppendText("# one");save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    editor.AppendText(" two");save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    studio.Close();
   }),System.Windows.Threading.DispatcherPriority.ApplicationIdle);
   var choose=win.Dispatcher.BeginInvoke(new Action(()=>{
    var dialog=win.OwnedWindows.Cast<Window>().First(w=>w.Title=="Talvori Studio");
    dialog.DialogResult=true;
   }),System.Windows.Threading.DispatcherPriority.Normal);
   Open(python.Path);
   if(prefs["editor"]!=1)throw new Exception("code preference");
   await Task.Delay(400);if(!opened||!File.ReadAllText(python.Path).EndsWith("# one two"))throw new Exception("editor");
   var markdown=cur.All.First(x=>x.Ext==".md");
   var capture=win.Dispatcher.BeginInvoke(new Action(()=>{
    var studio=win.OwnedWindows.Cast<Window>().First(w=>w.Title.Contains("Studio"));
    var editor=Child<ICSharpCode.AvalonEdit.TextEditor>(studio);
    studio.UpdateLayout();
    var screen=new RenderTargetBitmap((int)studio.ActualWidth,(int)studio.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);screen.Render(studio);
    var image=new PngBitmapEncoder();image.Frames.Add(BitmapFrame.Create(screen));using(var output=File.Create("../tests/studio.png"))image.Save(output);
    studio.Close();
   }),System.Windows.Threading.DispatcherPriority.ApplicationIdle);
   Open(markdown.Path);
   var folder=cur.All.First(x=>x.Name=="Custom");
   var plain=cur.All.First(x=>x.Name=="Plain");
   
   var initial=folder.ShellIcon;initial=plain.ShellIcon;await Task.Delay(700);if(folder.ShellIcon==null||plain.FolderVis!=Visibility.Visible)throw new Exception("icons identical");
   cur.List.SelectedItem=cur.All.First(x=>x.Ext==".html");var selection=cur.Selected;
   var grip=Get<System.Windows.Controls.Primitives.Thumb>("InfoGrip");
   grip.RaiseEvent(new System.Windows.Controls.Primitives.DragDeltaEventArgs(-180,0){RoutedEvent=System.Windows.Controls.Primitives.Thumb.DragDeltaEvent});
   await Task.Delay(450);
   if(Get<ColumnDefinition>("InfoWidth").ActualWidth<430)throw new Exception("drag");
   var savedWidth=preferredWidth;
   win.Width=860;await Task.Delay(160);
   if(Get<Grid>("Panes").ActualWidth<330)throw new Exception("narrow");
   win.Width=1310;await Task.Delay(160);
   if(Math.Abs(Get<ColumnDefinition>("InfoWidth").ActualWidth-savedWidth)>1)throw new Exception("restore");
   var r=new RenderTargetBitmap((int)win.ActualWidth,(int)win.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);r.Render(win);
   var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(r));using(var stream=File.Create("../tests/reader.png"))encoder.Save(stream);
   var path=Path.Combine(plain.Path,"data.txt");
   File.WriteAllText(path,"123456");File.WriteAllText(Path.Combine(cur.Path,"new.txt"),"abc");
   await Task.Delay(2800);
   if(plain.Bytes!=0||cur.Selected!=selection||!cur.All.Any(x=>x.Name=="new.txt"))throw new Exception("manual watcher");
   ReloadSizes();await Task.Delay(800);
   if(cur.All.First(x=>x.Name=="Plain").Bytes!=6)throw new Exception("refresh");
   refreshSeconds=20;cur.Reload.Interval=RefreshInterval();Load(cur);await Task.Delay(750);
   plain=cur.All.First(x=>x.Name=="Plain");
   File.AppendAllText(path,"7");await Task.Delay(2400);
   if(plain.Bytes!=6)throw new Exception("too early");
   await Task.Delay(19000);
   if(plain.Bytes!=7||!cur.All.Contains(plain))throw new Exception("timed refresh");
   refreshSeconds=30;Save();var restored=new App();
   restored.ReadOptions(File.ReadAllLines(Path.Combine(config,"settings.txt")).Skip(1));
   if(restored.refreshSeconds!=30||restored.preferredWidth!=(int)savedWidth)throw new Exception("settings");
   cur.List.UnselectAll();
   foreach(var item in cur.All.Where(x=>x.Ext==".md"||x.Ext==".py"))cur.List.SelectedItems.Add(item);
   var tick=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(180)};
   int steps=0;
   tick.Tick+=(s,e)=>{
    var dialog=win.OwnedWindows.Cast<Window>().FirstOrDefault(x=>x.IsVisible);
    if(dialog==null)return;
    if(steps++==0)Child<TextBox>(dialog).Text="Batch";
    else tick.Stop();
    dialog.DialogResult=true;
   };
   tick.Start();Rename();tick.Stop();
   if(steps!=2||!File.Exists(Path.Combine(cur.Path,"Batch (1).md"))||!File.Exists(Path.Combine(cur.Path,"Batch (2).py")))throw new Exception("batch rename");
   var origin=cur.Path;
   SubmitLocation("Plain");
   if(cur.Path!=Path.Combine(origin,"Plain"))throw new Exception("relative folder");
   SubmitLocation("..");
   if(cur.Path!=origin)throw new Exception("relative parent");
   Go(cur,Dashboard);await Task.Delay(350);
   if(cur.Cards==null||cur.Watch!=null||disks.Count==0)throw new Exception("home");
   var shot=new RenderTargetBitmap((int)win.ActualWidth,(int)win.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);shot.Render(win);
   var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(shot));using(var output=File.Create("../tests/home.png"))png.Save(output);
   History(true);if(cur.Path!=origin||cur.Overview)throw new Exception("history");
   History(false);if(!cur.Overview)throw new Exception("forward");
   File.WriteAllText("../tests/smoke.txt","PASS");
  }catch(Exception ex){File.WriteAllText("../tests/smoke.txt",ex.ToString());}
  win.Close();
 }
}

