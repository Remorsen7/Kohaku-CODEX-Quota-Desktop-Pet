using System;
using System.Runtime.InteropServices;

namespace CodexQuotaPet;

// Out-of-context accessibility events: no code is injected into the host.
public sealed class WindowFollowEvents : IDisposable
{
    delegate void WinEvent(nint hook,uint kind,nint window,int obj,int child,uint thread,uint time);
    [DllImport("user32.dll")] static extern nint SetWinEventHook(uint min,uint max,nint module,WinEvent callback,uint process,uint thread,uint flags);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(nint hook);
    readonly WinEvent callback;
    nint location,foreground;
    bool disposed;
    public bool MovementAvailable=>location!=0;
    public WindowFollowEvents(Action<nint,bool> changed)
    {
        callback=(_,kind,window,obj,child,_,_)=>
        {
            if(disposed||window==0)return;
            if(kind==0x800B&&obj==0&&child==0)changed(window,false);
            else if(kind==3)changed(window,true);
        };
        location=SetWinEventHook(0x800B,0x800B,0,callback,0,0,2);
        foreground=SetWinEventHook(3,3,0,callback,0,0,2);
    }
    public void Dispose()
    {
        if(disposed)return;
        disposed=true;
        if(location!=0)UnhookWinEvent(location);
        if(foreground!=0)UnhookWinEvent(foreground);
        location=foreground=0;
        GC.KeepAlive(callback);
    }
}
