using System;
using System.Threading.Tasks;
using System.Windows.Threading;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage;

partial class App {
 SoundTrack track;
 // Keep audio independent of WPF layout and the video renderer.
 sealed class SoundTrack:IDisposable {
  readonly MediaPlayer engine=new MediaPlayer{AutoPlay=false};
  readonly Dispatcher ui;
  MediaSource source;
  bool closed;
  public Action Ready,Ended;
  public Action<string> Failed;
  public TimeSpan Position{get{return engine.PlaybackSession.Position;}set{engine.PlaybackSession.Position=value;}}
  public TimeSpan Duration{get{return engine.PlaybackSession.NaturalDuration;}}
  public double Volume{set{engine.Volume=value;}}
  public bool Muted{get{return engine.IsMuted;}set{engine.IsMuted=value;}}
  public double Speed{set{engine.PlaybackSession.PlaybackRate=value;}}
  public void Play(){engine.Play();}
  public void Pause(){engine.Pause();}
  void Post(Action callback){ui.BeginInvoke(new Action(()=>{if(!closed)callback();}));}
  public SoundTrack(Dispatcher dispatcher){
   ui=dispatcher;engine.CommandManager.IsEnabled=false;
   engine.MediaOpened+=(s,e)=>Post(()=>Ready());
   engine.PlaybackSession.NaturalDurationChanged+=(s,e)=>Post(()=>{if(Duration>TimeSpan.Zero)Ready();});
   engine.MediaEnded+=(s,e)=>Post(()=>Ended());
   engine.MediaFailed+=(s,e)=>{var msg=e.ErrorMessage;Post(()=>Failed(msg));};
  }
  public async Task Load(string path){
   var op=StorageFile.GetFileFromPathAsync(path);await Pdf.Wait(op);var file=op.GetResults();
   if(closed)return;
   source=MediaSource.CreateFromStorageFile(file);
   engine.Source=source;
  }
  public void Dispose(){
   closed=true;engine.Dispose();if(source!=null)source.Dispose();
  }
 }
}
