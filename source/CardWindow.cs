using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace CodexQuotaPet;

public sealed class CardWindow : Window
{
    static readonly Brush Warning = PetWindow.B("#A56C45");
    static readonly Brush Fresh = PetWindow.B("#617B72");
    readonly TextBlock status,updated;
    readonly QuotaRow five=new("5 小时剩余用量","#6571C5");
    readonly QuotaRow week=new("1 周剩余用量","#AD5B7C");
    public event Action? RefreshRequested;
    public event Action? CloseRequested;
    public CardWindow()
    {
        Title="Codex 额度详情";Width=336;Height=386;WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
        ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;Topmost=true;
        var border=new Border{Background=PetWindow.B("#FFF9FC"),BorderBrush=PetWindow.B("#E7DCE4"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(22),Padding=new Thickness(23)};
        var panel=new StackPanel();border.Child=panel;Content=border;
        var head=new DockPanel();
        var close=new Button{Content="×",Width=25,Height=25,FontSize=18,Background=Brushes.Transparent,BorderThickness=new Thickness(0),Foreground=PetWindow.B("#826B7A"),Cursor=Cursors.Hand,ToolTip="收起"};
        close.Click+=(_,_)=>CloseRequested?.Invoke();DockPanel.SetDock(close,Dock.Right);head.Children.Add(close);
        head.Children.Add(new TextBlock{Text="额度小管家",FontSize=20,FontWeight=FontWeights.SemiBold,Foreground=PetWindow.B("#302D46")});panel.Children.Add(head);
        status=new TextBlock{Text="等待首次查询，也可立即刷新",FontSize=11,Foreground=PetWindow.B("#84788B"),Margin=new Thickness(0,6,0,19),TextWrapping=TextWrapping.Wrap};panel.Children.Add(status);
        panel.Children.Add(five.Element);panel.Children.Add(new Border{Height=1,Background=PetWindow.B("#EDE5EC"),Margin=new Thickness(0,17,0,17)});panel.Children.Add(week.Element);
        var bottom=new DockPanel{Margin=new Thickness(0,20,0,0)};
        var refresh=new Button{Content="刷新 ↻",Padding=new Thickness(10,5,10,5),Background=PetWindow.B("#EEEAF8"),Foreground=PetWindow.B("#59548A"),BorderThickness=new Thickness(0),Cursor=Cursors.Hand};
        refresh.Click+=(_,_)=>{status.Text="正在刷新…";RefreshRequested?.Invoke();};DockPanel.SetDock(refresh,Dock.Right);bottom.Children.Add(refresh);
        updated=new TextBlock{Text="北京时间 · 本机读取",FontSize=10,Foreground=PetWindow.B("#998898"),VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};bottom.Children.Add(updated);panel.Children.Add(bottom);
    }
    public void Render(PetQuota? quota,string? error)
    {
        var now=DateTimeOffset.UtcNow;bool stale=quota==null||QuotaView.IsStale(quota,now);bool failed=error!=null;
        five.Render(quota?.FiveHour,now,stale||failed);week.Render(quota?.Weekly,now,stale||failed);
        status.Text=error??(quota==null?"等待首次查询，也可立即刷新":stale?"数据已过期 · 等待下次查询":quota.FiveHour==null&&quota.Weekly==null?"此账号暂未返回可识别额度":"● 上次读取 · "+(quota.Pool=="codex"?"Codex 额度池":"额度池："+quota.Pool));
        status.Foreground=stale||failed?Warning:Fresh;
        updated.Text=quota?.Updated is {} t?$"更新 {t.ToOffset(TimeSpan.FromHours(8)):HH:mm:ss}\n北京时间 · 本机读取":"北京时间 · 本机读取";
    }
    sealed class QuotaRow
    {
        public StackPanel Element{get;}=new();
        readonly TextBlock value,reset,count;
        readonly ProgressBar bar;
        public QuotaRow(string label,string color)
        {
            var top=new DockPanel();
            value=new TextBlock{Text="—",FontSize=25,FontWeight=FontWeights.SemiBold,Foreground=PetWindow.B(color)};DockPanel.SetDock(value,Dock.Right);top.Children.Add(value);
            top.Children.Add(new TextBlock{Text=label,FontSize=13,Foreground=PetWindow.B("#4C435C"),VerticalAlignment=VerticalAlignment.Center});Element.Children.Add(top);
            bar=new ProgressBar{Minimum=0,Maximum=100,Height=7,Foreground=PetWindow.B(color),Background=PetWindow.B("#EAE4ED"),BorderThickness=new Thickness(0),Margin=new Thickness(0,7,0,10)};Element.Children.Add(bar);
            reset=new TextBlock{Text="重置时间：未知",FontSize=11,Foreground=PetWindow.B("#8F7D91")};Element.Children.Add(reset);
            count=new TextBlock{Text="等待额度数据",FontSize=11,Foreground=PetWindow.B("#8F7D91"),Margin=new Thickness(0,3,0,0)};Element.Children.Add(count);
        }
        public void Render(WindowQuota? data,DateTimeOffset now,bool stale)
        {
            value.Text=data==null||stale?"—":$"{data.Remaining:0.#}%";bar.Value=data==null||stale?0:(double)data.Remaining;
            reset.Text="重置时间："+QuotaView.Beijing(data?.Reset);
            count.Text=data==null?"此额度暂不可用":stale?"旧数据 · 等待下次查询":"距离重置 "+QuotaView.Countdown(data.Reset,now);
        }
    }
}


