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
    opened=Child<TextBox>(((DockPanel)((DockPanel)((Border)studio.Content).Child).Children[1]).Children[4]).Text.Contains("print(42)");
    studio.Close();
   }),System.Windows.Threading.DispatcherPriority.ApplicationIdle);
   Edit(python);
   if(!opened)throw new Exception("editor");
   var folder=cur.All.First(x=>x.Name=="Custom");
   var plain=cur.All.First(x=>x.Name=="Plain");
   
   var initial=folder.FolderIcon;initial=plain.FolderIcon;await Task.Delay(700);if(folder.FolderIcon==null||plain.FolderVis!=Visibility.Visible)throw new Exception("icons identical");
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
   File.WriteAllText("../tests/smoke.txt","PASS");
  }catch(Exception ex){File.WriteAllText("../tests/smoke.txt",ex.ToString());}
  win.Close();
 }
}

