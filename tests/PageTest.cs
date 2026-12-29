using System;
using System.Threading.Tasks;
using System.IO;
using System.Linq;
partial class App{
 async void CheckPage(){
  try{
   await Task.Delay(800);
   preferredWidth=515;Layout();
   cur.List.SelectedItem=cur.All.First(f=>f.Ext==".html");
   for(int i=0;i<80&&(page==null||page.CoreWebView2==null||page.CoreWebView2.DocumentTitle!="OrbitTest");i++)await Task.Delay(160);
   if(page==null||page.CoreWebView2==null)throw new Exception("Page missing "+string.Join(" ",S("Info").Children.OfType<System.Windows.Controls.TextBlock>().Select(x=>x.Text))+" "+(engine==null?"no engine":engine.Status.ToString()));
   var result=await page.CoreWebView2.ExecuteScriptAsync("[getComputedStyle(document.body).backgroundColor,document.images[0].naturalWidth,document.title]");
   File.WriteAllText("../tests/webresult.txt",result);
   using(var file=File.Create("../tests/page.png"))await page.CoreWebView2.CapturePreviewAsync(Microsoft.Web.WebView2.Core.CoreWebView2CapturePreviewImageFormat.Png,file);
   await Task.Delay(500);
   var r=new System.Windows.Media.Imaging.RenderTargetBitmap((int)win.ActualWidth,(int)win.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
   r.Render(win);
   var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(r));using(var stream=File.Create("../tests/browser.png"))enc.Save(stream);
   var card=(System.Windows.Controls.Border)S("Info").Children[0];
   var tools=(System.Windows.Controls.StackPanel)((System.Windows.Controls.DockPanel)card.Child).Children[0];
   ((System.Windows.Controls.Button)tools.Children[3]).RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
   await Task.Delay(400);
   File.AppendAllText("../tests/webresult.txt"," desktop width "+await page.CoreWebView2.ExecuteScriptAsync("window.innerWidth"));
   cur.List.UnselectAll();
   if(page!=null)throw new Exception("WebView still active after selection changed");
  }catch(Exception e){File.WriteAllText("../tests/webresult.txt",e.ToString());}
  win.Close();
 }
}
