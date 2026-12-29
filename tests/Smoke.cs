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
   var photo=cur.All.First(x=>x.Ext==".png");
   if(photo.Thumb==null||photo.FileVis!=Visibility.Collapsed)throw new Exception("list thumbnail");
   Gallery(cur);await Task.Delay(250);
   if(!cur.Tiles||photo.FileVis!=Visibility.Collapsed)throw new Exception("gallery thumbnail");
   Gallery(cur);
   var python=cur.All.First(x=>x.Ext==".py");
   if(python.Badge==cur.All.First(x=>x.Ext==".md").Badge)throw new Exception("file badges");
   bool opened=false;
   var pending=win.Dispatcher.BeginInvoke(new Action(()=>{
    var studio=win.OwnedWindows.Cast<Window>().First(w=>w.Title.Contains("Studio"));
    studio.UpdateLayout();
    opened=Child<TextBox>(((DockPanel)studio.Content).Children[4]).Text.Contains("print(42)");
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
   File.WriteAllText("../tests/smoke.txt","PASS");
  }catch(Exception ex){File.WriteAllText("../tests/smoke.txt",ex.ToString());}
  win.Close();
 }
}

