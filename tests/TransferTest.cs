using System;
using System.IO;
using System.Threading;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
partial class App{
 async void CheckPage(){
  await Task.Delay(500);
  string log="../tests/transfers.txt";
  try{
   string root=cur.Path,src=Path.Combine(root,"src"),dest=Path.Combine(root,"dest"),other=Path.Combine(root,"other");
   Directory.CreateDirectory(src);Directory.CreateDirectory(dest);Directory.CreateDirectory(other);
   for(int i=0;i<400;i++)File.WriteAllText(Path.Combine(src,"example"+i+".txt"),"sample");
   var state=new TalvoriProgress();
   Exception problem=null;
   var worker=new Thread(()=>{try{state.Run(IntPtr.Zero,new[]{src},dest,false,false);}catch(Exception e){problem=e;}});
   worker.SetApartmentState(ApartmentState.STA);worker.Start();
   while(worker.IsAlive)await Task.Delay(80);
   if(problem!=null)throw problem;
   File.WriteAllText(log,"copy "+state.known+" "+state.name+" "+state.items+"/"+state.itemTotal+" "+state.byteTotal+" "+state.fraction+" "+state.aborted);
   var partial=Path.Combine(root,"partial");Directory.CreateDirectory(partial);
   var progress=new TalvoriProgress();
   var trial=new Thread(()=>{try{progress.Run(IntPtr.Zero,new[]{src},partial,false,false);}catch(Exception e){File.AppendAllText(log," cancel result "+e.Message);}});
   trial.SetApartmentState(ApartmentState.STA);trial.Start();
   while(trial.IsAlive&&progress.items<10)await Task.Delay(15);
   progress.paused=true;await Task.Delay(300);ulong before=progress.items;await Task.Delay(600);
   File.AppendAllText(log," pause "+before+" to "+progress.items);
   progress.paused=false;await Task.Delay(230);
   File.AppendAllText(log," resume "+progress.items);
   progress.cancelled=true;
   while(trial.IsAlive)await Task.Delay(50);
   File.AppendAllText(log," actual "+Directory.GetFiles(Path.Combine(partial,"src")).Length+" cancel "+progress.items+" aborted "+progress.aborted);
   var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(260)};
   timer.Tick+=(s,e)=>{
    if(win.OwnedWindows.Count==0)return;
    var w=win.OwnedWindows[0];
    if(w.ActualWidth==0)return;
    var r=new RenderTargetBitmap((int)w.ActualWidth,(int)w.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);r.Render(w);
    var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(r));using(var stream=File.Create("../tests/transfer.png"))enc.Save(stream);
   };
   timer.Start();
   Transfer(Directory.GetFiles(src),other,true);
   timer.Stop();
   File.AppendAllText(log," move "+Directory.GetFiles(other).Length+" remaining "+Directory.GetFiles(src).Length);
  }catch(Exception ex){File.AppendAllText(log,ex.ToString());}
  win.Close();
 }
}


