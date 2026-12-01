using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
namespace PrsfAutoType {
 public static class Keyboard {
  [DllImport("user32.dll",SetLastError=true)] public static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint vk);
  [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h,int id);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder b,int n);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint p);
  [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(uint t);
  [DllImport("user32.dll")] static extern int GetKeyboardLayoutList(int count,[Out] IntPtr[] layouts);
  [DllImport("user32.dll",SetLastError=true)] [return: MarshalAs(UnmanagedType.Bool)] static extern bool PostMessage(IntPtr h,uint msg,IntPtr wp,IntPtr lp);
  [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] static extern bool GetGUIThreadInfo(uint thread,ref GUITHREADINFO info);
  [StructLayout(LayoutKind.Sequential)] struct GUITHREADINFO {public uint size,flags;public IntPtr active,focus,capture,menu,move,caret;public int left,top,right,bottom;}

  [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern short VkKeyScanEx(char c,IntPtr layout);
  [DllImport("user32.dll")] static extern uint MapVirtualKeyEx(uint v,uint type,IntPtr layout);
  [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
  [DllImport("user32.dll",SetLastError=true)] static extern uint SendInput(uint n,INPUT[] inputs,int size);
  [StructLayout(LayoutKind.Sequential)] struct INPUT {public uint type; public UNION data;}
  [StructLayout(LayoutKind.Explicit)] struct UNION {[FieldOffset(0)] public KEYBD k; [FieldOffset(0)] public MOUSE m;}
  [StructLayout(LayoutKind.Sequential)] struct KEYBD {public ushort vk,scan; public uint flags,time; public IntPtr extra;}
  [StructLayout(LayoutKind.Sequential)] struct MOUSE {public int dx,dy; public uint data,flags,time; public IntPtr extra;}
  public static string Title(IntPtr h) {StringBuilder b=new StringBuilder(512);GetWindowText(h,b,b.Capacity);return b.ToString();}
  public static string ProcessName(IntPtr h) {try {uint pid;GetWindowThreadProcessId(h,out pid);using(Process p=Process.GetProcessById((int)pid))return p.ProcessName;}catch{return "";}}
  public static string Describe(IntPtr h){return "window="+Title(h)+" | process="+ProcessName(h);}
  public static bool Match(IntPtr h,string target) {if(h==IntPtr.Zero||String.IsNullOrWhiteSpace(target))return false;string p=ProcessName(h);if(target.StartsWith("exe:",StringComparison.OrdinalIgnoreCase))return String.Equals(p,target.Substring(4),StringComparison.OrdinalIgnoreCase);return Title(h).IndexOf(target,StringComparison.OrdinalIgnoreCase)>=0||p.IndexOf(target,StringComparison.OrdinalIgnoreCase)>=0;}
  public static bool Parse(string text,out uint mod,out uint vk) {
   mod=0;vk=0; if(String.IsNullOrWhiteSpace(text))return false;
   string[] parts=text.Trim().Split('+'); Keys k;
   for(int i=0;i<parts.Length-1;i++) {
    string p=parts[i].Trim().ToLowerInvariant();uint m=p=="ctrl"||p=="control"?2u:p=="shift"?4u:p=="alt"?1u:0u;
    if(m==0||(mod&m)!=0)return false;mod|=m;
   }
   string last=parts[parts.Length-1].Trim(); if(last.Length==1&&Char.IsDigit(last[0]))last="D"+last;
   if(!Enum.TryParse<Keys>(last,true,out k)||!Enum.IsDefined(typeof(Keys),k))return false;
   vk=(uint)k;
   if(vk>=112&&vk<=135)return true;
   return mod!=0&&((vk>=48&&vk<=57)||(vk>=65&&vk<=90)||(vk>=96&&vk<=105));
  }
  public static bool Emergency(uint m,uint k){return m==6&&k==115;}
  static INPUT Make(ushort key,uint flags,ushort physical=0) {return new INPUT{type=1,data=new UNION{k=new KEYBD{vk=(ushort)((flags&12)==0?key:0),scan=(ushort)((flags&12)!=0?key:physical),flags=flags}}};}
  static void Send(params INPUT[] a) {if(SendInput((uint)a.Length,a,Marshal.SizeOf(typeof(INPUT)))!=a.Length)throw new Exception("Windows לא קיבל את ההקלדה. SendInput error="+Marshal.GetLastWin32Error()+". בדוק הרשאות.");}
  static void Tap(ushort key,uint flags,int delay,ushort physical=0) {Send(Make(key,flags,physical));try{Thread.Sleep(Math.Max(80,Math.Min(150,delay)));}finally{Send(Make(key,flags|2,physical));}}
  static void Enter(int mode,int delay){bool scan=mode==1||mode==3;Tap((ushort)(scan?0x1c:0x0d),scan?8u:0u,delay,0x1c);}
  static IntPtr FocusWindow(IntPtr target,uint tid,uint pid){GUITHREADINFO info=new GUITHREADINFO();info.size=(uint)Marshal.SizeOf(typeof(GUITHREADINFO));if(GetGUIThreadInfo(tid,ref info)&&info.focus!=IntPtr.Zero){uint fp;GetWindowThreadProcessId(info.focus,out fp);if(fp==pid)return info.focus;}return target;}
  static bool Down(int k){return (GetAsyncKeyState(k)&0x8000)!=0;}
  static void Check(IntPtr target,Func<bool> cancelled){if(cancelled()||GetForegroundWindow()!=target)throw new OperationCanceledException("ההקלדה נעצרה: החלון השתנה או שהפעולה בוטלה.");}
  static void Wait(int ms,IntPtr target,Func<bool> cancel){while(ms>0){Check(target,cancel);int n=Math.Min(25,ms);Thread.Sleep(n);ms-=n;}Check(target,cancel);}
  static bool CanType(string text,IntPtr layout) {
   if(layout==IntPtr.Zero)return false;
   foreach(char c in text){short v=VkKeyScanEx(c,layout);if(v==-1||((v>>8)&~1)!=0)return false;}
   return true;
  }
  static string LayoutName(IntPtr h){return "0x"+(h.ToInt64()&0xffff).ToString("X4");}
  static IntPtr EnglishLayout(string text) {
   int count=GetKeyboardLayoutList(0,null);if(count<=0)return IntPtr.Zero;
   IntPtr[] list=new IntPtr[count];int n=GetKeyboardLayoutList(count,list);IntPtr fallback=IntPtr.Zero;
   for(int i=0;i<n;i++){long lang=list[i].ToInt64()&0xffff;if((lang&0x3ff)!=9||!CanType(text,list[i]))continue;if(lang==0x0409)return list[i];if(fallback==IntPtr.Zero)fallback=list[i];}
   return fallback;
  }
  public static void Type(Entry e,IntPtr target,int delay,int chat,int mode,uint trigger,Func<bool> cancel,Action<string> log) {
   Check(target,cancel); int tries=0;
   while(Down(16)||Down(17)||Down(18)||(trigger!=0&&Down((int)trigger))) {Wait(25,target,cancel);if(++tries>100)throw new Exception("שחרר את מקשי הקיצור ונסה שוב.");}
   uint pid;uint tid=GetWindowThreadProcessId(target,out pid);IntPtr layout=GetKeyboardLayout(tid);
   log("Initial keyboard layout: "+LayoutName(layout));
   // Validate before opening chat. Request an installed English layout for ASCII commands.
   if(mode!=2&&mode!=3&&!CanType(e.Code,layout)) {
    bool ascii=true;foreach(char c in e.Code)if(c>127){ascii=false;break;}
    IntPtr english=ascii?EnglishLayout(e.Code):IntPtr.Zero;
    if(english!=IntPtr.Zero){
     Check(target,cancel);GUITHREADINFO info=new GUITHREADINFO();info.size=(uint)Marshal.SizeOf(typeof(GUITHREADINFO));
     IntPtr destination=target;if(GetGUIThreadInfo(tid,ref info)&&info.focus!=IntPtr.Zero){uint focusPid;GetWindowThreadProcessId(info.focus,out focusPid);if(focusPid==pid)destination=info.focus;}
     bool posted=PostMessage(destination,0x0050,IntPtr.Zero,english);int error=posted?0:Marshal.GetLastWin32Error();
     log("English layout request: "+LayoutName(english)+" | posted="+posted+" | error="+error);
     if(posted)for(int i=0;i<20;i++){Wait(75,target,cancel);layout=GetKeyboardLayout(tid);if(CanType(e.Code,layout))break;}
    }
    if(!CanType(e.Code,layout)){mode=2;log("Layout unavailable or switch not accepted; trying Unicode fallback.");}
   }
   log("Effective input mode="+mode+" | layout="+LayoutName(layout)+" | chars="+e.Code.Length+" | delay="+delay+" | chat="+chat+" | INPUT bytes="+Marshal.SizeOf(typeof(INPUT)));
   Wait(150,target,cancel);if(e.Before){Check(target,cancel);Enter(mode,delay);log("Enter before: sent");Wait(chat,target,cancel);}
   foreach(char c in e.Code) {
    Check(target,cancel);
    if(mode==2)Tap(c,4,delay);
    else if(mode==3){IntPtr dest=FocusWindow(target,tid,pid);if(!PostMessage(dest,0x0102,new IntPtr((int)c),new IntPtr(1)))throw new Exception("WM_CHAR error="+Marshal.GetLastWin32Error());}
    else {
     short v=VkKeyScanEx(c,layout);bool shift=(v&0x100)!=0;ushort scan=(ushort)MapVirtualKeyEx((uint)(v&255),0,layout);
     if(scan==0)throw new Exception("לא נמצא מקש מתאים.");
     uint flags=mode==1?8u:0u;ushort shiftKey=(ushort)(mode==1?0x2a:0x10);if(shift)Send(Make(shiftKey,flags,0x2a));try{Tap(mode==1?scan:(ushort)(v&255),flags,delay,scan);}finally{if(shift)Send(Make(shiftKey,flags|2,0x2a));}
    }
    Wait(delay,target,cancel);
   }
   log("Text events queued: "+e.Code.Length+" (game acceptance unknown)");if(e.After){Wait(chat,target,cancel);Enter(mode,delay);log("Enter after: sent");}
  }
 }
}
