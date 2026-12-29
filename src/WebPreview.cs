using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

partial class App {
 WebView2CompositionControl page;
 Task<CoreWebView2Environment> engine;
 void ClosePage(){
  if(page==null)return;
  var previous=page;page=null;previous.Dispose();
 }
 void WebPreview(Entry f,int id){
  var panel=new DockPanel();
  var toolbar=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,7)};
  DockPanel.SetDock(toolbar,Dock.Top);panel.Children.Add(toolbar);
  var surface=new Grid{Height=400,ClipToBounds=true};
  panel.Children.Add(surface);
  var card=new Border{CornerRadius=new CornerRadius(11),Background=B("Rail"),Padding=new Thickness(7),Child=panel};
  S("Info").Children.Add(card);
  card.SizeChanged+=(s,e)=>surface.Height=Math.Max(340,Math.Min(740,card.ActualWidth*1.17));
  bool scripts=false,desktop=false;
  Action zoom=()=>{
   if(page!=null&&page.CoreWebView2!=null)
    page.ZoomFactor=desktop?Math.Max(.25,Math.Min(1,surface.ActualWidth/1280)):1;
  };
  surface.SizeChanged+=(s,e)=>{if(id==version&&e.WidthChanged)zoom();};
  Button preview=null,source=null,script=null,fit=null;
  int request=0;
  Action<bool> show=async live=>{
   int job=++request;
   ClosePage();surface.Children.Clear();
   Mark(preview,live);Mark(source,!live);Mark(script,scripts);fit.IsEnabled=script.IsEnabled=live;
   var status=Text(live?"Opening page…":"Reading source…",12,"Muted");status.TextWrapping=TextWrapping.Wrap;
   surface.Children.Add(status);
   try{
    if(!live){
     string raw=await Task.Run(()=>{System.Text.Encoding enc;return ReadText(f.Path,out enc);});
     if(id!=version||job!=request)return;
     surface.Children.Clear();
     var body=new StackPanel{Margin=new Thickness(8)};
     CodeView(body,raw.Length>24000?raw.Substring(0,24000)+"\n…":raw);
     surface.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
     return;
    }
    if(engine==null||engine.IsFaulted)engine=CoreWebView2Environment.CreateAsync(null,Path.Combine(config,"HTML"));
    var env=await engine;
    if(id!=version||job!=request)return;
    var browser=page=new WebView2CompositionControl();
    surface.Children.Add(browser);
    await browser.EnsureCoreWebView2Async(env);
    if(id!=version||job!=request)return;
    var core=browser.CoreWebView2;var options=core.Settings;
    options.IsScriptEnabled=scripts;options.AreHostObjectsAllowed=false;options.IsWebMessageEnabled=false;
    options.AreDefaultScriptDialogsEnabled=false;options.AreDevToolsEnabled=false;
    options.AreDefaultContextMenusEnabled=false;options.IsStatusBarEnabled=false;
    options.IsPasswordAutosaveEnabled=false;options.IsGeneralAutofillEnabled=false;
    core.NewWindowRequested+=(s,e)=>e.Handled=true;
    core.DownloadStarting+=(s,e)=>e.Cancel=true;
    core.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
    core.LaunchingExternalUriScheme+=(s,e)=>e.Cancel=true;
    var target=new Uri(f.Path);
    core.NavigationStarting+=(s,e)=>{
     Uri address;
     if(!Uri.TryCreate(e.Uri,UriKind.Absolute,out address)||!address.IsFile||
        !string.Equals(address.LocalPath,target.LocalPath,StringComparison.OrdinalIgnoreCase))e.Cancel=true;
    };
    core.NavigationCompleted+=(s,e)=>{
     if(id!=version||job!=request)return;
     if(e.IsSuccess)status.Visibility=Visibility.Collapsed;
     else if(e.WebErrorStatus!=CoreWebView2WebErrorStatus.OperationCanceled){
      browser.Visibility=Visibility.Collapsed;status.Text="Page unavailable • "+e.WebErrorStatus;
     }
    };
    zoom();core.Navigate(target.AbsoluteUri);
   }catch(Exception ex){
    if(id!=version||job!=request)return;
    ClosePage();surface.Children.Clear();surface.Children.Add(status);
    status.Text="Preview unavailable. "+ex.GetBaseException().Message;
   }
  };
  preview=Btn(toolbar,"","Page","View in Edge engine",()=>show(true));
  source=Btn(toolbar,"","Source","View HTML source",()=>show(false));
  script=Btn(toolbar,"","JS","Allow scripts for this preview only",()=>{
   if(!scripts&&!Ask("Run JavaScript in this page? Only enable scripts for HTML you trust."))return;
   scripts=!scripts;show(true);
  });
  fit=Btn(toolbar,"\uE7F4","","Fit desktop layout",()=>{desktop=!desktop;Mark(fit,desktop);zoom();});
  foreach(Button b in toolbar.Children)b.Padding=new Thickness(6,0,6,0);
  show(!On("source"));
 }
}
