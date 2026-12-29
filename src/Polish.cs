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
 static T Child<T>(DependencyObject parent) where T:DependencyObject{
 if(parent==null)return null;
 for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){var x=VisualTreeHelper.GetChild(parent,i);var found=x as T??Child<T>(x);if(found!=null)return found;}return null;}
 void Smooth(Window window){
 ScrollViewer active=null;double goal=0,from=0;var clock=new Stopwatch();
 var timer=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(15)};
 timer.Tick+=(s,e)=>{if(active==null||!active.IsVisible){timer.Stop();return;}
 double t=Math.Min(1,clock.Elapsed.TotalMilliseconds/175);active.ScrollToVerticalOffset(from+(goal-from)*(1-Math.Pow(1-t,3)));if(t>=1){timer.Stop();active=null;}};
 window.PreviewMouseDown+=(s,e)=>{timer.Stop();active=null;};
 window.Closed+=(s,e)=>timer.Stop();
 window.PreviewMouseWheel+=(s,e)=>{
 if(On("motion"))return;
 if(window==win&&page!=null&&page.IsMouseOver)return;
 var x=e.OriginalSource as DependencyObject;
 while(x is Visual){
 var v=x as ScrollViewer;
 if(v!=null&&v.ScrollableHeight>0){
 double start=active==v?goal:v.VerticalOffset;if((start<=0&&e.Delta>0)||(start>=v.ScrollableHeight&&e.Delta<0)){x=VisualTreeHelper.GetParent(x);continue;}
 goal=Math.Max(0,Math.Min(v.ScrollableHeight,start-e.Delta*.46));
 from=v.VerticalOffset;active=v;clock.Restart();timer.Start();e.Handled=true;return;}
 x=VisualTreeHelper.GetParent(x);}
 };}
 bool Dialog(Window owner,string title,string msg,string yes,string no){
 var w=new Window{Title=title,Owner=owner,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,WindowStartupLocation=WindowStartupLocation.CenterOwner,SizeToContent=SizeToContent.Height,Width=435,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,Resources=win.Resources};
 var stack=new StackPanel{Margin=new Thickness(24)};
 var border=new Border{CornerRadius=new CornerRadius(17),Background=B("Paper"),BorderBrush=B("Edge"),BorderThickness=new Thickness(1),Child=stack,Margin=new Thickness(12),Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=19,ShadowDepth=3,Opacity=.22}};
 w.Content=border;var badge=new Border{Background=B("Tint"),CornerRadius=new CornerRadius(13),Width=44,Height=44,HorizontalAlignment=HorizontalAlignment.Left};var icon=Icon("\uE946",22);icon.Foreground=B("Brand");icon.HorizontalAlignment=HorizontalAlignment.Center;badge.Child=icon;stack.Children.Add(badge);
 var heading=Text(title,19);heading.FontWeight=FontWeights.SemiBold;heading.Margin=new Thickness(0,14,0,8);stack.Children.Add(heading);
 var body=Text(msg,14,"Muted");body.TextWrapping=TextWrapping.Wrap;body.TextTrimming=TextTrimming.None;
 stack.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=315});
 var line=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,22,0,0)};stack.Children.Add(line);
 if(no!=null)Btn(line,"",no,no,()=>w.DialogResult=false).MinWidth=89;
 var ok=Btn(line,"",yes,yes,()=>w.DialogResult=true);ok.MinWidth=100;ok.Background=Paint("#087763");ok.Foreground=Brushes.White;ok.IsDefault=no==null;
 w.KeyDown+=(s,e)=>{if(e.Key==Key.Escape)w.Close();};Smooth(w);Fade(border);return w.ShowDialog()==true;}
 DispatcherTimer progress;
 static string Stamp(TimeSpan t){return t.ToString(t.TotalHours>=1?@"h\:mm\:ss":@"mm\:ss");}
 void Player(Entry f,int v){
 bool audio=f.Kind=="Audio",playing=false,updating=false,repeat=false;
 var host=S("Info");var panel=new StackPanel{Margin=new Thickness(14)};
 var box=new Border{CornerRadius=new CornerRadius(17),Background=new LinearGradientBrush(PaintColor(audio?"#146955":"#16463F"),PaintColor("#0B2426"),68),Child=panel};host.Children.Add(box);
 var media=player=new MediaElement{Height=audio?0:159,Stretch=Stretch.Uniform,Volume=levels[prefs["volume"]]/100d,LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Close,ScrubbingEnabled=true};
 panel.Children.Add(media);
 Func<string,double,TextBlock> white=(s,n)=>new TextBlock{Text=s,FontSize=n,Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
 if(audio){
 var art=new Grid{Height=154};
 for(int i=0;i<9;i++){int d=144-i*10;art.Children.Add(new System.Windows.Shapes.Ellipse{Width=d,Height=d,Fill=i==0?Paint("#102324"):Brushes.Transparent,Stroke=Paint("#315053"),StrokeThickness=1});}
 art.Children.Add(new System.Windows.Shapes.Ellipse{Width=60,Height=60,Fill=new LinearGradientBrush(Colors.Coral,Colors.Gold,50)});
 var note=Icon("\uE8D6",26);note.HorizontalAlignment=HorizontalAlignment.Center;note.Foreground=Brushes.White;art.Children.Add(note);panel.Children.Add(art);}
 var title=white(P.GetFileNameWithoutExtension(f.Name),16);title.FontWeight=FontWeights.SemiBold;title.Margin=new Thickness(0,10,0,2);panel.Children.Add(title);
 var sub=white(f.Ext.TrimStart('.').ToUpperInvariant()+"   /   "+f.Size,11.5);sub.Opacity=.78;panel.Children.Add(sub);
 var seek=new Slider{Minimum=0,Maximum=1,IsMoveToPointEnabled=true,Margin=new Thickness(0,12,0,0)};panel.Children.Add(seek);
 var times=new DockPanel();var now=white("0:00",11);var end=white("–:––",11);end.HorizontalAlignment=HorizontalAlignment.Right;times.Children.Add(now);times.Children.Add(end);panel.Children.Add(times);
 Func<StackPanel> row=()=>{var r=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,Orientation=Orientation.Horizontal,Margin=new Thickness(0,7,0,0)};panel.Children.Add(r);return r;};
 Func<Panel,string,string,A,Button> control=(r,g,t,click)=>{var b=Btn(r,g,"",t,click);b.Foreground=Brushes.White;b.Padding=new Thickness(6,0,6,0);return b;};
 var controls=row();var speed=control(controls,"","Playback speed",()=>{});speed.Content="1×";speed.FontSize=11;
 double[] rates={1,1.25,1.5,2,.75};int rate=0;speed.Click+=(s,e)=>{media.SpeedRatio=rates[++rate%5];speed.Content=media.SpeedRatio+"×";};
 Action<double> jump=n=>{if(media.NaturalDuration.HasTimeSpan)media.Position=TimeSpan.FromSeconds(Math.Min(media.NaturalDuration.TimeSpan.TotalSeconds,Math.Max(0,media.Position.TotalSeconds+n)));};
 control(controls,"\uE892","Back 10 seconds",()=>jump(-10));
 var play=control(controls,"\uE768","Play / pause",()=>{});play.Background=Paint("#118C73");play.Width=45;play.Height=40;
 Action<bool> set=on=>{playing=on;play.Content=Icon(on?"\uE769":"\uE768",19);if(on){media.Play();progress.Start();}else{media.Pause();progress.Stop();}};
 play.Click+=(s,e)=>set(!playing);media.MouseLeftButtonDown+=(s,e)=>set(!playing);
 control(controls,"\uE893","Forward 10 seconds",()=>jump(10));
 var loop=control(controls,"\uE8EE","Repeat",()=>{});loop.Opacity=.55;loop.Click+=(s,e)=>{repeat=!repeat;loop.Opacity=repeat?1:.55;loop.Background=repeat?Paint("#166759"):Brushes.Transparent;};
 var sound=row();var mute=control(sound,"\uE767","Mute",()=>{});mute.Click+=(s,e)=>{media.IsMuted=!media.IsMuted;mute.Content=Icon(media.IsMuted?"\uE74F":"\uE767");};
 var volume=new Slider{Width=132,Value=levels[prefs["volume"]],Maximum=100,IsMoveToPointEnabled=true,VerticalAlignment=VerticalAlignment.Center};sound.Children.Add(volume);var pct=white(volume.Value+"%",11);sound.Children.Add(pct);
 volume.ValueChanged+=(s,e)=>{media.Volume=volume.Value/100;pct.Text=(int)volume.Value+"%";};
 seek.ValueChanged+=(s,e)=>{if(!updating&&media.NaturalDuration.HasTimeSpan){media.Position=TimeSpan.FromSeconds(seek.Value);now.Text=Stamp(media.Position);}};
 progress=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(220)};progress.Tick+=(s,e)=>{if(v!=version||seek.IsMouseCaptureWithin)return;updating=true;seek.Value=media.Position.TotalSeconds;now.Text=Stamp(media.Position);updating=false;};
 media.MediaOpened+=(s,e)=>{if(v!=version)return;if(media.NaturalDuration.HasTimeSpan){end.Text=Stamp(media.NaturalDuration.TimeSpan);seek.Maximum=media.NaturalDuration.TimeSpan.TotalSeconds;}if(!audio)sub.Text+="   /   "+media.NaturalVideoWidth+" × "+media.NaturalVideoHeight;};
 media.MediaEnded+=(s,e)=>{if(v!=version)return;media.Position=TimeSpan.Zero;seek.Value=0;set(repeat);};
 media.MediaFailed+=(s,e)=>{if(v==version){progress.Stop();sub.Text="Cannot play this file • try Open";play.IsEnabled=false;}};
 media.Source=new Uri(f.Path);media.Pause();
 if(!audio){var wide=Btn(host,"\uE740","Expand player","Toggle wide preview",()=>{var col=Get<ColumnDefinition>("InfoWidth");bool expand=col.ActualWidth<400;widePlayer=expand;ResizeInfo();media.Height=expand?Math.Min(390,win.ActualHeight*.41):159;});wide.Margin=new Thickness(0,7,0,0);}
 }
 static Color PaintColor(string hex){return (Color)ColorConverter.ConvertFromString(hex);}
}


