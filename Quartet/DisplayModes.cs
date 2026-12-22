using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Linq;

internal static class DisplayModes {
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Monitor {
        public int size;
        public int left,top,right,bottom,workLeft,workTop,workRight,workBottom,flags;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string device;
    }
    [StructLayout(LayoutKind.Explicit,Size=220)]
    struct Mode {
        [FieldOffset(68)] public ushort size;
        [FieldOffset(168)] public int bits;
        [FieldOffset(172)] public int width;
        [FieldOffset(176)] public int height;
    }
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern bool GetMonitorInfoW(IntPtr handle,ref Monitor monitor);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern bool EnumDisplaySettingsW(string name,int index,ref Mode mode);
    public static Vector2I[] Read(){
        int screen=DisplayServer.WindowGetCurrentScreen();
        var current=DisplayServer.ScreenGetSize(screen);
        var sizes=new HashSet<Vector2I>();
        if(current.X>0&&current.Y>0)sizes.Add(current);
        if(OperatingSystem.IsWindows()){
            var hwnd=(IntPtr)DisplayServer.WindowGetNativeHandle(DisplayServer.HandleType.WindowHandle);
            var info=new Monitor{size=Marshal.SizeOf<Monitor>()};
            if(GetMonitorInfoW(MonitorFromWindow(hwnd,2),ref info)){
                for(int i=0;;i++){
                    var mode=new Mode{size=220};
                    if(!EnumDisplaySettingsW(info.device,i,ref mode))break;
                    if(mode.bits>=24&&mode.width>=800&&mode.height>=500&&mode.width<=current.X&&mode.height<=current.Y)
                        sizes.Add(new(mode.width,mode.height));
                }
            }
        }
        return sizes.OrderByDescending(v=>v.X).ThenByDescending(v=>v.Y).ToArray();
    }
}
