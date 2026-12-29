using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Input;

[ComImport,Guid("947aab5f-0a5c-4c13-b4d6-4bf7836fc9f8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ITalvoriOperation {
 void Advise(IntPtr sink,out uint cookie);
 void Unadvise(uint cookie);
 void SetOperationFlags(uint flags);
 void SetProgressMessage([MarshalAs(UnmanagedType.LPWStr)]string message);
 void SetProgressDialog([MarshalAs(UnmanagedType.Interface)] ITalvoriProgress dialog);
 void SetProperties(IntPtr properties);
 void SetOwnerWindow(IntPtr hwnd);
 void ApplyPropertiesToItem(IntPtr item);
 void ApplyPropertiesToItems(IntPtr items);
 void RenameItem(IntPtr item,IntPtr name,IntPtr sink);
 void RenameItems(IntPtr items,IntPtr name);
 void MoveItem(IntPtr item,IntPtr folder,IntPtr name,IntPtr sink);
 void MoveItems(IntPtr items,IntPtr folder);
 void CopyItem(IntPtr item,IntPtr folder,IntPtr name,IntPtr sink);
 void CopyItems(IntPtr items,IntPtr folder);
 void DeleteItem(IntPtr item,IntPtr sink);
 void DeleteItems(IntPtr items);
 void NewItem(IntPtr folder,uint attrs,IntPtr name,IntPtr template,IntPtr sink);
 void PerformOperations();
 void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)]out bool aborted);
}
[ComVisible(true),Guid("0C9FB851-E5C9-43EB-A370-F0677B13874C"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITalvoriProgress {
 void StartProgressDialog(IntPtr hwnd,uint flags);
 void StopProgressDialog();
 void SetOperation(uint action);
 void SetMode(uint mode);
 void UpdateProgress(ulong points,ulong total,ulong bytes,ulong byteTotal,ulong items,ulong itemTotal);
 void UpdateLocations(IntPtr from,IntPtr to,IntPtr item);
 void ResetTimer();
 void PauseTimer();
 void ResumeTimer();
 void GetMilliseconds(out ulong elapsed,out ulong remaining);
 void GetOperationStatus(out uint state);
}

[ComVisible(true),ClassInterface(ClassInterfaceType.None)]
public class TalvoriProgress:ITalvoriProgress {
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]
 static extern void SHCreateItemFromParsingName(string path,IntPtr context,ref Guid iid,out IntPtr item);
 [DllImport("shell32.dll",PreserveSig=false)]
 static extern void SHGetNameFromIDList(IntPtr pidl,uint kind,out IntPtr name);
 [DllImport("shell32.dll",PreserveSig=false)]
 static extern void SHGetIDListFromObject(IntPtr obj,out IntPtr pidl);
 static IntPtr Item(string path){
  var iid=new Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe");IntPtr result;
  SHCreateItemFromParsingName(path,IntPtr.Zero,ref iid,out result);return result;
 }
 internal volatile bool cancelled,paused;
 internal string name="";
 internal ulong bytes,byteTotal,items,itemTotal;
 internal double fraction;
 internal bool known,aborted;
 internal readonly Stopwatch clock=Stopwatch.StartNew();
 public void StartProgressDialog(IntPtr hwnd,uint flags){}
 public void StopProgressDialog(){}
 public void SetOperation(uint action){}
 public void SetMode(uint mode){}
 public void ResetTimer(){clock.Restart();}
 public void PauseTimer(){clock.Stop();}
 public void ResumeTimer(){clock.Start();}
 public void GetMilliseconds(out ulong elapsed,out ulong remaining){
  elapsed=(ulong)clock.ElapsedMilliseconds;
  remaining=fraction>0?(ulong)(elapsed*(1-fraction)/fraction):0;
 }
 void WaitIfPaused(){if(!paused)return;clock.Stop();while(paused&&!cancelled)Thread.Sleep(40);clock.Start();}
 public void GetOperationStatus(out uint state){WaitIfPaused();state=cancelled?3u:1u;}
 public void UpdateProgress(ulong done,ulong total,ulong size,ulong sizeTotal,ulong count,ulong countTotal){
  WaitIfPaused();
  lock(this){
   bytes=size;byteTotal=sizeTotal;items=count;itemTotal=countTotal;
   known=total>0||sizeTotal>0||countTotal>0;
   fraction=Math.Min(1,total>0?(double)done/total:sizeTotal>0?(double)size/sizeTotal:countTotal>0?(double)count/countTotal:0);
  }
 }
 public void UpdateLocations(IntPtr from,IntPtr to,IntPtr item){
  IntPtr id=IntPtr.Zero,value=IntPtr.Zero;
  try{
   var target=item;if(target==IntPtr.Zero)return;
   SHGetIDListFromObject(target,out id);SHGetNameFromIDList(id,0,out value);
   name=Marshal.PtrToStringUni(value);
  }catch(COMException){}finally{Marshal.FreeCoTaskMem(value);Marshal.FreeCoTaskMem(id);}
 }
 internal void Run(IntPtr owner,string[] paths,string dest,bool move,bool same,bool replace=false){
  var op=(ITalvoriOperation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3AD05575-8857-4850-9277-11B85BDB8E09")));
  IntPtr folder=IntPtr.Zero;
  try{
   op.SetOwnerWindow(owner);
   op.SetOperationFlags(0x40u|0x8000u|(same?8u:0u)|(replace?0x10u:0u));
   op.SetProgressDialog(this);
   if(dest!=null)folder=Item(dest);
   foreach(string file in paths){
    if(cancelled)return;
    var item=Item(file);
    try{
     if(dest==null)op.DeleteItem(item,IntPtr.Zero);
     else if(move)op.MoveItem(item,folder,IntPtr.Zero,IntPtr.Zero);
     else op.CopyItem(item,folder,IntPtr.Zero,IntPtr.Zero);
    }finally{Marshal.Release(item);}
   }
   if(!cancelled){op.PerformOperations();op.GetAnyOperationsAborted(out aborted);}
  }finally{
   if(folder!=IntPtr.Zero)Marshal.Release(folder);
   Marshal.FinalReleaseComObject(op);
  }
 }
}

partial class App{
 bool ProgressWindow(string[] paths,string dest,bool move,bool same,bool replace=false){
  string title=L(dest==null?"Deleting":move?"Moving":"Copying");
  var state=new TalvoriProgress{name=Path.GetFileName(paths[0])};
  var w=new Window{Owner=win,Title=title,Width=493,WindowStartupLocation=WindowStartupLocation.CenterOwner,
   WindowStyle=WindowStyle.None,SizeToContent=SizeToContent.Height,AllowsTransparency=true,Background=Brushes.Transparent,
   ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Resources=win.Resources};
  var body=new StackPanel{Margin=new Thickness(24)};
  w.Content=new Border{Background=B("Paper"),BorderBrush=B("Edge"),BorderThickness=new Thickness(1),Margin=new Thickness(12),
   CornerRadius=new CornerRadius(17),Child=body,Effect=new System.Windows.Media.Effects.DropShadowEffect{ShadowDepth=2,BlurRadius=17,Opacity=.24}};
  var top=new DockPanel();body.Children.Add(top);
  var controls=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(controls,Dock.Right);top.Children.Add(controls);
  var pause=Btn(controls,"\uE769","","Pause",()=>{});
  var cancel=Btn(controls,"\uE711","","Cancel operation",()=>{});
  var badge=new Border{Width=39,Height=39,Background=B("Tint"),CornerRadius=new CornerRadius(12),Margin=new Thickness(0,0,12,0)};
  var glyph=Icon(dest==null?"\uE74D":move?"\uE8DE":"\uE8C8",18);glyph.Foreground=B("Brand");glyph.HorizontalAlignment=HorizontalAlignment.Center;
  badge.Child=glyph;top.Children.Add(badge);
  var heading=Text(title,19);heading.FontWeight=FontWeights.SemiBold;top.Children.Add(heading);
  heading.MouseLeftButtonDown+=(s,e)=>w.DragMove();
  var location=Text(dest==null?Path.GetDirectoryName(paths[0]):"To  "+dest,12,"Muted");
  location.ToolTip=location.Text;location.Margin=new Thickness(0,16,0,6);body.Children.Add(location);
  var line=new DockPanel();body.Children.Add(line);
  var percent=Text("Preparing…",21,"Brand");percent.FontWeight=FontWeights.SemiBold;line.Children.Add(percent);
  var rate=Text("",13,"Muted");rate.HorizontalAlignment=HorizontalAlignment.Right;line.Children.Add(rate);
  var chart=new Grid{Height=76,Background=B("Rail"),ClipToBounds=true,Margin=new Thickness(0,10,0,0)};body.Children.Add(chart);
  var graph=new System.Windows.Shapes.Polygon{Fill=B("Tint"),Stroke=B("Brand"),StrokeThickness=1.5};
  chart.Children.Add(graph);
  var bar=new ProgressBar{Height=5,Maximum=1,IsIndeterminate=true,BorderThickness=new Thickness(0),Foreground=B("Brand"),Background=B("Edge")};
  body.Children.Add(bar);
  var name=Text("",13);name.Margin=new Thickness(0,14,0,5);body.Children.Add(name);
  var detail=Text("",12,"Muted");body.Children.Add(detail);
  bool finished=false;
  Action stop=()=>{state.cancelled=true;state.paused=false;pause.IsEnabled=cancel.IsEnabled=false;heading.Text=L("Cancelling…");};
  cancel.Click+=(s,e)=>stop();
  pause.Click+=(s,e)=>{
   state.paused=!state.paused;pause.Content=Icon(state.paused?"\uE768":"\uE769");
   pause.ToolTip=state.paused?"Resume":"Pause";heading.Text=state.paused?L("Paused"):title;
  };
  w.Closing+=(s,e)=>{if(!finished){e.Cancel=true;stop();}};
  w.KeyDown+=(s,e)=>{if(e.Key==Key.Escape)stop();};
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};
  int sampleCount=0;var samples=new double[48];double last=0;long tick=0;
  timer.Tick+=(s,e)=>{
   lock(state){
    name.Text=state.name;name.ToolTip=state.name;
    if(!state.known||state.paused||state.cancelled)return;
    bar.IsIndeterminate=false;bar.Value=state.fraction;
    percent.Text=(state.fraction*100).ToString("0")+"%";
    bool volume=dest!=null&&state.byteTotal>0;
    double value=volume?state.bytes:state.items;
    long now=state.clock.ElapsedMilliseconds;
    double speed=Math.Max(0,value-last)*1000/Math.Max(1,now-tick);last=value;tick=now;
    rate.Text=volume?Size((long)speed)+"/s":speed.ToString("N0")+" items/s";
    sampleCount=Math.Min(samples.Length,sampleCount+1);
    Array.Copy(samples,1,samples,0,samples.Length-1);samples[samples.Length-1]=speed;
    var points=new PointCollection();double max=1;foreach(double d in samples)max=Math.Max(d,max);
    points.Add(new Point(-2,80));
    points.Add(new Point(0,75-67*samples[samples.Length-sampleCount]/max));
    for(int i=0;i<sampleCount;i++)points.Add(new Point((i+1)*chart.ActualWidth/sampleCount,75-67*samples[samples.Length-sampleCount+i]/max));
    points.Add(new Point(chart.ActualWidth+2,80));graph.Points=points;
    ulong elapsed,remaining;state.GetMilliseconds(out elapsed,out remaining);
    detail.Text=state.items.ToString("N0")+" / "+state.itemTotal.ToString("N0")+" items"+
     (volume?"    •    "+Size((long)state.bytes)+" / "+Size((long)state.byteTotal):"")+
     (elapsed>1200&&remaining>0&&remaining<86400000?"    •    ~"+TimeSpan.FromMilliseconds(remaining).ToString(@"hh\:mm\:ss")+" left":"");
   }
  };
  Exception failure=null;
  w.Loaded+=(s,e)=>{
   var owner=new System.Windows.Interop.WindowInteropHelper(w).Handle;
   var thread=new Thread(()=>{
    try{state.Run(owner,paths,dest,move,same,replace);}
    catch(Exception ex){failure=ex;}
    finally{w.Dispatcher.BeginInvoke(new Action(()=>{finished=true;timer.Stop();w.Close();}));}
   });
   thread.SetApartmentState(ApartmentState.STA);thread.Start();timer.Start();
  };
  w.ShowDialog();
  if(failure!=null&&!(state.cancelled&&failure.HResult==unchecked((int)0x800704C7)))throw failure;
  if(state.aborted&&!state.cancelled)Dialog(win,"Operation incomplete","Some items were skipped or the operation was cancelled.","OK",null);
  return !state.cancelled&&!state.aborted;
 }
}

