using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CodexQuotaPet;

public sealed class PetWindow : Window
{
    CardWindow? card;
    readonly DispatcherTimer cardClock = new() { Interval = TimeSpan.FromSeconds(1) };
    readonly Image character;
    int decodedHeight;
    readonly DispatcherTimer follow=new(){Interval=TimeSpan.FromSeconds(2)};
    readonly TextBlock chip;
    PetQuota? quota;
    string? error;
    bool dragging, detached;
    Point? start;
    nint host;
    WindowFollowEvents? followEvents;
    bool followQueued,rediscoverQueued,closing;
    readonly PetPlacement placement = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CodexQuotaPet", "position.json"));
    public event Action? RefreshRequested;
    public event Action<bool>? CardVisibilityChanged;
    public PetWindow()
    {
        Title="Codex 额度桌宠";Width=142;Height=214;WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
        ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;ShowActivated=false;Topmost=true;
        AutomationProperties.SetName(this,"Codex 额度桌宠");
        var root=new Grid{Margin=new Thickness(5)};
        root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(178)});
        root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        character = new Image { Stretch = Stretch.Uniform, Cursor = Cursors.Hand };
        AutomationProperties.SetName(character,"点击角色查看额度，拖动调整位置");
        character.ToolTip="点击查看 5 小时 / 1 周额度\n拖动调整位置 · 右键更多操作";
        root.Children.Add(character);
        chip=new TextBlock{Text="点击查看额度",Foreground=B("#6F3453"),FontSize=11,HorizontalAlignment=HorizontalAlignment.Center};
        var pill=new Border{Background=B("#F7F0F5"),BorderBrush=B("#E9D6E1"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(13),Padding=new Thickness(10,4,10,4),HorizontalAlignment=HorizontalAlignment.Center,Child=chip,Cursor=Cursors.Hand};
        Grid.SetRow(pill,1);root.Children.Add(pill);
        var canvas=new Grid{Width=142,Height=214};canvas.Children.Add(root);
        Content=new Viewbox{Child=canvas,Stretch=Stretch.Uniform};
        var menu=new ContextMenu();
        MenuItem Item(string label,Action action){var item=new MenuItem{Header=label};item.Click+=(_,_)=>action();return item;}
        menu.Items.Add(Item("刷新额度",()=>RefreshRequested?.Invoke()));
        menu.Items.Add(Item("放大（+10%）",()=>SetPetScale(placement.Scale+.1)));
        menu.Items.Add(Item("缩小（−10%）",()=>SetPetScale(placement.Scale-.1)));
        menu.Items.Add(Item("恢复默认大小（100%）",()=>SetPetScale(1)));
        var followMode = new MenuItem { Header = "跟随 Codex 窗口", IsCheckable = true };
        followMode.Click += (_, _) => ToggleFollowMode();
        menu.Opened += (_, _) => followMode.IsChecked = placement.FollowCodex;
        menu.Items.Add(followMode);
        menu.Items.Add(Item("恢复默认位置",ResetPosition));
        menu.Items.Add(Item("退出桌宠",()=>Application.Current.Shutdown()));root.ContextMenu=menu;
        root.MouseLeftButtonDown+=(_,e)=>{start=PointToScreen(e.GetPosition(this));dragging=false;root.CaptureMouse();e.Handled=true;};
        root.MouseMove+=(_,e)=>
        {
            if(start==null||e.LeftButton!=MouseButtonState.Pressed)return;
            var now=PointToScreen(e.GetPosition(this));
            if((now-start.Value).Length<5)return;
            var handle = new WindowInteropHelper(this).Handle;
            if (!HostWindow.GetWindowRect(handle, out var rect)) return;
            dragging = true;
            var delta = now - start.Value;
            start = now;
            HostWindow.Move(handle, rect.Left + (int)delta.X, rect.Top + (int)delta.Y);
            card?.Hide();
        };
        root.MouseLeftButtonUp += (_, e) =>
        {
            var wasDragging = dragging;
            FinishDrag();
            root.ReleaseMouseCapture();
            if (!wasDragging)
            {
                if (card?.IsVisible == true) card.Hide();
                else OpenCard();
            }
            e.Handled = true;
        };
        root.LostMouseCapture += (_, _) => FinishDrag();
        Width = 142 * placement.Scale;
        Height = 214 * placement.Scale;
        follow.Tick += (_, _) => Follow();
        cardClock.Tick += (_, _) => card?.Render(quota, error);
        Loaded += (_, _) =>
        {
            RenderCharacter();
            if (placement.FollowCodex) StartFollowing();
            else RestoreDesktopPosition();
        };
        DpiChanged += (_, _) => Dispatcher.InvokeAsync(RenderCharacter, DispatcherPriority.Loaded);
        Closed += (_, _) =>
        {
            closing = true;
            StopFollowing();
            cardClock.Stop();
        };
    }

    public static SolidColorBrush B(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    void RenderCharacter()
    {
        var height = (int)Math.Ceiling(178 * placement.Scale * VisualTreeHelper.GetDpi(this).DpiScaleY);
        if (height == decodedHeight) return;
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = new Uri("pack://application:,,,/assets/character.png");
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
        bitmap.DecodePixelHeight = height;
        bitmap.EndInit();
        bitmap.Freeze();
        character.Source = bitmap;
        decodedHeight = height;
    }

    public void EnableInspection() => ShowInTaskbar = true;

    public void Receive(PetQuota? result, string? message)
    {
        if (result != null) quota = result;
        error = message;
        if (card?.IsVisible == true) card.Render(quota, error);
        chip.Text = result == null && message != null ? "暂时离线 · 点我" : "点击查看额度";
    }

    public void SetPetScale(double value)
    {
        if (!double.IsFinite(value)) return;
        placement.Scale = Math.Clamp(Math.Round(value, 2), .5, 2);
        Width = 142 * placement.Scale;
        Height = 214 * placement.Scale;
        RenderCharacter();
        if (placement.FollowCodex) Follow(false);
        else RestoreDesktopPosition();
        placement.Save();
        if (card?.IsVisible == true) PositionCard();
    }

    public void ResetPosition()
    {
        placement.Right = 18;
        placement.Bottom = 118;
        placement.DesktopX = placement.DesktopY = null;
        placement.Save();
        if (placement.FollowCodex) Follow();
        else RestoreDesktopPosition();
        if (card?.IsVisible == true) PositionCard();
    }

    public void ToggleFollowMode()
    {
        placement.FollowCodex = !placement.FollowCodex;
        placement.Save();
        if (placement.FollowCodex) StartFollowing();
        else
        {
            StopFollowing();
            RestoreDesktopPosition();
            if (!IsVisible) Show();
            if (card?.IsVisible == true) PositionCard();
        }
    }

    void StartFollowing()
    {
        followEvents ??= new WindowFollowEvents(QueueFollow);
        follow.Start();
        Follow();
    }

    void StopFollowing()
    {
        follow.Stop();
        followEvents?.Dispose();
        followEvents = null;
        detached = false;
    }

    Matrix FromDevice => PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;

    void FinishDrag()
    {
        start = null;
        if (!dragging) return;
        dragging = false;
        if (placement.FollowCodex)
        {
            if (host == 0 || !HostWindow.GetWindowRect(host, out var rect)) return;
            var end = FromDevice.Transform(new Point(rect.Right, rect.Bottom));
            placement.Right = Math.Clamp(end.X - Left - Width, 0, 5000);
            placement.Bottom = Math.Clamp(end.Y - Top - Height, 0, 5000);
            Follow(false);
        }
        else
        {
            var origin = PointToScreen(new Point());
            placement.DesktopX = (int)origin.X;
            placement.DesktopY = (int)origin.Y;
            RestoreDesktopPosition();
        }
        placement.Save();
    }

    void RestoreDesktopPosition()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (!HostWindow.GetWindowRect(handle, out var rect)) return;
        var location = placement.DesktopX is int x && placement.DesktopY is int y
            ? new System.Drawing.Point(x, y) : (System.Drawing.Point?)null;
        var screen = location is { } point
            ? System.Windows.Forms.Screen.FromPoint(point)
            : System.Windows.Forms.Screen.PrimaryScreen!;
        var area = screen.WorkingArea;
        var dpi = VisualTreeHelper.GetDpi(this);
        var maxX = Math.Max(area.Left, area.Right - (int)Math.Ceiling(Width * dpi.DpiScaleX));
        var maxY = Math.Max(area.Top, area.Bottom - (int)Math.Ceiling(Height * dpi.DpiScaleY));
        HostWindow.Move(handle,
            Math.Clamp(location?.X ?? maxX - 18, area.Left, maxX),
            Math.Clamp(location?.Y ?? maxY - 28, area.Top, maxY));
    }

    public void OpenCard(bool force = false)
    {
        detached = placement.FollowCodex && force;
        if (!IsVisible)
        {
            RestoreDesktopPosition();
            Show();
        }
        if (card is null)
        {
            card = new CardWindow { Owner = this };
            card.RefreshRequested += () => RefreshRequested?.Invoke();
            card.CloseRequested += card.Hide;
            card.IsVisibleChanged += (_, _) =>
            {
                CardVisibilityChanged?.Invoke(card.IsVisible);
                if (card.IsVisible) cardClock.Start();
                else cardClock.Stop();
            };
        }
        PositionCard();
        card.Render(quota, error);
        card.Show();
        card.Activate();
    }

    void QueueFollow(nint window,bool foregroundChanged)
    {
        if(closing || !placement.FollowCodex || (!foregroundChanged&&window!=host))return;
        rediscoverQueued|=foregroundChanged;
        if(followQueued)return;
        followQueued=true;
        Dispatcher.InvokeAsync(()=>
        {
            followQueued=false;
            bool discover=rediscoverQueued;rediscoverQueued=false;
            if(!closing)Follow(discover);
        },DispatcherPriority.Send);
    }
    void Follow(bool discover=true)
    {
        if (!placement.FollowCodex || start.HasValue) return;
        if(discover||host==0||!HostWindow.IsWindow(host))host=HostWindow.Find(host);
        var fg=HostWindow.GetForegroundWindow();
        bool ours=HostWindow.Pid(fg)==(uint)Environment.ProcessId;
        bool visible=host!=0&&!HostWindow.IsIconic(host)&&(fg==host||ours);
        if(detached&&ours){if(card?.IsVisible == true)PositionCard();return;}
        detached=false;
        if(!visible){if(IsVisible)Hide();card?.Hide();return;}
        if(!HostWindow.GetWindowRect(host,out var rect))return;
        var matrix=PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice??Matrix.Identity;
        var leftTop=matrix.Transform(new Point(rect.Left,rect.Top));var rightBottom=matrix.Transform(new Point(rect.Right,rect.Bottom));
        var screen=System.Windows.Forms.Screen.FromHandle(host).WorkingArea;
        var screenStart=matrix.Transform(new Point(screen.Left,screen.Top));var screenEnd=matrix.Transform(new Point(screen.Right,screen.Bottom));
        Left=Math.Clamp(rightBottom.X-Width-placement.Right,Math.Max(leftTop.X,screenStart.X),Math.Max(Math.Max(leftTop.X,screenStart.X),Math.Min(rightBottom.X,screenEnd.X)-Width));
        Top=Math.Clamp(rightBottom.Y-Height-placement.Bottom,Math.Max(leftTop.Y+35,screenStart.Y),Math.Max(Math.Max(leftTop.Y+35,screenStart.Y),Math.Min(rightBottom.Y,screenEnd.Y)-Height));
        if(!IsVisible)Show();
        if (card?.IsVisible == true) PositionCard();
    }
    void PositionCard()
    {
        if (card is null) return;
        var origin = PointToScreen(new Point());
        var screen = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)origin.X, (int)origin.Y)).WorkingArea;
        var m=PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice??Matrix.Identity;
        var lo=m.Transform(new Point(screen.Left,screen.Top));var hi=m.Transform(new Point(screen.Right,screen.Bottom));
        card.Left=Math.Clamp(Left-card.Width-8,lo.X+8,Math.Max(lo.X+8,hi.X-card.Width-8));
        card.Top=Math.Clamp(Top+Height-card.Height,lo.Y+8,Math.Max(lo.Y+8,hi.Y-card.Height-8));
    }
}

