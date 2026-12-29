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
 class ReportRow{public string Result{get;set;}public string Item{get;set;}public string Left{get;set;}public string Right{get;set;}public string Path;}
 void Report(string title,string description,Func<CancellationToken,List<ReportRow>> run){
 var c=new CancellationTokenSource();var w=new Window{Owner=win,Title=title,Width=850,Height=555,Background=B("Paper"),WindowStartupLocation=WindowStartupLocation.CenterOwner};
 var dock=new DockPanel{Margin=new Thickness(20)};w.Content=dock;
 var status=Text("Analyzing…",16);status.Foreground=B("Ink");status.Margin=new Thickness(0,0,0,12);DockPanel.SetDock(status,Dock.Top);dock.Children.Add(status);
 var note=Text(description,12);note.Foreground=B("Muted");note.TextWrapping=TextWrapping.Wrap;note.Margin=new Thickness(0,0,0,13);DockPanel.SetDock(note,Dock.Top);dock.Children.Add(note);
 var grid=new DataGrid{IsReadOnly=true,AutoGenerateColumns=false,CanUserAddRows=false,Background=B("Paper"),Foreground=B("Ink"),RowBackground=B("Paper"),AlternatingRowBackground=B("Rail"),BorderThickness=new Thickness(0),ColumnHeaderHeight=38,GridLinesVisibility=DataGridGridLinesVisibility.None,RowHeight=32,HeadersVisibility=DataGridHeadersVisibility.Column,EnableRowVirtualization=true};
 foreach(string key in new[]{"Result","Item","Left","Right"})grid.Columns.Add(new DataGridTextColumn{Header=key,Binding=new System.Windows.Data.Binding(key),Width=key=="Item"?new DataGridLength(1,DataGridLengthUnitType.Star):new DataGridLength(118)});
 dock.Children.Add(grid);grid.MouseDoubleClick+=(s,e)=>{var r=grid.SelectedItem as ReportRow;if(r!=null)Safe(()=>Process.Start("explorer.exe","/select,\""+r.Path+"\""));};
 w.Closed+=(s,e)=>c.Cancel();w.Loaded+=async (s,e)=>{try{var rows=await Task.Run(()=>run(c.Token));if(c.IsCancellationRequested)return;grid.ItemsSource=rows;status.Text=title+"    /    "+rows.Count.ToString("N0")+" results";}catch(OperationCanceledException){}catch(Exception ex){status.Text=ex.Message;}};FrameDialog(w);Smooth(w);w.ShowDialog();}
 static Dictionary<string,Entry> Tree(string path,CancellationToken ct){
 var map=new Dictionary<string,Entry>(StringComparer.OrdinalIgnoreCase);var dirs=new Stack<DirectoryInfo>();dirs.Push(new DirectoryInfo(path));
 while(dirs.Count>0){var d=dirs.Pop();foreach(var fi in d.EnumerateFileSystemInfos()){ct.ThrowIfCancellationRequested();var f=new Entry(fi);map.Add(f.Path.Substring(path.TrimEnd('\\').Length+1),f);if(f.Dir&&!f.Link)dirs.Push((DirectoryInfo)fi);}}return map;}
 static string Hash(string path,CancellationToken ct){
 using(var h=System.Security.Cryptography.SHA256.Create())using(var stream=F.OpenRead(path)){
 byte[] b=new byte[131072];int n;while((n=stream.Read(b,0,b.Length))>0){ct.ThrowIfCancellationRequested();h.TransformBlock(b,0,n,null,0);}h.TransformFinalBlock(b,0,0);return Convert.ToBase64String(h.Hash);}}
 void Compare(){
 string a=tab.One.Path,b=tab.Two==null?null:tab.Two.Path;
 if(b==null||b==a){b=PickFolder(win,a,L("Compare folders"));if(b==null||b==a)return;}
 bool bytes=Dialog(win,L("Compare folders"),T("Reading contents may download cloud files.","خواندن محتوا ممکن است فایل‌های ابری را دانلود کند."),T("Read contents","خواندن محتوا"),T("Size and date","اندازه و تاریخ"));
 Report("Folder comparison","Left   "+a+"\nRight   "+b+"\n"+(bytes?"SHA-256 content comparison":"Size and modification time only")+"   •   Differences only   •   Double-click to reveal",ct=>{
 var left=Tree(a,ct);var right=Tree(b,ct);var rows=new List<ReportRow>();foreach(var key in left.Keys.Union(right.Keys,StringComparer.OrdinalIgnoreCase)){
 ct.ThrowIfCancellationRequested();Entry x,y;left.TryGetValue(key,out x);right.TryGetValue(key,out y);string result=x==null?"Right only":y==null?"Left only":x.Link||y.Link?"Link skipped":x.Dir!=y.Dir?"Type differs":x.Dir?"":x.Bytes!=y.Bytes?"Size differs":bytes?(Hash(x.Path,ct)==Hash(y.Path,ct)?"":"Content differs"):x.Time!=y.Time?"Date differs":"";
 if(result!="")rows.Add(new ReportRow{Result=result,Item=key,Left=x==null?"—":x.Dir?"Folder":x.Size,Right=y==null?"—":y.Dir?"Folder":y.Size,Path=(x??y).Path});}return rows;});}
 void Duplicates(){string root=cur.Path;
 Report("Duplicate files","Matching size and SHA-256   •   Non-empty files   •   Links skipped   •   Double-click to reveal\n"+root,ct=>{
 var files=Tree(root,ct).Values.Where(f=>!f.Dir&&!f.Link&&f.Bytes>0);var rows=new List<ReportRow>();int n=0;
 foreach(var group in files.GroupBy(f=>f.Bytes).Where(g=>g.Count()>1))foreach(var match in group.GroupBy(f=>Hash(f.Path,ct)).Where(g=>g.Count()>1)){
 n++;foreach(var f in match)rows.Add(new ReportRow{Result="Group "+n,Item=f.Path,Left=f.Size,Right=match.Count()+" copies",Path=f.Path});}return rows;});}
}
