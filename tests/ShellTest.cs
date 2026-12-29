using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Security.AccessControl;
using System.Threading.Tasks;
partial class App{
 void InspectTool(Action show,bool requireItems){
  bool ok=false;
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(600)};
  timer.Tick+=(s,e)=>{
   var w=win.OwnedWindows.Cast<Window>().FirstOrDefault(x=>x.IsVisible);
   if(w==null)return;
   timer.Stop();var list=Child<ListBox>(w);
   ok=list!=null&&(!requireItems||list.Items.Count>0);
   if(ok){var search=Child<TextBox>(w);search.Text="talvori-filter";search.Clear();}
   w.Close();
  };
  timer.Start();show();timer.Stop();
  if(!ok)throw new Exception("Tool failed to load");
 }
 void ResolveTest(string src,string dest,int button){
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(200)};
  bool chosen=false;
  timer.Tick+=(s,e)=>{
   var w=win.OwnedWindows.Cast<Window>().FirstOrDefault(x=>x.Title=="Name conflict");
   if(w==null)return;
   timer.Stop();
   var content=(StackPanel)((DockPanel)((Border)w.Content).Child).Children[1];
   var choices=(WrapPanel)content.Children[4];
   chosen=true;
   ((Button)choices.Children[button]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  };
  timer.Start();Transfer(new[]{src},dest,false);timer.Stop();
  if(!chosen)throw new Exception("conflict prompt");
 }
 async void ShellCheck(){
  string log="../tests/shell-result.txt";string step="start";
  try{
   await Task.Delay(900);
   string root=cur.Path;
   if(!Path.GetFileName(root).StartsWith("TalvoriShell")||Path.GetDirectoryName(root)!=Path.GetTempPath().TrimEnd('\\'))throw new Exception("unexpected test root");
   var doc=cur.All.First(x=>x.Name=="example.txt");
   step="handlers";if(!Handlers(".txt").Any())throw new Exception("no handlers");
   WithShellData(doc.Path,p=>{if(p==IntPtr.Zero)throw new Exception("no shell data");});
   InspectTool(()=>OpenWith(doc),true);
   step="shortcut";
   string shortcut=Path.Combine(root,"example.lnk");
   WriteShortcut(doc.Path,shortcut);
   if(!File.Exists(shortcut))throw new Exception("shortcut missing");
   var attrs=File.GetAttributes(doc.Path);
   UpdateFlags(doc.Path,attrs,true,true);
   if(!File.GetAttributes(doc.Path).HasFlag(FileAttributes.Hidden|FileAttributes.ReadOnly))throw new Exception("flags");
   UpdateFlags(doc.Path,File.GetAttributes(doc.Path),false,false);
   step="permissions";InspectTool(()=>Permissions(doc),true);
   var acl=ReadPermissions(doc.Path);
   var access=AccessControlSections.Access;
   var original=acl.GetSecurityDescriptorSddlForm(access);
   acl.SetAccessRuleProtection(true,true);
   WritePermissions(doc.Path,acl,original);
   if(!ReadPermissions(doc.Path).AreAccessRulesProtected)throw new Exception("ACL test");
   step="recycle";
   var token="TalvoriRestore"+Guid.NewGuid().ToString("N");
   string sample=Path.Combine(root,token+".txt");
   File.WriteAllText(sample,token);
   var recycle=new TalvoriProgress();
   recycle.Run(IntPtr.Zero,new[]{sample},null,false,false);
   await Task.Delay(500);
   var deleted=BinItems().Single(x=>x.Name.StartsWith(token,StringComparison.Ordinal));
   InspectTool(Recycle,true);
   ((dynamic)deleted.Item).InvokeVerb("undelete");
   for(int i=0;i<25&&!File.Exists(sample);i++)await Task.Delay(150);
   if(!File.Exists(sample)||File.ReadAllText(sample)!=token)throw new Exception("restore failed");
   step="conflicts";
   string dest=Directory.CreateDirectory(Path.Combine(root,"Target")).FullName;
   string target=Path.Combine(dest,doc.Name);
   File.WriteAllText(target,"existing");
   ResolveTest(doc.Path,dest,1);
   if(File.ReadAllText(target)!="existing"||Directory.GetFiles(dest).Length!=1)throw new Exception("skip");
   ResolveTest(doc.Path,dest,0);
   if(File.ReadAllText(target)!="existing"||Directory.GetFiles(dest).Length!=2)throw new Exception("keep");
   ResolveTest(doc.Path,dest,2);
   if(File.ReadAllText(target)!=File.ReadAllText(doc.Path)||Directory.GetFiles(dest).Length!=2)throw new Exception("replace");
   File.WriteAllText(log,"PASS");
  }catch(Exception ex){File.WriteAllText(log,step+" "+ex);}
  win.Close();
 }
}
