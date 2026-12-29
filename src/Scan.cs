using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Globalization;

class Scan {
 public class Result { public long bytes, files; public int errors,links; }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Entry {
  public uint flags,cl,ch,al,ah,wl,wh,high,low,tag,reserved;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string name;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=14)]public string alt;
  public bool Dir {get{return (flags&16)!=0;}}
  public bool Redirect {get{return (flags&1024)!=0 && (tag&0x20000000)!=0;}}
 }
 [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern IntPtr FindFirstFileExW(string path,int level,out Entry data,int search,IntPtr filter,int flags);
 [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern bool FindNextFileW(IntPtr h,out Entry data);
 [DllImport("kernel32")] static extern bool FindClose(IntPtr h);
 static string Extended(string p){return p.StartsWith(@"\\")? @"\\?\UNC\"+p.Substring(2):@"\\?\"+p;}
 static int Read(string dir,CancellationToken ct,Action<Entry> visit){
  Entry e; string pattern=dir.TrimEnd('\\')+@"\*";
  var h=FindFirstFileExW(pattern,1,out e,0,IntPtr.Zero,2);
  if(h==new IntPtr(-1)){int n=Marshal.GetLastWin32Error();return n==2?0:n;}
  try{
   do{ct.ThrowIfCancellationRequested(); if(e.name!="."&&e.name!="..")visit(e);}while(FindNextFileW(h,out e));
   int n=Marshal.GetLastWin32Error();return n==18?0:n;
  }finally{FindClose(h);}
 }
 public static Result Count(string p,CancellationToken ct){
  var r=new Result();var stack=new Stack<string>(); stack.Push(Extended(p));
  while(stack.Count>0){
   ct.ThrowIfCancellationRequested(); string dir=stack.Pop();
   try{if(Read(dir,ct,delegate(Entry e){
    if(e.Redirect){r.links++;return;}
    if(e.Dir)stack.Push(dir+"\\"+e.name);
    else {r.bytes+=((long)e.high<<32)+e.low;r.files++;}
   })!=0)r.errors++;}
 catch(OperationCanceledException){throw;}catch(Exception){r.errors++;}
  }
  return r;
 }
}

