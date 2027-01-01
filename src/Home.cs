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
 internal const string Dashboard="talvori:home";
 string Caption(Pane p){return p.Overview?L("Home"):Short(p.Path);}
 sealed class Disk {
  public string Path,Label;
  public long Total,Free;
 }
 List<Disk> disks=new List<Disk>();
 bool readingDisks;
 async void ReadDrives(){
  if(readingDisks)return;
  readingDisks=true;
  try{
   disks=await Task.Run(()=>{
    var result=new List<Disk>();
    foreach(var d in DriveInfo.GetDrives()){
     string letter=d.Name.Substring(0,2);
     var disk=new Disk{Path=d.Name,Label=letter};
     result.Add(disk);
     try{
      if(d.DriveType!=DriveType.Fixed&&d.DriveType!=DriveType.Removable)continue;
      if(!d.IsReady)continue;
      string label=d.VolumeLabel;
      disk.Label=(label==""?"Local Disk":label)+" ("+letter+")";
      disk.Free=d.TotalFreeSpace;disk.Total=d.TotalSize;
     }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    return result;
   });
   Side();RedrawHome();
  }catch(IOException){}finally{readingDisks=false;}
 }
 void DiskContent(Button b,Disk d,bool rail){
  var body=new StackPanel();
  var row=new DockPanel();
  var icon=Icon("\uEDA2",rail?15:19);
  icon.Margin=new Thickness(0,0,8,0);row.Children.Add(icon);
  var name=Text(d.Label,rail?12:14);name.FontWeight=FontWeights.SemiBold;
  if(d.Total>0){
   long used=d.Total-d.Free;
   double ratio=(double)used/d.Total;
   var pct=Text(ratio.ToString("0%"),12,"Brand");
   pct.Margin=new Thickness(4,0,0,0);DockPanel.SetDock(pct,Dock.Right);row.Children.Add(pct);
   row.Children.Add(name);body.Children.Add(row);
   var meter=new Grid{Height=rail?4:6,Margin=new Thickness(0,7,0,4),Background=rail?Paint("#345954"):B("Edge")};
   meter.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(ratio,GridUnitType.Star)});
   meter.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1-ratio,GridUnitType.Star)});
   meter.Children.Add(new Border{Background=Paint(ratio>.9?"#ED735D":ratio>.8?"#EBA94B":"#39B697"),CornerRadius=new CornerRadius(3)});
   body.Children.Add(meter);
   string size=Size(used)+" / "+Size(d.Total);
   string free=Size(d.Free)+T(" free"," آزاد");
   body.Children.Add(Text(size,rail?10.8:12,"Muted"));
   if(!rail)body.Children.Add(Text(free,12,"Brand"));
   b.ToolTip=d.Label+"\n"+size+"  ·  "+free;
  }else{row.Children.Add(name);body.Children.Add(row);}
  b.Content=body;b.Height=rail?65:105;
 }
 readonly Dictionary<string,int> visits=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
 bool visitsLoaded,visited;
 void Visit(string path){
  if(!visitsLoaded){
   visitsLoaded=true;
   try{foreach(var line in F.ReadLines(P.Combine(config,"visits.txt")).Take(60)){
    var parts=line.Split('\t');int n;
    if(parts.Length==2&&int.TryParse(parts[0],out n)&&P.IsPathRooted(parts[1]))visits[parts[1]]=n;
   }}catch(IOException){}catch(UnauthorizedAccessException){}
  }
  if(path==null)return;
  int count;visits.TryGetValue(path,out count);visits[path]=count+1;visited=true;
  if(visits.Count>60)visits.Remove(visits.Where(x=>x.Key!=path).OrderBy(x=>x.Value).First().Key);
 }
 void StoreVisits(){
  if(!visited)return;
  try{D.CreateDirectory(config);F.WriteAllLines(P.Combine(config,"visits.txt"),visits.Select(x=>x.Value+"\t"+x.Key));}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void RedrawHome(){foreach(var p in new[]{tab.One,tab.Two})if(p!=null&&p.Overview)DrawHome(p);}
 void DrawHome(Pane p){
  Visit(null);
  if(p.Cards==null){
   p.Frame.Children[0].Visibility=Visibility.Collapsed;
   p.Cards=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
   p.Frame.Children.Add(p.Cards);
  }
  p.Empty.Text="";
  var body=new StackPanel{Margin=new Thickness(13,0,13,14)};p.Cards.Content=body;
  Func<string,int,Panel> section=(label,width)=>{
   var h=Text(label,15);h.FontWeight=FontWeights.SemiBold;h.Margin=new Thickness(4,16,0,6);body.Children.Add(h);
   var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=1};
   grid.SizeChanged+=(s,e)=>grid.Columns=Math.Max(1,Math.Min(grid.Children.Count,(int)(e.NewSize.Width/width)));
   body.Children.Add(grid);return grid;
  };
  Func<Panel,string,Button> card=(group,path)=>{
   var b=Btn(group,"","",path,()=>Go(p,path));b.Margin=new Thickness(4);b.Height=60;
   b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.SetResourceReference(Button.BackgroundProperty,"Rail");
   return b;
  };
  Action<Panel,string,string,string,string> folder=(group,path,label,glyph,color)=>{
   var b=card(group,path);var line=new DockPanel();var icon=Icon(glyph,18);
   icon.Foreground=Brushes.White;icon.HorizontalAlignment=HorizontalAlignment.Center;
   line.Children.Add(new Border{Background=Paint(color),Height=34,Width=34,CornerRadius=new CornerRadius(10),Child=icon,Margin=new Thickness(0,0,10,0)});
   var details=new StackPanel{VerticalAlignment=VerticalAlignment.Center};details.Children.Add(Text(label,13));
   if(glyph=="\uE718"||glyph=="\uE81C")details.Children.Add(Text(path,11,"Muted"));
   line.Children.Add(details);b.Content=line;
  };
  var banner=new DockPanel{Margin=new Thickness(4,13,4,0)};
  var profile=Btn(banner,"\uE77B",Environment.UserName,home,()=>Go(p,home));
  DockPanel.SetDock(profile,Dock.Right);Mark(profile,true);
  long free=disks.Sum(d=>d.Free),total=disks.Sum(d=>d.Total);
  var summary=Text(total==0?T("Storage","فضای ذخیره‌سازی"):Size(free)+T(" free of "," آزاد از ")+Size(total)+T("    ·    Local storage","    ·    فضای محلی"),14,"Brand");
  summary.FontWeight=FontWeights.SemiBold;banner.Children.Add(summary);
  body.Children.Add(banner);
  var quick=section(T("Quick access","دسترسی سریع"),143);
  var paths=new[]{home,Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),P.Combine(home,"Downloads"),Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),Environment.GetFolderPath(Environment.SpecialFolder.MyVideos)};
  var labels=new[]{Environment.UserName,"Desktop","Downloads","Documents","Pictures","Music","Videos"};
  var icons=new[]{"\uE77B","\uE7F4","\uE896","\uE8A5","\uEB9F","\uE8D6","\uE714"};
  var colors=new[]{"#167761","#326CBE","#168373","#97600F","#7852BB","#BC4978","#B94D38"};
  for(int i=1;i<paths.Length;i++)if(paths[i]!="")folder(quick,paths[i],L(labels[i]),icons[i],colors[i]);
  var pinned=section(T("Pinned","سنجاق‌شده"),213);
  foreach(var path in pins)folder(pinned,path,Short(path),"\uE718","#197E6C");
  if(pins.Count==0)body.Children.Add(Text(T("Right-click a file or folder to pin it here.","با کلیک راست، فایل یا پوشه‌ای را سنجاق کنید."),12,"Muted"));
  var drives=section(T("Drives","درایوها"),268);
  foreach(var d in disks)DiskContent(card(drives,d.Path),d,false);
  var frequent=section(T("Frequent folders","پوشه‌های پرتکرار"),216);
  foreach(var x in visits.Where(x=>!pins.Contains(x.Key)&&!paths.Contains(x.Key)&&x.Key!=P.GetPathRoot(x.Key)).OrderByDescending(x=>x.Value).Take(8))
   folder(frequent,x.Key,Short(x.Key),"\uE81C","#486CA1");
  if(frequent.Children.Count==0)body.Children.Add(Text(T("Folders you visit will appear here.","پوشه‌های بازدیدشده اینجا نمایش داده می‌شوند."),12,"Muted"));
  if(visits.Count>0)Btn(body,"",T("Clear folder history","پاک‌کردن سابقهٔ پوشه‌ها"),"",()=>{visits.Clear();visited=true;StoreVisits();RedrawHome();});
 }
 void SearchHome(TextBox q,bool deep){
  string value=q.Text;if(value=="")return;
  var p=cur;p.Back.Push(Dashboard);p.Next.Clear();p.Overview=false;p.Search=value;p.Deep=deep;
  Load(p);Focus(p);q.Focus();q.CaretIndex=value.Length;
 }
 string prefix="";DateTime typed;
 void JumpByName(object sender,TextCompositionEventArgs e){
  if(cur==null||cur.Overview||e.OriginalSource is TextBox||page!=null&&page.IsKeyboardFocusWithin||
     (Keyboard.Modifiers&~ModifierKeys.Shift)!=0||string.IsNullOrWhiteSpace(e.Text)||char.IsControl(e.Text[0]))return;
  e.Handled=SelectPrefix(e.Text);
 }
 bool SelectPrefix(string input){
  var list=cur.List;int n=list.Items.Count;if(n==0)return false;
  var now=DateTime.UtcNow;
  if((now-typed).TotalMilliseconds>850||prefix.Equals(input,StringComparison.CurrentCultureIgnoreCase))prefix="";
  typed=now;prefix+=input;
  for(int pass=0;pass<2;pass++){
   int start=Math.Max(0,list.SelectedIndex+(prefix==input?1:0));
   for(int i=0;i<n;i++){
    var item=(Entry)list.Items[(start+i)%n];
    if(!item.Name.StartsWith(prefix,StringComparison.CurrentCultureIgnoreCase))continue;
    list.SelectedItem=item;list.ScrollIntoView(item);
    var row=list.ItemContainerGenerator.ContainerFromItem(item) as ListBoxItem;
    if(row!=null)row.Focus();
    else list.Dispatcher.BeginInvoke(new A(()=>{
     if(list.SelectedItem!=item||!list.IsVisible)return;
     var realized=list.ItemContainerGenerator.ContainerFromItem(item) as ListBoxItem;
     if(realized!=null)realized.Focus();
    }),DispatcherPriority.Loaded);
    return true;
   }
   if(prefix==input)break;prefix=input;
  }
  return false;
 }
}
