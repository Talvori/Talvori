using System;
using System.IO;
using System.Threading.Tasks;
using Windows.Data.Pdf;
using Windows.Foundation;
using Windows.Storage.Streams;
class Pdf {
 public static async Task Wait(IAsyncInfo op){
 while(op.Status==AsyncStatus.Started)await Task.Delay(20);
 if(op.Status==AsyncStatus.Error)throw op.ErrorCode;
 if(op.Status==AsyncStatus.Canceled)throw new OperationCanceledException();
 }
 public static async Task<PdfDocument> Load(string path){
 var f=Windows.Storage.StorageFile.GetFileFromPathAsync(path);await Wait(f);
 var doc=PdfDocument.LoadFromFileAsync(f.GetResults());await Wait(doc);return doc.GetResults();
 }
 public static async Task<byte[]> Page(PdfDocument doc,uint n){
 using(var s=new InMemoryRandomAccessStream())
 using(var page=doc.GetPage(n)){
 var render=page.RenderToStreamAsync(s,new PdfPageRenderOptions{DestinationWidth=1100});await Wait(render);
 using(var read=new DataReader(s.GetInputStreamAt(0))){
 var load=read.LoadAsync((uint)s.Size);await Wait(load);
 var data=new byte[load.GetResults()];read.ReadBytes(data);return data;}
 }}
}
