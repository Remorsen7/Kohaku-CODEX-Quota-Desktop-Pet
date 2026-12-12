using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;

namespace CodexQuotaPet;

public sealed class PetApp : Application
{
    static Mutex? singleton;
    QuotaService? service;
    System.Windows.Forms.NotifyIcon? tray;
    [STAThread] public static void Main(string[] args)
    {
        singleton=new Mutex(true,"Local\\CodexQuotaPet-v1",out bool first);
        if(!first)return;
        var app=new PetApp{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        app.DispatcherUnhandledException+=(_,e)=>{try{File.AppendAllText(Path.Combine(AppContext.BaseDirectory,"error.log"),e.Exception.GetType().Name+": "+e.Exception.Message+Environment.NewLine);}catch{} e.Handled=true;};
        app.Startup+=(_,_)=>app.Start(args);
        app.Exit+=(_,_)=>{app.tray?.Dispose();app.service?.Dispose();singleton?.Dispose();};
        app.Run();
    }
    void Start(string[] args)
    {
        var pet = new PetWindow();
        MainWindow = pet;
        service=new QuotaService();
        service.Changed+=(q,error)=>Dispatcher.InvokeAsync(()=>pet.Receive(q,error));
        pet.RefreshRequested += () => service.Refresh();
        pet.CardVisibilityChanged += service.SetAutomatic;
        tray=new System.Windows.Forms.NotifyIcon{Text="Codex 额度桌宠 · 点击查看",Icon=System.Drawing.SystemIcons.Information,Visible=true};
        var menu=new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add("查看额度",null,(_,_)=>Dispatcher.Invoke(()=>pet.OpenCard(true)));
        menu.Items.Add("立即刷新",null,(_,_)=>service.Refresh());
        menu.Items.Add("切换自由桌面 / 跟随 Codex", null, (_, _) => pet.ToggleFollowMode());
        menu.Items.Add("恢复默认位置",null,(_,_)=>pet.ResetPosition());
        var version = typeof(PetApp).Assembly.GetName().Version!.ToString(3);
        menu.Items.Add($"琥珀桌宠 {version}", null, (_, _) => MessageBox.Show(
            $"琥珀桌宠 {version}\n{Environment.ProcessPath}", "关于琥珀桌宠"));
        menu.Items.Add("退出桌宠",null,(_,_)=>Shutdown());
        tray.ContextMenuStrip=menu;
        tray.MouseClick+=(_,e)=>{if(e.Button==System.Windows.Forms.MouseButtons.Left)Dispatcher.Invoke(()=>pet.OpenCard(true));};
        pet.Show();
        if(args.Contains("--inspect"))pet.EnableInspection();
    }
}

