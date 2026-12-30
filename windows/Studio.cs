using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using ComboBox = System.Windows.Controls.ComboBox;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Image = System.Windows.Controls.Image;
using Orientation = System.Windows.Controls.Orientation;
using TextBox = System.Windows.Controls.TextBox;
using Skin = global::Style;

/// The window where you pick, change and make characters: a display case, lit in the colour of whoever stands in it.
sealed class Studio : Window
{
    readonly Model model; readonly Animator anim = new Animator(); Act act = Act.idle; bool bones, filling; int tab;
    readonly Backdrop back = new Backdrop(); readonly Turntable table = new Turntable(); readonly Canvas set = new Canvas(); readonly Grid view = new Grid { Background = Brushes.Transparent, Cursor = System.Windows.Input.Cursors.SizeWE, ClipToBounds = true };
    readonly Image stage = new Image { Stretch = Stretch.Fill, IsHitTestVisible = false }; readonly Trail glow = new Trail(); readonly Image who = new Image { Width = 30, Height = 30 }; readonly ScaleTransform hop = new ScaleTransform(1, 1);
    readonly TextBlock name = new TextBlock { FontWeight = FontWeights.SemiBold, FontSize = 36, TextTrimming = TextTrimming.CharacterEllipsis }, kind = new TextBlock { FontSize = 14, Margin = new Thickness(1, 1, 0, 0) }, state = new TextBlock { FontSize = 12.5, Margin = new Thickness(0, 2, 8, 0), TextWrapping = TextWrapping.Wrap };
    readonly StackPanel title = new StackPanel { Margin = new Thickness(28, 14, 200, 0), VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left, IsHitTestVisible = false }, side = new StackPanel { Margin = new Thickness(20, 2, 14, 18) }, gallery = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(28, 0, 28, 12) };
    readonly ScrollViewer shelf = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false }, panel = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Margin = new Thickness(0, 8, 4, 0) };
    readonly CheckBox power = new CheckBox { VerticalAlignment = VerticalAlignment.Center }; readonly Button bone, delete, bubble; readonly List<Button> sections = new List<Button>(); readonly TranslateTransform slide = new TranslateTransform(); readonly StackPanel bottom = new StackPanel(); readonly Rows wrap = new Rows { Margin = new Thickness(20, 0, 20, 10), VerticalAlignment = VerticalAlignment.Bottom };
    readonly Dictionary<Act, Button> moves = new Dictionary<Act, Button>(); readonly List<(string id, Button button)> tiles = new List<(string, Button)>(); readonly Dictionary<string, string> dressed = new Dictionary<string, string>(); readonly Picker picker = new Picker();
    WriteableBitmap frame; Surface canvas; readonly Powers powers = new Powers(); readonly Travel travel = new Travel(); readonly Hop leap = new Hop(); double hopAt; readonly List<Spark> none = new List<Spark>(); Surface echo; Act? cue; TimeSpan last, rest; double slow, coarse = 1; string shown = "", listed = "", form = "", standing = "";
    static readonly (string icon, string text)[] Sections = { ("who", "edit.character"), ("sets", "edit.sets"), ("coat", "edit.coat"), ("face", "edit.face"), ("shape", "edit.shape"), ("extras", "edit.extras"), ("sticker", "edit.sticker"), ("pointer", "tab.cursor"), ("cursor", "cursor.onScreen") }; const int Arrows = 7; new const int Cursor = 8; public static int Tabs => Sections.Length;
    static List<string> cards;     // looking for them takes a moment
    Genre rack;     // which hats and clothes are shown
    readonly Popup talk = new Popup { StaysOpen = false, AllowsTransparency = true, Placement = PlacementMode.Bottom, HorizontalOffset = -190, VerticalOffset = -12, PopupAnimation = Theme.Still ? PopupAnimation.None : PopupAnimation.Fade }; DateTime hushed;
    double u = 2, sharp = 1, dpi = 1; Point feet; readonly BitmapCache still = new BitmapCache();       // the turntable is only drawn again when it turns or changes colour
    readonly Lamp[] paint = Mood.Parts.Select(p => new Lamp()).ToArray(); Mood from, to, now; double turning = 1; bool placed, smooth; double lights = 1 / 60.0;      // the colours take half a second, however slow the drawing is

    public Studio(Model m, int firstTab = 0)
    {
        model = m; tab = firstTab; Resources.MergedDictionaries.Add(Theme.Styles); foreach (var p in Mood.Parts) Resources[p.ToString()] = paint[(int)p].Brush; Resources["ring"] = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255));
        Title = "Cat Cursor"; Width = 1120; Height = 800; MinWidth = 900; MinHeight = 680; FontSize = 13.5; UseLayoutRounding = true;
        SetResourceReference(BackgroundProperty, "page"); SetResourceReference(ForegroundProperty, "ink"); TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        WindowStartupLocation = WindowStartupLocation.CenterScreen; MaxHeight = SystemParameters.WorkArea.Height; MaxWidth = Math.Max(1120, SystemParameters.WorkArea.Width);

        // The stage: turntable, power, character
        set.Children.Add(table); set.Children.Add(glow); set.Children.Add(stage); table.CacheMode = still; RenderOptions.SetBitmapScalingMode(set, BitmapScalingMode.NearestNeighbor); stage.RenderTransform = hop; view.Children.Add(set);
        double grab = 0; view.MouseLeftButtonDown += (o, e) => { grab = e.GetPosition(view).X; view.CaptureMouse(); }; view.MouseLeftButtonUp += (o, e) => view.ReleaseMouseCapture();
        view.MouseMove += (o, e) => { if (!view.IsMouseCaptured) return; double x = e.GetPosition(view).X; anim.heading = M.wrapAngle(anim.heading + (float)(x - grab) * 0.014f); grab = x; };
        kind.SetResourceReference(TextBlock.ForegroundProperty, "soft"); title.Children.Add(name); title.Children.Add(kind); view.Children.Add(title);
        bone = Make("stage.bones", "move", () => { bones = !bones; bone.Tag = bones ? "on" : null; });
        var hint = new TextBlock { FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0), IsHitTestVisible = false }; hint.SetResourceReference(TextBlock.ForegroundProperty, "soft"); texts.Add(() => hint.Text = L("stage.turn"));
        var corner = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 22, 14, 0) }; corner.Children.Add(hint); corner.Children.Add(bone); view.Children.Add(corner);
        foreach (Act a in Enum.GetValues(typeof(Act))) { var b = Make("move." + a, "move", () => { Play(a); model.Sound(a); }); b.Margin = new Thickness(1); moves[a] = b; wrap.Children.Add(b); }
        view.Children.Add(wrap); view.SizeChanged += (o, e) => placed = false; wrap.SizeChanged += (o, e) => placed = false; SizeChanged += (o, e) => placed = false;

        // The panel: the switch, then the style and cursor settings
        AutomationProperties.SetName(power, "Cat cursor"); power.Click += (o, e) => model.Toggle(power.IsChecked == true); state.SetResourceReference(TextBlock.ForegroundProperty, "soft");
        var head = new DockPanel { Margin = new Thickness(20, 16, 20, 14) }; DockPanel.SetDock(power, Dock.Right); head.Children.Add(power);
        bubble = new Button { Style = (System.Windows.Style)Theme.Styles["bare"], Cursor = System.Windows.Input.Cursors.Hand, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 5, 4, 0) }; bubble.Click += (o, e) => Talk(); texts.Add(() => { bubble.Content = Say(L("word.meow"), 12, 33, Mood.Part.raised, Mood.Part.ink); bubble.ToolTip = L("language.title") + ": " + Lang.Now.name; AutomationProperties.SetName(bubble, (string)bubble.ToolTip); });
        talk.PlacementTarget = bubble; talk.Closed += (o, e) => hushed = DateTime.UtcNow; DockPanel.SetDock(bubble, Dock.Right); head.Children.Add(bubble);
        var words = new StackPanel(); words.Children.Add(new TextBlock { Text = "Cat Cursor", FontSize = 15.5, FontWeight = FontWeights.SemiBold }); words.Children.Add(state); head.Children.Add(words);
        var strip = new UniformGrid { Rows = 1 };
        for (int i = 0; i < Sections.Length; i++)
        {
            int n = i; var x = Sections[i]; FrameworkElement icon = i == 0 ? who : (FrameworkElement)new Pic(28, 28, (g, z) => Bits.Draw(g, z, x.icon, model.Current));
            var b = new Button { Style = (System.Windows.Style)Theme.Styles["seg"], Content = icon, Height = 42, Padding = new Thickness(0) }; b.Click += (o, e) => Tab(n); texts.Add(() => { b.ToolTip = L(x.text); AutomationProperties.SetName(b, L(x.text)); }); sections.Add(b); strip.Children.Add(b);
        }
        var knob = new Border { CornerRadius = new CornerRadius(8), Margin = new Thickness(3), HorizontalAlignment = HorizontalAlignment.Left, Width = 148, RenderTransform = slide }; knob.SetResourceReference(Border.BackgroundProperty, "raised");
        var both = new Grid(); both.Children.Add(knob); both.Children.Add(strip);
        var tabs = new Border { CornerRadius = new CornerRadius(11), Margin = new Thickness(20, 0, 20, 4), Child = both }; tabs.SetResourceReference(Border.BackgroundProperty, "page"); tabs.SizeChanged += (o, e) => { knob.Width = Math.Max(0, tabs.ActualWidth / Sections.Length - 6); Knob(false); };
        delete = Make("gallery.delete", "move", AskDelete); delete.Height = 34; var surprise = Make("gallery.surprise", "primary", () => model.Add(Skin.Surprise())); var copy = Make("gallery.copy", "pill", model.Duplicate); copy.Margin = new Thickness(8, 0, 4, 0);
        var foot = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(20, 12, 10, 14) }; foreach (var b in new[] { surprise, copy, delete }) foot.Children.Add(b);
        var rule = new Border { Height = 1 }; rule.SetResourceReference(Border.BackgroundProperty, "line"); bottom.Children.Add(rule); bottom.Children.Add(foot);
        panel.Content = side; var stack = new DockPanel(); foreach (var (x, d) in new (UIElement, Dock)[] { (head, Dock.Top), (tabs, Dock.Top), (pin, Dock.Top), (bottom, Dock.Bottom) }) { DockPanel.SetDock(x, d); stack.Children.Add(x); } stack.Children.Add(panel);
        var card = new Border { CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1), Child = stack, Margin = new Thickness(0, 12, 20, 6) }; card.SetResourceReference(Border.BackgroundProperty, "panel"); card.SetResourceReference(Border.BorderBrushProperty, "line");

        // The shelf
        shelf.Template = (ControlTemplate)Theme.Styles["shelf"]; shelf.Content = gallery; shelf.PreviewMouseWheel += (o, e) => { shelf.ScrollToHorizontalOffset(shelf.HorizontalOffset - e.Delta); e.Handled = true; }; shelf.Margin = new Thickness(0, 6, 0, 10);
        shelf.SizeChanged += (o, e) => { double k = Math.Min(0.2, 24 / Math.Max(1, shelf.ActualWidth)); var f = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(0, 0), EndPoint = new Point(shelf.ActualWidth, 0) }; foreach (var (c, at) in new[] { (Colors.Transparent, 0), (Colors.Black, k), (Colors.Black, 1 - k), (Colors.Transparent, 1) }) f.GradientStops.Add(new GradientStop(c, at)); f.Freeze(); ((UIElement)shelf.Template.FindName("edges", shelf)).OpacityMask = f; };

        var all = new Grid(); all.ColumnDefinitions.Add(new ColumnDefinition()); all.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(364) }); all.RowDefinitions.Add(new RowDefinition()); all.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetColumnSpan(back.View, 2); Grid.SetRowSpan(back.View, 2); Grid.SetColumn(card, 1); Grid.SetRow(shelf, 1); Grid.SetColumnSpan(shelf, 2); foreach (UIElement x in new UIElement[] { back.View, view, card, shelf, picker, talk }) all.Children.Add(x); Content = all;
        Play(Act.idle); Light(Mood.Of(model.Current), false); Tab(tab); Speak();
        model.Changed += Refresh; model.Toggled += Refresh; model.Spoke += Speak; CompositionTarget.Rendering += Tick; SourceInitialized += (o, e) => Caption();
        Closed += (o, e) => { model.Changed -= Refresh; model.Toggled -= Refresh; model.Spoke -= Speak; CompositionTarget.Rendering -= Tick; later?.Stop(); beat.Stop(); forTiles.Clear(); forShelf.Clear(); talk.IsOpen = picker.IsOpen = false; canvas?.Dispose(); echo?.Dispose(); glow.Dispose(); model.Save(); };
    }

    Button Make(string key, string look, Action a, bool stays = true) { var b = new Button { Content = L(key), Style = (System.Windows.Style)Theme.Styles[look] }; if (stays) texts.Add(() => b.Content = L(key)); b.Click += (o, e) => a(); return b; }
    void Play(Act a) { if ((a == Act.meow) != (act == Act.meow)) Ease(title, OpacityProperty, null, a == Act.meow ? 0.08 : 1, 0.2); moves[act].Tag = null; act = a;       // a speech bubble needs the room where the name is
         moves[a].Tag = "on"; cue = a; if (a == Act.run && model.set.ride == "any") anim.ride = Ride.any.Pick(); if (a == Act.play) anim.toys = Toys.Read(model.set.toy); anim.play(a, true); }
    /// Hats and clothes are shown where the ones it wears belong.
    void Rack() { var s = model.Current; if (s.hat != Hat.none) rack = Skin.Of(s.hat); else if (s.accessory != Accessory.none) rack = Skin.Of(s.accessory); }
    void Tab(int i) { bool other = tab != i; tab = i; if (other) Rack(); bottom.Visibility = i < Arrows ? Visibility.Visible : Visibility.Collapsed; pin.Visibility = i == Arrows ? Visibility.Visible : Visibility.Collapsed; if (i != Arrows) beat.Stop(); for (int n = 0; n < sections.Count; n++) { sections[n].Tag = n == i ? "on" : null; ((FrameworkElement)sections[n].Content).Opacity = n == i ? 1 : 0.62; } form = ""; Fill(); panel.ScrollToTop(); Knob(other); if (other) Ease(side, OpacityProperty, 0, 1, 0.18); }
    void Knob(bool move) { double x = ((FrameworkElement)sections[0].Parent).ActualWidth / Sections.Length * tab; if (move) Ease(slide, TranslateTransform.XProperty, null, x, 0.22); else { slide.BeginAnimation(TranslateTransform.XProperty, null); slide.X = x; } }
    static void Ease(IAnimatable o, DependencyProperty p, double? a, double b, double secs)
    {
        if (Theme.Still) { o.BeginAnimation(p, null); ((DependencyObject)o).SetValue(p, b); return; }
        o.BeginAnimation(p, new DoubleAnimation { From = a, To = b, Duration = TimeSpan.FromSeconds(secs), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }

    // ---- light
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int what, ref int value, int size);
    /// Windows 11 gives the title bar the window's own colour. Windows 10 only knows light and dark.
    void Caption()
    {
        var h = new System.Windows.Interop.WindowInteropHelper(this).Handle; if (h == IntPtr.Zero || now == null) return;
        int Bgr(Mood.Part p) { var c = now[p]; return c.R | c.G << 8 | c.B << 16; }
        int dark = 1, page = Bgr(Mood.Part.page), ink = Bgr(Mood.Part.ink); DwmSetWindowAttribute(h, 20, ref dark, 4); DwmSetWindowAttribute(h, 35, ref page, 4); DwmSetWindowAttribute(h, 34, ref page, 4); DwmSetWindowAttribute(h, 36, ref ink, 4);
    }
    /// The lights fade when somebody else steps on the stage. While a character is being changed they follow at once, and stay as they are when no colour changed.
    void Light(Mood m, bool slowly) { if (m.Same(to)) return; from = now ?? m; to = m; turning = slowly && !Theme.Still ? 0 : 1; if (turning == 1) Shine(m); }
    void Shine(Mood m) { now = m; foreach (var p in Mood.Parts) paint[(int)p].Color = m[p]; back.Paint(m[Mood.Part.page], m[Mood.Part.glow]); Caption(); }

    /// The character stands in the middle of the space that the moves leave free, as big as fits.
    void Place()
    {
        double w = view.ActualWidth, h = view.ActualHeight - wrap.ActualHeight - 14; if (w < 50 || h < 50) return; placed = true;
        u = Math.Max(1.3, Math.Min(2.9, Math.Min(w / 225, (h - 34) / 190))); feet = new Point(Math.Round(w / 2), Math.Round(h - 50 * u - Math.Max(0, h - 34 - 190 * u) / 2));
        // Every picture lies exactly on the screen's pixels, so none has to be stretched. Without a graphics card, stretching takes twice as long as everything else.
        dpi = VisualTreeHelper.GetDpi(this).DpiScaleX * sharp; double On(double v) => Math.Round(v * dpi) / dpi;
        stage.Width = (int)(Rig.CanvasW * u * dpi) / dpi; stage.Height = (int)(Rig.CanvasH * u * dpi) / dpi; Canvas.SetLeft(stage, On(feet.X - Rig.OriginX * u)); Canvas.SetTop(stage, On(feet.Y - (Rig.CanvasH - Rig.OriginY) * u)); hop.CenterX = Rig.OriginX * u; hop.CenterY = (Rig.CanvasH - Rig.OriginY) * u;
        foreach (var x in new FrameworkElement[] { glow, table }) { x.Width = view.ActualWidth; x.Height = view.ActualHeight; } still.RenderAtScale = dpi; var all = (FrameworkElement)Content; back.Place(all.ActualWidth, all.ActualHeight, feet, u, dpi); if (now != null) back.Paint(now[Mood.Part.page], now[Mood.Part.glow]);
    }

    /// Another screen, or the same one over Remote Desktop.
    protected override void OnDpiChanged(DpiScale a, DpiScale b) { base.OnDpiChanged(a, b); placed = false; }
    void Tick(object o, EventArgs e)
    {
        var t = ((RenderingEventArgs)e).RenderingTime; if (t == last || t < rest || WindowState == WindowState.Minimized) return;
        float dt = last == TimeSpan.Zero ? 1 / 60f : M.clamp((float)(t - last).TotalSeconds, 0.001f, 0.05f); if (last != TimeSpan.Zero) lights = Math.Min(0.5, (t - last).TotalSeconds); last = t;
        // Without a graphics card one frame can take 50 ms. Then as much time is left for clicks and for the small pictures.
        var w = System.Diagnostics.Stopwatch.StartNew(); Draw(dt); double took = w.Elapsed.TotalSeconds; rest = t + TimeSpan.FromSeconds(took > 0.004 ? 2.2 * took : 0);
        slow += (took - slow) * 0.15; if (slow > 0.02) coarse = 0.6;       // and the character is drawn with fewer pixels from then on
    }
    void Draw(float dt)
    {
        if (!placed) Place(); if (!placed) return;
        if (turning < 1) { turning = Math.Min(1, turning + lights / 0.5); Shine(turning == 1 ? to : Mood.Mix(from, to, turning * turning * (3 - 2 * turning))); }
        // Running shows the chosen ride. It changes only when the last one is gone.
        var way = Rides.Read(model.set.ride); if (way == Ride.any) way = anim.ride; if (anim.ride != way && anim.rideShow == 0) anim.ride = way; anim.riding = act == Act.run && anim.ride == way && way.Vehicle(); anim.speed = act == Act.run ? 300 : 0;
        if (act == Act.run && anim.ride.Jumps()) { hopAt += dt; if (!leap.Busy && hopAt > 1.5) { hopAt = 0; leap.ride = anim.ride; leap.t = 0; } } leap.Step(dt); anim.warp = leap.Warp;
        anim.gait = act == Act.run ? 2.7f : 1.5f; anim.step(dt); if (act.Duration() != null && anim.finished) Play(Act.idle);
        double z = u * dpi * (sharp == 1 ? coarse : 1); int w = (int)(Rig.CanvasW * z), h = (int)(Rig.CanvasH * z);
        if (canvas == null || canvas.w != w || canvas.h != h) { canvas?.Dispose(); canvas = new Surface(w, h); frame = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null); stage.Source = frame; }
        Still.Live(canvas, anim, model.Current, (float)z, 0, 0, bones); if (act == Act.run && anim.ride == Ride.ghosts) Echo(z);
        Native.GdiFlush(); frame.WritePixels(new Int32Rect(0, 0, w, h), canvas.bits, w * h * 4, w * 4);
        if ((hop.ScaleX != 1 || coarse < 1) != smooth) { smooth = !smooth; RenderOptions.SetBitmapScalingMode(stage, smooth ? BitmapScalingMode.LowQuality : BitmapScalingMode.NearestNeighbor); }
        table.Set(feet, u, anim.heading, now); Glow(dt);
    }
    /// The hero's power, behind the character and across the whole stage. The preview runs on the spot, so its trail is carried backwards instead.
    void Glow(float dt)
    {
        var s = model.Current; double t = anim.heading, v = anim.act == Act.run ? 420 : 0; var at = new P2(Rig.OriginX, Rig.OriginY);
        powers.Step(dt, s.animal == Animal.picture ? Power.none : s.hero, s, at, 1, anim.act, cue, new P2(at.x + Math.Cos(t) * 33, at.y + Math.Sin(t) * 14), new P2(-Math.Cos(t) * v, -Math.Sin(t) * v * 0.42), level: model.Level); cue = null;
        travel.Step(dt, anim.ride, s, at, 1, v, anim.heading, new P2(-Math.Cos(t) * v, -Math.Sin(t) * v * 0.42), model.RideLevel);
        var all = powers.Empty ? none : powers.Sparks(s, 1); none.Clear(); travel.Into(all, 1); if (leap.Busy) Gate.Sparks(all, leap.ride, at, leap.t, Skin.Vec(s.accent), 1, 1);
        glow.Show(all.Count == 0 ? null : all, feet, u, dpi);
    }
    /// Two fading copies behind the character. The preview runs on the spot, so they are put where it would have been.
    unsafe void Echo(double z)
    {
        int w = canvas.w, h = canvas.h; if (echo == null || echo.w != w || echo.h != h) { echo?.Dispose(); echo = new Surface(w, h); } Native.GdiFlush(); Buffer.MemoryCopy((void*)canvas.bits, (void*)echo.bits, w * h * 4, w * h * 4); var c = Skin.Rgb(model.Current.accent);
        for (int n = 1; n <= 2; n++)
        {
            int dx = (int)(-Math.Cos(anim.heading) * 21 * n * z), dy = (int)(Math.Sin(anim.heading) * 21 * n * 0.42 * z); uint part = n == 1 ? 120u : 64u; uint* top = (uint*)canvas.bits, src = (uint*)echo.bits;
            for (int y = Math.Max(0, dy); y < Math.Min(h, h + dy); y++) for (int x = Math.Max(0, dx); x < Math.Min(w, w + dx); x++)
            {
                uint v = top[y * w + x], a = v >> 24; if (a > 250) continue; uint q = src[(y - dy) * w + x - dx], al = q >> 24; if (al < 8) continue; uint f = part * (255 - a) / 255;
                uint R = (v >> 16 & 255) + ((q >> 16 & 255) + al * c.R / 255) / 2 * f / 255, G = (v >> 8 & 255) + ((q >> 8 & 255) + al * c.G / 255) / 2 * f / 255, B = (v & 255) + ((q & 255) + al * c.B / 255) / 2 * f / 255; top[y * w + x] = Math.Min(255, a + al * f / 255) << 24 | Math.Min(255, R) << 16 | Math.Min(255, G) << 8 | Math.Min(255, B);
            }
        }
    }

    static readonly Dictionary<string, BitmapSource> thumbs = new Dictionary<string, BitmapSource>();
    static BitmapSource Source(System.Drawing.Bitmap b, double res = 96)
    {
        using (b)
        {
            var d = b.LockBits(new System.Drawing.Rectangle(0, 0, b.Width, b.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            try { var s = BitmapSource.Create(b.Width, b.Height, res, res, PixelFormats.Pbgra32, null, d.Scan0, d.Stride * d.Height, d.Stride); s.Freeze(); return s; } finally { b.UnlockBits(d); }
        }
    }
    /// Small pictures are made one after another between other things, so the window answers at once, also on a computer without a graphics card. Those of the open tab go first.
    readonly Queue<(Image to, Func<BitmapSource> make)> forTiles = new Queue<(Image, Func<BitmapSource>)>(), forShelf = new Queue<(Image, Func<BitmapSource>)>(); bool drawing;
    void Soon(Queue<(Image to, Func<BitmapSource> make)> list, Image to, Func<BitmapSource> make) { list.Enqueue((to, make)); if (drawing) return; drawing = true; Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(Make)); }
    void Make()
    {
        var w = System.Diagnostics.Stopwatch.StartNew(); while (forTiles.Count + forShelf.Count > 0 && w.ElapsedMilliseconds < 10) { var (to, make) = (forTiles.Count > 0 ? forTiles : forShelf).Dequeue(); to.Source = make(); }
        drawing = forTiles.Count + forShelf.Count > 0; if (drawing) Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(Make));
    }
    static BitmapSource Thumb(Style s)
    {
        if (thumbs.TryGetValue(s.Key, out var hit)) return hit;
        if (thumbs.Count > 150) thumbs.Clear();
        return thumbs[s.Key] = Source(Still.Thumb(s, 168));
    }
    static readonly Dictionary<string, BitmapSource> minis = new Dictionary<string, BitmapSource>();
    /// `close` is for hats and clothes: it sits and faces you, without its tail, so they can be told apart.
    static string MiniKey(Style s, bool close) => (close ? "close " : "") + s.Key;
    static BitmapSource Mini(Style s, bool close = false)
    {
        string key = MiniKey(s, close); if (minis.TryGetValue(key, out var hit)) return hit; if (minis.Count > 300) minis.Clear();
        return minis[key] = Source(close && s.animal != Animal.picture ? Still.Image(s, Act.sit, 0.8f, -1.95f, 1, Still.CloseArea(s), 0, tweak: p => { p.eyeOpen = 1; p.earBack = 0; return p; }) : Still.Thumb(s, 104));
    }

    static string Kind(Skin s)
    {
        string what = s.animal == Animal.picture ? L(s.imageFile == null ? "edit.emoji" : "kind.picture") : Skin.AnimalLabels[(int)s.animal];
        if (s.animal != Animal.picture) what = s.Wears != null ? what + (Lang.Now.code.StartsWith("ja") ? "、" : Lang.Now.code.StartsWith("zh") ? "，" : ", ") + s.Wears.Title.ToLower(Lang.Culture) : s.hero != Power.none ? L("kind.powers", "animal", what, "power", Skin.PowerLabels[(int)s.hero].ToLower(Lang.Culture)) : s.pattern == Pattern.solid ? what : what + (Lang.Now.code.StartsWith("ja") ? "、" : Lang.Now.code.StartsWith("zh") ? "，" : ", ") + Skin.PatternLabels[(int)s.pattern].ToLower(Lang.Culture);
        return s.Says.Trim() == "" ? what : what + (what.Any(c => c > 0x2E80) ? "。" : ". ") + L("kind.says", "word", s.Says.Trim());
    }
    void Refresh()
    {
        var s = model.Current; power.IsChecked = model.set.enabled; state.Text = L(model.set.enabled ? "state.following" : "state.off"); name.Text = s.Title; kind.Text = Kind(s);
        delete.Visibility = s.IsBuiltin ? Visibility.Collapsed : Visibility.Visible; bone.IsEnabled = s.animal != Animal.picture;
        if (shown != s.Key) { shown = s.Key; Icon = who.Source = Source(Still.Head(s, 64)); Light(Mood.Of(s), IsLoaded && standing != s.id); }
        var own = model.custom.AsEnumerable().Reverse().ToList(); string keys = string.Join("\n", own.Select(x => x.id)); bool rebuilt = listed != keys || tiles.Count == 0;
        if (rebuilt)
        {
            listed = keys; gallery.Children.Clear(); tiles.Clear(); dressed.Clear();
            Group(L("gallery.yours"), own); var plain = Skin.Builtins.Where(x => x.costume == null).ToList(); Group(L("gallery.classics"), plain.Where(x => !Skin.Marked(x.animal) && x.hero == Power.none).ToList()); Group(L("gallery.farm"), plain.Where(x => Skin.Farm(x.animal)).ToList()); Group(L("gallery.food"), plain.Where(x => x.animal == Animal.food).ToList()); Group(L("gallery.costumes"), Skin.Builtins.Where(x => x.costume != null).ToList());
            Group(L("gallery.wild"), plain.Where(x => Skin.Wild(x.animal)).ToList()); Group(L("gallery.creatures"), plain.Where(x => Skin.Marked(x.animal) && !Skin.Wild(x.animal) && !Skin.Farm(x.animal) && x.animal != Animal.food).ToList()); Group(L("gallery.heroes"), plain.Where(x => !Skin.Marked(x.animal) && x.hero != Power.none).ToList());
        }
        else foreach (var x in own) if (dressed[x.id] != x.Key) Dress(tiles.First(t => t.id == x.id).button, x);       // only the one that changed
        Button on = null; foreach (var (id, b) in tiles) { b.Tag = id == s.id ? "on" : null; if (id == s.id) on = b; }
        if (standing != s.id || rebuilt) on?.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => Reveal(on)));
        if (standing != s.id) { Rack(); if (standing != "" && IsLoaded) { Ease(hop, ScaleTransform.ScaleXProperty, 0.9, 1, 0.32); Ease(hop, ScaleTransform.ScaleYProperty, 0.9, 1, 0.32); } standing = s.id; }
        Fill();
    }
    void Group(string title, List<Skin> list)
    {
        if (list.Count == 0) return;
        var row = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var x in list) row.Children.Add(Tile(x));
        var t = new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, Margin = new Thickness(2, 0, 0, 9) }; var g = new StackPanel { Margin = new Thickness(gallery.Children.Count == 0 ? 0 : 18, 0, 0, 0) }; g.Children.Add(t); g.Children.Add(row); gallery.Children.Add(g);
    }
    /// One place on the shelf, lit in the character's own colour.
    Button Tile(Skin x)
    {
        var b = new Button { Style = (System.Windows.Style)Theme.Styles["tile"], Margin = new Thickness(0, 0, 8, 0), Cursor = System.Windows.Input.Cursors.Hand };
        string id = x.id; b.Click += (o, e) => model.Select(id); tiles.Add((id, b)); Dress(b, x); return b;
    }
    void Dress(Button b, Skin x)
    {
        dressed[x.id] = x.Key; var m = Mood.Of(x); var fill = new LinearGradientBrush(m[Mood.Part.raised], m[Mood.Part.panel], 90); fill.Freeze();
        var pool = new System.Windows.Shapes.Ellipse { Width = 84, Height = 58, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 2), Fill = new RadialGradientBrush(Color.FromArgb(150, m[Mood.Part.glow].R, m[Mood.Part.glow].G, m[Mood.Part.glow].B), Color.FromArgb(0, m[Mood.Part.glow].R, m[Mood.Part.glow].G, m[Mood.Part.glow].B)) }; pool.Fill.Freeze();
        var pic = new Grid { Height = 82 }; pic.Children.Add(pool); var face = new Image { Width = 80, Height = 80 }; pic.Children.Add(face); if (thumbs.TryGetValue(x.Key, out var ready)) face.Source = ready; else Soon(forShelf, face, () => Thumb(x));
        var c = new StackPanel { Width = 96, Margin = new Thickness(0, 6, 0, 9) }; c.Children.Add(pic); c.Children.Add(new TextBlock { Text = x.Title, FontSize = 12.5, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(6, 3, 6, 0) });
        b.Content = c; b.Background = fill; AutomationProperties.SetName(b, x.Title);
    }
    void Reveal(Button b)
    {
        if (!b.IsDescendantOf(gallery)) return; double x = b.TransformToAncestor(gallery).Transform(new Point()).X + gallery.Margin.Left, w = b.ActualWidth;
        if (x - 44 < shelf.HorizontalOffset) shelf.ScrollToHorizontalOffset(x - 44); else if (x + w + 44 > shelf.HorizontalOffset + shelf.ViewportWidth) shelf.ScrollToHorizontalOffset(x + w + 44 - shelf.ViewportWidth);
    }
    void AskDelete()
    {
        var s = model.Current;
        if (System.Windows.MessageBox.Show(this, L("delete.ask", "name", s.Title) + " " + L("delete.warning"), L("delete.title"), MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel) == MessageBoxResult.OK) model.Remove(s);
    }

    // ---- the form on the right. It is only rebuilt when different rows are needed, so typing and dragging keep their place.
    readonly List<Action<Style>> updates = new List<Action<Style>>(), pictures = new List<Action<Style>>(); DispatcherTimer later;
    void Fill()
    {
        var s = model.Current; for (int i = 1; i < Arrows; i++) { sections[i].IsEnabled = s.animal != Animal.picture || i == 6; } if (!sections[tab].IsEnabled) { Tab(0); return; }
        foreach (var p in sections) ((FrameworkElement)p.Content).InvalidateVisual();
        string need = tab == Cursor ? "cursor" : tab == Arrows ? "pointer" : $"{tab} {s.animal} {s.pattern == Pattern.solid} {Skin.Special(s.pattern)} {rack} {Skin.Suit(s.pattern)} {s.accessory == Accessory.none} {s.hat == Hat.none} {s.hero == Power.none}"; bool built = need != form;
        if (built) { form = need; forTiles.Clear(); side.Children.Clear(); updates.Clear(); pictures.Clear(); if (tab == Cursor) CursorForm(); else if (tab == Arrows) PointerForm(); else StyleForm(s, tab); }
        filling = true; foreach (var u in updates) u(s); filling = false;
        // The pictures of the choices show the character itself. While something is being dragged they wait a moment.
        if (pictures.Count == 0) return; if (built) { Shots(s); return; }
        Later();
    }
    void Shots(Style s) { forTiles.Clear(); foreach (var p in pictures) p(s); }
    void Head(string t) => side.Children.Add(new TextBlock { Text = t, FontSize = 14.5, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, side.Children.Count == 0 ? 8 : 20, 0, 8) });
    TextBlock Note(string t) { var b = new TextBlock { Text = t, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 6), LineHeight = 18 }; b.SetResourceReference(TextBlock.ForegroundProperty, "soft"); side.Children.Add(b); return b; }
    void Row(string t, FrameworkElement e, double label = 116)
    {
        var d = new DockPanel { Margin = new Thickness(0, 0, 0, 4), MinHeight = 34 }; var l = new TextBlock { Text = t, VerticalAlignment = VerticalAlignment.Center, Width = label - 8, Margin = new Thickness(0, 0, 8, 0), TextWrapping = TextWrapping.Wrap };
        AutomationProperties.SetName(e, t); e.VerticalAlignment = VerticalAlignment.Center; d.Children.Add(l); d.Children.Add(e); side.Children.Add(d);
    }
    void Words(string t, Func<Style, string> get, Action<Style, string> put, int max = 40)
    {
        var b = new TextBox { MaxLength = max }; b.TextChanged += (o, e) => { if (!filling) model.Edit(s => put(s, b.Text)); };
        updates.Add(s => { if (b.Text != get(s)) b.Text = get(s); }); Row(t, b);
    }
    /// Choices as small pictures. `look` shows the character with that choice; `art` makes any other picture.
    void Choose(string t, string[] names, Func<Style, int> get, Action<int> put, Action<Style, int> look, Func<int, FrameworkElement> art = null, int columns = 4, bool close = false)
    {
        var grid = new UniformGrid { Columns = columns, Margin = new Thickness(0, 0, -6, 6) }; var all = new List<(Button b, Image i)>();
        for (int i = 0; i < names.Length; i++)
        {
            int n = i; var im = look == null ? null : new Image { Width = columns < 4 ? 76 : 52, Height = columns < 4 ? 76 : 52 }; if (im != null) RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
            var c = new StackPanel { Margin = new Thickness(3, 5, 3, 7) }; c.Children.Add(im ?? art(n)); c.Children.Add(new TextBlock { Text = names[n], FontSize = 11.5, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, LineHeight = 14, LineStackingStrategy = LineStackingStrategy.BlockLineHeight, Margin = new Thickness(0, 3, 0, 0) });
            var b = new Button { Content = c, Style = (System.Windows.Style)Theme.Styles["choice"], Margin = new Thickness(0, 0, 6, 6) }; AutomationProperties.SetName(b, t + ": " + names[n]); b.Click += (o, e) => put(n); grid.Children.Add(b); all.Add((b, im));
        }
        updates.Add(s => { int on = get(s); for (int i = 0; i < all.Count; i++) { all[i].b.Tag = i == on ? "on" : null; AutomationProperties.SetItemStatus(all[i].b, i == on ? L("state.on") : ""); } });
        if (look != null) pictures.Add(s => { for (int i = 0; i < all.Count; i++) { var c = s.Copy(); look(c, i); c.id = c.name = ""; var to = all[i].i; if (minis.TryGetValue(MiniKey(c, close), out var ready)) to.Source = ready; else Soon(forTiles, to, () => Mini(c, close)); } });
        side.Children.Add(grid);
    }
    void Slide(string t, double lo, double hi, Func<Style, double> get, Action<Style, double> put)
    {
        var b = new Slider { Minimum = lo, Maximum = hi, SmallChange = (hi - lo) / 50, LargeChange = (hi - lo) / 10 }; b.ValueChanged += (o, e) => { if (!filling) model.Edit(s => put(s, b.Value)); };
        updates.Add(s => { if (Math.Abs(b.Value - get(s)) > 1e-4) b.Value = get(s); }); Row(t, b);
    }
    void Tint(string t, Func<Style, string> get, Action<Style, string> put) => Swatch(t, get, h => model.Edit(x => put(x, h)), () => { var s = model.Current; return new[] { s.fur, s.fur2, s.inner, s.eye, s.pupil, s.accessoryColor, s.outline, s.accent }; });
    void Swatch(string t, Func<Style, string> get, Action<string> put, Func<string[]> near)
    {
        var chip = Theme.Chip(Colors.Black, 24); var code = new TextBlock { FontFamily = Theme.Mono, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
        var both = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) }; both.Children.Add(code); both.Children.Add(chip);
        var b = new Button { Content = both, HorizontalAlignment = HorizontalAlignment.Right, Style = (System.Windows.Style)Theme.Styles["bare"], Cursor = System.Windows.Input.Cursors.Hand };
        b.Click += (o, e) => picker.Open(t, b, get(model.Current), near(), put);
        updates.Add(s => { chip.Background = new SolidColorBrush(Mood.Of(get(s))); code.Text = "#" + get(s).ToUpperInvariant(); }); Row(t, b, 180);
    }
    CheckBox Check(string t, Func<bool> get, Action<bool> put)
    {
        var b = new CheckBox { Content = new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap }, Margin = new Thickness(0, 0, 0, 4) }; AutomationProperties.SetName(b, t); b.Click += (o, e) => put(b.IsChecked == true);
        updates.Add(s => b.IsChecked = get()); side.Children.Add(b); return b;
    }

    /// Another animal, with its own word, tail and markings.
    static void Become(Style x, Animal a)
    {
        if (x.word == Skin.Word(x.animal)) x.word = Skin.Word(a); if (Skin.Fluff(a) != Skin.Fluff(x.animal)) x.fluff = Skin.Fluff(a); if (Skin.Marked(a)) x.pattern = Pattern.solid; x.animal = a; if (a == Animal.food) x.PutDish(x.dish);
    }
    /// The same, but only some of them, in this order. Nothing is lit when it has another one.
    void Choose<T>(string t, T[] some, Func<T, string> say, Func<Style, T> get, Action<Style, T> put, bool close = false, int columns = 4) => Choose(t, some.Select(say).ToArray(), x => Array.IndexOf(some, get(x)), i => model.Edit(x => put(x, some[i])), (x, i) => put(x, some[i]), close: close, columns: columns);
    /// Little buttons in a row, one of them lit.
    void Chips(string t, string[] names, int on, Action<int> put)
    {
        var row = new WrapPanel { Margin = new Thickness(-1, 0, 0, 8) }; for (int i = 0; i < names.Length; i++) { int n = i; var b = new Button { Content = names[i], Style = (System.Windows.Style)Theme.Styles["move"], Margin = new Thickness(1), Tag = i == on ? "on" : null }; AutomationProperties.SetName(b, t + ": " + names[i]); b.Click += (o, e) => put(n); row.Children.Add(b); }
        side.Children.Add(row);
    }
    static FrameworkElement Middle(BitmapSource i) { var p = new Image { Source = i, Width = 46, Height = 46, Margin = new Thickness(0, 3, 0, 3) }; RenderOptions.SetBitmapScalingMode(p, BitmapScalingMode.HighQuality); return p; }
    FrameworkElement None() => new Pic(46, 46, (g, z) => Bits.Nothing(g, z, paint[(int)Mood.Part.soft].Brush)) { Margin = new Thickness(0, 3, 0, 3) };

    void StyleForm(Style s, int section)
    {
        bool own = Skin.Marked(s.animal), bird = Skin.Bird(s.animal), drake = Skin.Drake(s.animal);       // these have markings of their own, and beaks or horns instead of ears
        Head(L(Sections[section].text));
        switch (section)
        {
            case 0:
                Words(L("edit.name"), x => x.Title, (x, v) => { if (v != x.Title) x.name = v; }); var tip = Note(L("edit.copyNote")); updates.Add(x => tip.Visibility = x.IsBuiltin ? Visibility.Visible : Visibility.Collapsed);
                Choose(L("edit.character"), Skin.AnimalLabels, x => (int)x.animal, i => model.Edit(x => Become(x, (Animal)i)), (x, i) => { Become(x, (Animal)i); if (x.animal == Animal.picture && x.imageFile == null && string.IsNullOrEmpty(x.emoji)) x.emoji = "\U0001F438"; });
                if (s.animal == Animal.food) { Head(L("edit.dish")); Choose(L("edit.dish"), (Dish[])Enum.GetValues(typeof(Dish)), x => L("dish." + x), x => x.dish, (x, d) => x.PutDish(d)); }
                if (s.animal != Animal.picture) break;
                Words(L("edit.emoji"), x => x.emoji, (x, v) => { x.emoji = Last(v); x.imageFile = null; }); Note(L("edit.emojiNote"));
                var b = Make("edit.ownPicture", "pill", ChoosePicture, false); b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 6, 0, 0); side.Children.Add(b); break;
            case 1:
                Note(L("edit.setsNote")); foreach (var g in Costume.All.GroupBy(x => x.genre)) { Head(L("genre." + g.Key)); Choose(L("edit.sets"), (g.Key == Genre.future ? new Costume[] { null } : new Costume[0]).Concat(g).ToArray(), x => x == null ? L("set.none") : x.Title, x => x.Wears, (x, c) => x.PutSet(c), columns: 3); }
                break;
            case 2:
                Choose(L("edit.pattern"), Skin.PatternLabels.Take((int)Pattern.galaxy).Select((x, i) => i == 0 && own ? L("pattern.natural") : x).ToArray(), x => (int)x.pattern, i => model.Edit(x => x.PutCoat((Pattern)i)), (x, i) => x.PutCoat((Pattern)i));
                Head(L("edit.special")); Choose(L("edit.special"), Skin.Coats.Keys.ToArray(), x => L("pattern." + x), x => x.pattern, (x, p) => x.PutCoat(p));
                if (Skin.Special(s.pattern)) { Tint(L("edit.mainColour"), x => x.fur, (x, v) => x.fur = v); Tint(L("edit.secondColour"), x => x.fur2, (x, v) => x.fur2 = v); Tint(L("edit.thirdColour"), x => x.inner, (x, v) => x.inner = v); Tint(L("edit.lightColour"), x => x.accent, (x, v) => x.accent = v); break; }
                Tint(L("edit.mainColour"), x => x.fur, (x, v) => x.fur = v);
                if (s.pattern != Pattern.solid || s.animal == Animal.bear || own) Tint(L("edit.secondColour"), x => x.fur2, (x, v) => x.fur2 = v);
                Tint(L(bird ? "edit.beakFeet" : drake ? "edit.horns" : Skin.Wild(s.animal) && s.animal != Animal.husky && s.pattern == Pattern.solid ? "edit.bellyEars" : s.animal >= Animal.pig ? "edit.thirdColour" : "edit.insideEars"), x => x.inner, (x, v) => x.inner = v); break;
            case 3:
                Tint(L("edit.eyes"), x => x.eye, (x, v) => x.eye = v); Tint(L("edit.pupils"), x => x.pupil, (x, v) => x.pupil = v);
                Slide(L("edit.eyeSize"), 0.6, 1.4, x => x.eyeSize, (x, v) => x.eyeSize = (float)v); Slide(L("edit.pupilSize"), 0.3, 0.95, x => x.pupilSize, (x, v) => x.pupilSize = (float)v);
                if (!bird && !drake && !Skin.Snout(s.animal) && s.animal < Animal.duck) Check(L("edit.nose"), () => model.Current.nose, v => model.Edit(x => x.nose = v)); break;
            case 4:
                Slide(L("edit.body"), 0.8, 1.35, x => x.chub, (x, v) => x.chub = (float)v); Slide(L("edit.head"), 0.8, 1.25, x => x.head, (x, v) => x.head = (float)v);
                if (s.animal != Animal.penguin && s.animal != Animal.duck) Slide(L(s.animal == Animal.phoenix ? "edit.crest" : drake ? "edit.horns" : "edit.ears"), 0.5, 1.5, x => x.ears, (x, v) => x.ears = (float)v);
                Slide(L("edit.tail"), 0.4, 1.3, x => x.tail, (x, v) => x.tail = (float)v);
                if (s.animal != Animal.bunny && s.animal != Animal.penguin && !Skin.Bear(s.animal) && !Skin.Farm(s.animal) && s.animal != Animal.food) Slide(L(drake ? "edit.tailWidth" : "edit.fluff"), 0.8, 3, x => x.fluff, (x, v) => x.fluff = (float)v); break;
            case 5:
                Chips(L("edit.extras"), Enum.GetNames(typeof(Genre)).Select(x => L("genre." + x)).ToArray(), (int)rack, i => { rack = (Genre)i; Fill(); }); Head(L("edit.wearing"));
                Choose(L("edit.wearing"), Skin.Clothes.Where(x => x == Accessory.none || Skin.Of(x) == rack).ToArray(), x => L("wear." + x), x => x.accessory, (x, a) => x.PutWear(a), close: true);
                bool worn = s.accessory != Accessory.none || Skin.Suit(s.pattern), winged = drake || s.animal == Animal.phoenix; if (worn) Tint(L("edit.itsColour"), x => x.accessoryColor, (x, v) => x.accessoryColor = v);
                if (winged && !Skin.Special(s.pattern)) Tint(L(s.animal == Animal.dragon ? "edit.wingsSpines" : s.animal == Animal.loong ? "edit.maneSpines" : "edit.featherTips"), x => x.wings ?? x.accessoryColor, (x, v) => { if (x.wings != null || x.accessory != Accessory.none) x.wings = v; else x.accessoryColor = v; });
                Head(L("edit.hat")); Choose(L("edit.hat"), ((Hat[])Enum.GetValues(typeof(Hat))).Where(x => x == Hat.none || Skin.Of(x) == rack).ToArray(), x => L("hat." + x), x => x.hat, (x, h) => x.PutHat(h), close: true); if (s.hat != Hat.none) Tint(L("edit.hatColour"), x => x.hatColor, (x, v) => x.hatColor = v);
                Head(L("edit.power")); Choose(L("edit.power"), Skin.PowerLabels, x => (int)x.hero, i => { model.Edit(x => x.hero = (Power)i); if (i > 0) Play(Act.run); }, null, i => i == 0 ? None() : Middle(Bits.Icon((Power)i)));
                if (s.hero != Power.none) Tint(L("edit.powerColour"), x => x.accent, (x, v) => x.accent = v); break;
            default:
                Tint(L("edit.edgeColour"), x => x.outline, (x, v) => x.outline = v); Slide(L("edit.edgeWidth"), 0, 2, x => x.outlineWidth, (x, v) => x.outlineWidth = (float)v);
                Words(L("edit.says"), x => x.Says, (x, v) => { if (v != x.Says) x.word = v; }, 10); if (s.hero == Power.none) Tint(L("edit.hearts"), x => x.accent, (x, v) => x.accent = v); break;
        }
    }
    static string Last(string v) { var e = System.Globalization.StringInfo.GetTextElementEnumerator(v); string l = ""; while (e.MoveNext()) { var t = e.GetTextElement(); l = l.EndsWith("\u200D") || t == "\uFE0F" || t == "\u200D" || t.StartsWith("\u200D") ? l + t : t; } return l; }
    void ChoosePicture()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = L("picture.pick"), Filter = L("picture.files").Replace("|", "") + "|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.tif;*.tiff" };
        if (d.ShowDialog(this) != true) return;
        try { using (System.Drawing.Image.FromFile(d.FileName)) { } model.UsePicture(d.FileName); }
        catch (Exception e) when (e is OutOfMemoryException || e is System.IO.IOException || e is UnauthorizedAccessException) { Tell(L("picture.bad")); }
    }

    static string Percent(double v) => Math.Round(v * 100) + "%";
    /// A slider for a setting that has nothing to do with the character, with its value beside it.
    Slider Level(string t, double lo, double hi, Func<double> get, Action<double> put, Func<double, string> say)
    {
        var b = new Slider { Minimum = lo, Maximum = hi, SmallChange = (hi - lo) / 50, LargeChange = (hi - lo) / 10 }; var n = new TextBlock { Width = 44, TextAlignment = TextAlignment.Right, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center }; n.SetResourceReference(TextBlock.ForegroundProperty, "soft");
        b.ValueChanged += (o, e) => { n.Text = say(b.Value); if (!filling) { put(b.Value); model.SaveSoon(); } }; updates.Add(s => { b.Value = get(); n.Text = say(b.Value); });
        var both = new DockPanel(); DockPanel.SetDock(n, Dock.Right); both.Children.Add(n); both.Children.Add(b); Row(t, both, 92); AutomationProperties.SetName(b, t); return b;
    }

    // ---- the pointer
    readonly Border pin = new Border { Height = 104, CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(1), Margin = new Thickness(20, 12, 20, 0), Visibility = Visibility.Collapsed };      // stays in sight while the rest scrolls
    readonly PointerMaker arrows = new PointerMaker(); readonly DispatcherTimer beat = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(33) };
    static readonly Dictionary<string, BitmapSource> points = new Dictionary<string, BitmapSource>();
    static BitmapSource Point(PointerSpec s, PointerState state = PointerState.arrow) { string key = state + " " + s.Key; if (points.TryGetValue(key, out var hit)) return hit; if (points.Count > 200) points.Clear(); return points[key] = Source(PointerFilm.Tile(s, 92, state)); }
    void PointerForm()
    {
        var c = model.set; var kinds = Pointers.All; var edits = new List<FrameworkElement>(); PointerSpec Now() => new PointerSpec(c, model.Current); bool Drawn() => c.hidePointer && c.showDot;
        void Changed() { model.SaveSoon(); Fill(); }
        // It moves on light and on dark, bigger than it will be, so every change is seen at once.
        var night = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
        foreach (var (at, hex) in new[] { (0.0, "F1F1EE"), (0.5, "F1F1EE"), (0.5, "191B23"), (1.0, "191B23") }) night.GradientStops.Add(new GradientStop(Mood.Of(hex), at)); night.Freeze(); pin.Background = night; pin.SetResourceReference(Border.BorderBrushProperty, "line");
        var halves = new UniformGrid { Columns = 2 }; var seen = new[] { new Image { Stretch = Stretch.None }, new Image { Stretch = Stretch.None } }; foreach (var i in seen) halves.Children.Add(i); pin.Child = halves; AutomationProperties.SetName(pin, L("tab.cursor"));
        BitmapSource[] film = null; string filmed = ""; double shownAt = 0; var clock = System.Diagnostics.Stopwatch.StartNew(); int pace = 4;
        beat.Stop(); if (tick != null) beat.Tick -= tick; beat.Tick += tick = (o, e) =>
        {
            if (tab != Arrows || !IsVisible || WindowState == WindowState.Minimized) return;
            halves.Opacity = Drawn() ? 1 : 0; var want = Now(); want.scale = 1.4 * dpi; want.size = Math.Min(want.size, 1.5); want.states = viewed == PointerState.arrow ? new List<PointerState>() : new List<PointerState> { viewed }; string key = want.Key;
            if (arrows.Ready?.key == key && arrows.Ready.whole) { if (filmed != key) { filmed = key; var a = arrows.Ready[viewed]; pace = a.ticks; film = Enumerable.Range(0, a.frames.Length).Select(i => Source(a.Picture(i), 96 * dpi)).ToArray(); } } else arrows.Want(want);
            if (film == null) return; if (film.Length > 1) shownAt = clock.Elapsed.TotalSeconds * 60 / pace; var f = film[(int)shownAt % film.Length]; foreach (var i in seen) if (i.Source != f) i.Source = f;
        }; beat.Start();

        // Windows' own, none, and then the designs, each with the colours it was given.
        Head(L("tab.cursor")); var pics = new List<(Image, PointerDesign)>();
        Choose(L("tab.cursor"), new[] { L("pointer.windows"), L("pointer.none") }.Concat(kinds.Select(k => L("pointer." + k.id))).ToArray(), s => !c.hidePointer ? 0 : !c.showDot ? 1 : 2 + Array.FindIndex(kinds, k => k.id == c.pointer),
            i => { viewed = PointerState.arrow; c.hidePointer = i > 0; if (i > 0) c.showDot = i > 1; if (i > 1) c.pointer = kinds[i - 2].id; Changed(); }, null,
            i => { if (i == 1) return None(); if (i == 0) return new Pic(46, 46, (g, z) => Bits.Plain(g, z)) { Margin = new Thickness(0, 3, 0, 3) }; var p = (Image)Middle(null); pics.Add((p, kinds[i - 2])); return p; });
        pictures.Add(s => { foreach (var (p, k) in pics) { var x = c.pointerMatch ? new PointerSpec(c, s) { design = k } : null; var own = new PointerSpec(k, c.LookOf(k.id)); if (x != null) { own.main = x.main; own.second = x.second; } Soon(forTiles, p, () => Point(own)); } });

        // Every state can be ours or Windows' own. The one under the mouse is shown above.
        Head(L("pointer.states")); var grid = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, -6, 6) }; side.Children.Add(grid);
        foreach (var (id, all) in Pointers.Groups)
        {
            var im = (Image)Middle(null); im.Width = im.Height = 54; var p = new StackPanel { Margin = new Thickness(3, 5, 3, 7) }; p.Children.Add(im); p.Children.Add(new TextBlock { Text = L("pointer.on." + id), FontSize = 11.5, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, LineHeight = 14, LineStackingStrategy = LineStackingStrategy.BlockLineHeight, Margin = new Thickness(0, 3, 0, 0) });
            var b = new Button { Content = p, Style = (System.Windows.Style)Theme.Styles["choice"], Margin = new Thickness(0, 0, 6, 6) }; AutomationProperties.SetName(b, L("pointer.states") + ": " + L("pointer.on." + id)); grid.Children.Add(b);
            b.Click += (o, e) => { bool on = c.pointerPlain.Contains(id); c.pointerPlain = on ? c.pointerPlain.Where(x => x != id).ToList() : c.pointerPlain.Concat(new[] { id }).ToList(); Changed(); }; b.MouseEnter += (o, e) => viewed = all[0]; b.MouseLeave += (o, e) => viewed = PointerState.arrow;
            updates.Add(s => { bool on = !c.pointerPlain.Contains(id); b.Tag = on ? "on" : null; b.IsEnabled = Drawn(); im.Opacity = on ? 1 : 0.35; AutomationProperties.SetItemStatus(b, on ? L("state.on") : ""); }); pictures.Add(s => Soon(forTiles, im, () => Point(new PointerSpec(c, s) { states = new List<PointerState>() }, all[0])));
        }
        Note(L("pointer.statesNote"));

        Head(L("pointer.adjust"));
        void Part(string t, double lo, double hi, Func<PointerSpec, double> get, Action<PointerLook, double> put, Func<double, string> say, Func<PointerDesign, bool> fits = null)
        {
            var b = Level(t, lo, hi, () => get(new PointerSpec(Pointers.Find(c.pointer), c.LookOf(c.pointer))), v => c.Look(c.pointer, l => put(l, v)), say); var row = (FrameworkElement)side.Children[side.Children.Count - 1]; b.ValueChanged += (o, e) => { if (!filling) Later(); };
            updates.Add(s => { row.IsEnabled = Drawn() && (fits == null || fits(Pointers.Find(c.pointer))); row.Opacity = row.IsEnabled ? 1 : 0.4; });
        }
        void Colour(string t, Func<PointerSpec, string> get, Action<PointerLook, string> put, bool matched)
        {
            Swatch(t, s => get(Now()), h => { c.Look(c.pointer, l => put(l, h)); if (matched && c.pointerMatch) { c.pointerMatch = false; } Changed(); }, () => { var n = Now(); var s = model.Current; return new[] { n.main, n.second, n.rim, n.design.main, n.design.second, n.design.rim, s.accent, s.fur }; });
            var row = (FrameworkElement)side.Children[side.Children.Count - 1]; updates.Add(s => { row.IsEnabled = Drawn(); row.Opacity = row.IsEnabled ? 1 : 0.4; });
        }
        Level(L("cursor.size"), 0.6, 2.5, () => c.pointerSize, v => c.pointerSize = v, Percent); Level(L("cursor.opacity"), 0.3, 1, () => c.pointerOpacity, v => c.pointerOpacity = v, Percent);
        Colour(L("pointer.main"), s => s.main, (l, h) => l.main = h, true); Colour(L("pointer.second"), s => s.second, (l, h) => l.second = h, true); Colour(L("pointer.rim"), s => s.rim, (l, h) => l.rim = h, false);
        Check(L("pointer.match"), () => c.pointerMatch, v => { c.pointerMatch = v; Changed(); });
        Part(L("pointer.line"), 0, 4, s => s.line, (l, v) => l.line = v, v => v.ToString("0.0", Lang.Culture)); Part(L("pointer.glow"), 0, 1, s => s.glow, (l, v) => l.glow = v, Percent); Part(L("pointer.shadow"), 0, 1, s => s.shadow, (l, v) => l.shadow = v, Percent);
        Part(L("pointer.tilt"), -180, 180, s => s.tilt, (l, v) => l.tilt = Math.Abs(v) < 3 ? 0 : v, v => Math.Round(Math.Abs(v) < 3 ? 0 : v) + "\u00B0", k => k.id != "dot"); Part(L("pointer.speed"), 0, 1, s => s.speed, (l, v) => l.speed = v, v => v < 0.015 ? L("pointer.stands") : Percent(v), k => k.moves);
        var back = Make("pointer.reset", "pill", () => { c.Forget(c.pointer); c.pointerSize = c.pointerOpacity = 1; c.pointerMatch = false; Changed(); }, false); back.HorizontalAlignment = HorizontalAlignment.Left; back.Margin = new Thickness(0, 10, 0, 0); side.Children.Add(back);
    }
    EventHandler tick; PointerState viewed = PointerState.arrow;
    /// The small pictures follow a moment after the last change.
    void Later()
    {
        if (later == null) { later = new DispatcherTimer { Interval = TimeSpan.FromSeconds(0.14) }; later.Tick += (o, e) => { later.Stop(); Shots(model.Current); }; }
        later.Stop(); later.Start();
    }

    /// The shows. They are on the screen, so the other half of the app has to be told.
    void StuntForm()
    {
        var c = model.set; Head(L("stunt.title")); foreach (var part in new[] { Theatre.Funny, Theatre.Cool }) Chips(L("stunt.title"), part.Select(x => L("stunt." + x)).ToArray(), -1, i => model.link?.Send("stunt:" + part[i]));
        var b = new ComboBox { ItemsSource = Theatre.Mixes.Select(x => L("stunt.mix." + x)).ToArray() }; b.SelectionChanged += (o, e) => { if (filling || b.SelectedIndex < 0) return; c.stunts = Theatre.Mixes[b.SelectedIndex]; model.SaveSoon(); }; updates.Add(s => b.SelectedIndex = Math.Max(0, Array.IndexOf(Theatre.Mixes, c.stunts))); Row(L("stunt.alone"), b); Note(L("stunt.note"));
    }
    void NamesForm()
    {
        var c = model.set; Head(L("names.title")); Check(L("names.show"), () => c.names, v => { c.names = v; model.SaveSoon(); });
        Words(L("names.character"), x => x.Title, (x, v) => { if (v != x.Title) x.name = v; });
        var b = new TextBox { MaxLength = 300 }; b.TextChanged += (o, e) => { if (filling) return; c.flockNames = b.Text; model.SaveSoon(); }; updates.Add(s => { if (b.Text != c.flockNames) b.Text = c.flockNames; }); Row(L("flock.title"), b); Note(L("names.note"));
    }
    /// The little ones that walk behind it. They follow every change at once, on the screen.
    void FlockForm()
    {
        var c = model.set; Head(L("flock.title")); Check(L("flock.on"), () => c.flock, v => { c.flock = v; model.SaveSoon(); Fill(); }); Note(L("flock.note")); int first = side.Children.Count; string Times(double v) => Percent(v);
        void List(string t, string[] ids, Func<string, string> say, Func<string> get, Action<string> put)
        {
            var b = new ComboBox { ItemsSource = ids.Select(say).ToArray() }; b.SelectionChanged += (o, e) => { if (filling || b.SelectedIndex < 0) return; put(ids[b.SelectedIndex]); model.SaveSoon(); Fill(); }; updates.Add(s => b.SelectedIndex = Math.Max(0, Array.IndexOf(ids, get()))); Row(t, b, 92);
        }
        var many = Level(L("flock.count"), 1, Flock.Most, () => c.flockCount, v => c.flockCount = (int)Math.Round(v), v => Math.Round(v).ToString()); many.TickFrequency = 1; many.IsSnapToTickEnabled = true; many.SmallChange = 1;
        Level(L("cursor.size"), 0.25, 0.7, () => c.flockSize, v => c.flockSize = v, Times); Level(L("flock.gap"), 0.6, 2.5, () => c.flockGap, v => c.flockGap = v, Times);
        List(L("flock.form"), Enum.GetNames(typeof(global::FlockForm)), x => L("flock.form." + x), () => c.flockForm, v => c.flockForm = v);
        List(L("flock.kind"), Flock.Kinds, x => L(x == "same" || x == "mix" ? "flock.kind." + x : "animal." + x), () => c.flockKind, v => c.flockKind = v);
        List(L("flock.colour"), Enum.GetNames(typeof(FlockColour)), x => L("flock.colour." + x), () => c.flockColour, v => c.flockColour = v);
        Swatch(L("flock.tint"), s => c.flockTint, h => { c.flockTint = h; model.SaveSoon(); Fill(); }, () => { var s = model.Current; return new[] { s.fur, s.fur2, s.inner, s.accent, "FFD23F", "FF8FB8", "7FD8FF", "9BE07A" }; }); var tint = (FrameworkElement)side.Children[side.Children.Count - 1]; updates.Add(s => tint.Visibility = c.flockColour == "own" ? Visibility.Visible : Visibility.Collapsed);
        Level(L("flock.round"), 0.8, 1.35, () => c.flockRound, v => c.flockRound = v, Times); Level(L("edit.head"), 0.85, 1.3, () => c.flockHead, v => c.flockHead = v, Times); Level(L("edit.ears"), 0.5, 1.5, () => c.flockEars, v => c.flockEars = v, Times);
        var rows = side.Children.Cast<FrameworkElement>().Skip(first).ToArray(); updates.Add(s => { foreach (var r in rows) { r.IsEnabled = c.flock; r.Opacity = c.flock ? 1 : 0.4; } });
    }

    void CursorForm()
    {
<<<<<<< HEAD
        var c = model.set; PlaySlider vol = null; PlaySwitch dot = null;
        PlaySlider Level(string t, string bit, double lo, double hi, Func<double> get, Action<double> put) => Slide(t, bit, lo, hi, s => get(), v => { put(v); model.SaveSoon(); });
        void Line() => side.Children.Add(new Border { Height = 1, Background = Toy.B("000000", 0.1), Margin = new Thickness(0, 4, 0, 12) });
        Level(L("cursor.size"), "size", 36, 150, () => c.size, v => c.size = v); Level(L("cursor.opacity"), "opacity", 0.3, 1, () => c.opacity, v => c.opacity = v); Line(); ToyTiles(); Line();
        Check(L("cursor.hideArrow"), () => c.hidePointer, v => { c.hidePointer = v; dot.IsEnabled = v; model.SaveSoon(); });
        dot = Check(L("cursor.dot"), () => c.showDot, v => { c.showDot = v; model.SaveSoon(); }); dot.IsEnabled = c.hidePointer;
        Check(L("cursor.typing"), () => c.hideTyping, v => { c.hideTyping = v; model.SaveSoon(); }); Check(L("cursor.naps"), () => c.naps, v => { c.naps = v; model.SaveSoon(); });
        Check(L("cursor.quiet"), () => c.quietFullscreen, v => { c.quietFullscreen = v; model.SaveSoon(); });
        Check(L("cursor.quietSystem"), () => c.quietSystem, v => { c.quietSystem = v; model.SaveSoon(); });
        Check(L("cursor.pauseBattery"), () => c.pauseBattery, v => { c.pauseBattery = v; model.SaveSoon(); });
        Check(L("cursor.pauseIdle"), () => c.pauseIdle, v => { c.pauseIdle = v; model.SaveSoon(); }); Line();
        Check(L("cursor.sounds"), () => c.sounds, v => { c.sounds = v; vol.IsEnabled = v; model.SaveSoon(); model.Sound(Act.meow); });
        vol = Level(L("cursor.volume"), "volume", 0.05, 1, () => c.soundVolume, v => { c.soundVolume = v; model.Sound(Act.meow); }); vol.IsEnabled = c.sounds; Line();
        Check(L("cursor.login"), () => model.AtLogin, v => { try { model.AtLogin = v; } catch (Exception e) when (e is UnauthorizedAccessException || e is System.Security.SecurityException) { System.Windows.MessageBox.Show(this, L("cursor.loginRefused", "reason", e.Message), "Cat Cursor"); } Fill(); }); Line();
=======
        var c = model.set; Slider vol = null;
        Head(L("cursor.onScreen")); Level(L("cursor.size"), 36, 150, () => c.size, v => c.size = v, v => Math.Round(v).ToString()); Level(L("cursor.opacity"), 0.3, 1, () => c.opacity, v => c.opacity = v, Percent);
        Level(L("cursor.distance"), 0, 200, () => c.distance, v => c.distance = v, v => Math.Round(v).ToString()); Note(L("cursor.distanceNote")); StuntForm(); FlockForm(); NamesForm();
        // How it gets around: every tile shows the character itself doing it.
        Head(L("ride.title")); var ways = (Ride[])Enum.GetValues(typeof(Ride)); var shots = new List<(Image, Ride)>(); string rider = "";
        Choose(L("ride.title"), ways.Select(r => L("ride." + r)).ToArray(), s => Array.IndexOf(ways, Rides.Read(c.ride)), i => { c.ride = ways[i].ToString(); model.SaveSoon(); Play(Act.run); Fill(); }, null, i => { if (ways[i] == Ride.none) return None(); var p = (Image)Middle(null); p.Width = p.Height = 74; p.Margin = new Thickness(0); shots.Add((p, ways[i])); return p; }, 3);
        updates.Add(s => { if (rider == s.Key) return; rider = s.Key; foreach (var (p, r) in shots) Soon(forTiles, p, () => Source(r == Ride.any ? Rides.Mix(s, 148) : Rides.Picture(r, s, 148))); }); Note(L("ride.note"));
        Head(L("toy.title")); var toys = new[] { Plaything.none, Plaything.any }.Concat(Toys.Real).ToArray(); var balls = new List<(Image, Plaything)>(); string wool = "";
        Choose(L("toy.title"), toys.Select(k => L("toy." + k)).ToArray(), s => Array.IndexOf(toys, Toys.Read(c.toy)), i => { c.toy = toys[i].ToString(); model.SaveSoon(); if (toys[i] != Plaything.none) Play(Act.play); Fill(); }, null, i => { if (toys[i] == Plaything.none) return None(); var p = (Image)Middle(null); balls.Add((p, toys[i])); return p; }, 3);     // it shows at once how that looks
        updates.Add(s => { if (wool == Model.Accent) return; wool = Model.Accent; foreach (var (p, k) in balls) Soon(forTiles, p, () => Source(Toys.Picture(k, 100))); }); Note(L("toy.note"));       // the yarn has the character's colour
        Head(L("cursor.manners")); Check(L("cursor.typing"), () => c.hideTyping, v => { c.hideTyping = v; model.SaveSoon(); }); Check(L("cursor.fullScreen"), () => c.hideFull, v => { c.hideFull = v; model.SaveSoon(); }); Check(L("cursor.naps"), () => c.naps, v => { c.naps = v; model.SaveSoon(); });
        Head(L("cursor.powers")); var much = new ComboBox { ItemsSource = Enum.GetNames(typeof(PowerLevel)).Select(n => L("level." + n)).ToArray() }; much.SelectionChanged += (o, e) => { if (!filling && much.SelectedIndex >= 0) { c.powers = (PowerLevel)much.SelectedIndex; model.SaveSoon(); } };
        updates.Add(s => much.SelectedIndex = (int)c.powers); Row(L("cursor.strength"), much); Note(L("cursor.powersNote"));
        Head(L("cursor.card")); cards = cards ?? Renderer.Cards(); var ids = new[] { "" }.Concat(cards).Concat(new[] { Renderer.Processor }).ToList(); var draw = new ComboBox { ItemsSource = new[] { L("level.auto") }.Concat(cards.Select(x => x.Replace("(TM)", "").Replace("(R)", ""))).Concat(new[] { L("cursor.cardProcessor") }).ToArray() };
        draw.SelectionChanged += (o, e) => { if (!filling && draw.SelectedIndex >= 0) { c.card = ids[draw.SelectedIndex]; Renderer.Choose(c.card); model.SaveSoon(); } };
        updates.Add(s => draw.SelectedIndex = Math.Max(0, ids.IndexOf(c.card ?? ""))); draw.Margin = new Thickness(0, 0, 0, 8); AutomationProperties.SetName(draw, L("cursor.card")); side.Children.Add(draw); Note(L("cursor.cardNote"));
        Head(L("cursor.sound")); Check(L("cursor.sounds"), () => c.sounds, v => { c.sounds = v; vol.IsEnabled = v; model.SaveSoon(); model.Sound(Act.meow); });
        vol = Level(L("cursor.volume"), 0.05, 1, () => c.soundVolume, v => { c.soundVolume = v; model.Sound(Act.meow); }, Percent); vol.IsEnabled = c.sounds;
        Head(L("cursor.startup")); Check(L("cursor.login"), () => model.AtLogin, v => { try { model.AtLogin = v; } catch (Exception e) when (e is UnauthorizedAccessException || e is System.Security.SecurityException) { Tell(L("cursor.loginRefused", "reason", e.Message)); } Fill(); });
        Note(L("cursor.shortcutTitle")).Margin = new Thickness(0, 6, 0, 6);
        var keys = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var k in new[] { "Ctrl", "Alt", "Shift", "C" }) { var cap = new Border { CornerRadius = new CornerRadius(7), Padding = new Thickness(10, 4, 10, 5), Margin = new Thickness(0, 0, 5, 0), BorderThickness = new Thickness(1, 1, 1, 2), Child = new TextBlock { Text = k, FontSize = 12.5 } }; cap.SetResourceReference(Border.BackgroundProperty, "field"); cap.SetResourceReference(Border.BorderBrushProperty, "raised"); keys.Children.Add(cap); } side.Children.Add(keys);
>>>>>>> adi/main
        Head(L("cursor.reactsTitle"));
        foreach (var line in new[] { "click", "drag", "scroll", "volume", "gentle", "hard", "opening", "alone" }.Select(k => L("reacts." + k)))
        {
            int at = line.IndexOfAny(new[] { ':', '\uFF1A' }); var d = new DockPanel { Margin = new Thickness(0, 0, 0, 7) }; string does = line.Substring(at + 1).Trim();
            if (at > 0) { var a = new TextBlock { Text = line.Substring(0, at).Trim(), Width = 120, Margin = new Thickness(0, 0, 8, 0), TextWrapping = TextWrapping.Wrap }; a.SetResourceReference(TextBlock.ForegroundProperty, "soft"); d.Children.Add(a); }
            d.Children.Add(new TextBlock { Text = does.Length > 0 ? does.Substring(0, 1).ToUpper(Lang.Culture) + does.Substring(1) : "", TextWrapping = TextWrapping.Wrap }); side.Children.Add(d);
        }
    }

    // ---- languages
    readonly List<Action> texts = new List<Action>();       // what has to be said again in another language
    static string L(string key, params string[] fill) => Lang.L(key, fill);
    void Speak()
    {
        FontFamily = Theme.Text; name.FontFamily = Theme.Display; try { Language = System.Windows.Markup.XmlLanguage.GetLanguage(Lang.Now.code == "" ? "en" : Lang.Now.code); } catch (ArgumentException) { }
        foreach (var t in texts) t(); listed = null; form = ""; Refresh();
    }
    /// Every language shows how its cats say hello, so people who can't read the current one still find theirs.
    Grid Say(string word, double size, double h, Mood.Part fill, Mood.Part ink)
    {
        var g = new Grid { Height = h }; g.Children.Add(new Pic(0, 0, (d, z) => Bits.Bubble(d, z, paint[(int)fill].Brush)));
        var t = new TextBlock { Text = word, FontSize = size, FontWeight = FontWeights.Bold }; t.SetResourceReference(TextBlock.ForegroundProperty, ink.ToString()); g.Children.Add(new Viewbox { StretchDirection = StretchDirection.DownOnly, Margin = new Thickness(11, 0, 11, 7), Child = t }); return g;
    }
    public FrameworkElement Languages()
    {
        var grid = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, 4, 0) }; var all = new StackPanel { Width = 304 }; all.Children.Add(new TextBlock { Text = L("language.title"), FontSize = 14.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(4, 0, 0, 8) });
        void Card(string id, global::Language l, string title)
        {
            bool on = id == "" ? Lang.All.All(x => x.id != model.set.language) : id == model.set.language; var p = new StackPanel { Margin = new Thickness(9, 9, 9, 8) }; p.Children.Add(Say(l.texts.TryGetValue("word.meow", out var w) ? w : Lang.English.texts["word.meow"], 15, 41, on ? Mood.Part.accent : Mood.Part.raised, on ? Mood.Part.onaccent : Mood.Part.ink));
            p.Children.Add(new TextBlock { Text = title, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(3, 3, 0, 0) });
            var b = new Button { Content = p, Style = (System.Windows.Style)Theme.Styles["choice"], Margin = new Thickness(0, 0, 6, 6), Tag = on ? "on" : null }; b.Click += (o, e) => { talk.IsOpen = false; model.Speak(id); }; AutomationProperties.SetName(b, title); if (on) AutomationProperties.SetItemStatus(b, L("state.on")); grid.Children.Add(b);
        }
        Card("", Lang.Match(System.Globalization.CultureInfo.CurrentUICulture.Name) ?? Lang.English, L("language.auto")); foreach (var l in Lang.All) Card(l.id, l, l.ToString());
        all.Children.Add(new ScrollViewer { Content = grid, MaxHeight = 372, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        void Do(string key, Action a) { var b = Make(key, "move", () => { talk.IsOpen = false; Dispatcher.BeginInvoke(a); }, false); b.HorizontalAlignment = HorizontalAlignment.Left; all.Children.Add(b); }
        Do("language.add", AddLanguage); Do("language.create", CreateLanguage); if (Lang.Now.file != null) Do("language.remove", () => Try(() => { Lang.Remove(Lang.Now); model.Speak(""); }));
        var box = Theme.Sheet(all, new Thickness(12, 13, 8, 9)); System.Windows.Documents.TextElement.SetFontFamily(box, FontFamily); System.Windows.Documents.TextElement.SetFontSize(box, FontSize); System.Windows.Input.KeyboardNavigation.SetTabNavigation(box, System.Windows.Input.KeyboardNavigationMode.Cycle);
        box.PreviewKeyDown += (o, e) => { if (e.Key == System.Windows.Input.Key.Escape) { talk.IsOpen = false; bubble.Focus(); e.Handled = true; } }; return box;
    }
    /// A click on the bubble closes the list first, and must not open it again.
    void Talk() { if ((DateTime.UtcNow - hushed).TotalSeconds < 0.25) return; talk.Child = Languages(); talk.IsOpen = true; }
    void Tell(string s) => System.Windows.MessageBox.Show(this, s, "Cat Cursor");
    void Try(Action a) { try { a(); } catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException) { Tell(e.Message); } }
    void AddLanguage()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = L("language.pick"), Filter = "JSON|*.json" }; if (d.ShowDialog(this) != true) return;
        int Count(Dictionary<string, string> t) => t.Keys.Count(k => Lang.English.texts.ContainsKey(k) && global::Language.Base(k) == k);
        Try(() => { try { var l = Lang.Add(d.FileName); model.Speak(l.id); Tell(L("language.added", "name", l.name, "done", Count(l.texts).ToString(), "total", Count(Lang.English.texts).ToString())); } catch (global::Language.Problem e) { Tell(L("language.bad", "reason", L(e.Message))); } });
    }
    void CreateLanguage()
    {
        var d = new Microsoft.Win32.SaveFileDialog { FileName = "my-language.json", Filter = "JSON|*.json" }; if (d.ShowDialog(this) != true) return;
        Try(() => { System.IO.File.WriteAllText(d.FileName, Lang.Template()); System.Diagnostics.Process.Start(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "/select,\"" + d.FileName + "\""); Tell(L("language.created")); });
    }

    // ---- for the tests
    public void Do(Act a, bool scroll) { Play(a); if (scroll) panel.ScrollToBottom(); }
    public Color Paint(Mood.Part p) => paint[(int)p].Color;
    public void OpenTab(int i) => Tab(i);
    public void OpenLanguages(bool open) { if (open) bubble.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); else talk.IsOpen = false; }
    public bool LanguagesOpen => talk.IsOpen;
    /// Presses every choice in one section and moves every slider. Returns how many.
    public int ClickForm(int i)
    {
        Tab(i); int n = 0; IEnumerable<FrameworkElement> Inside(DependencyObject o) { foreach (var c in LogicalTreeHelper.GetChildren(o).OfType<FrameworkElement>()) { yield return c; foreach (var d in Inside(c)) yield return d; } }
        for (int k = 0; ; k++) { var all = Inside(side).OfType<Button>().Where(b => b.Style == (System.Windows.Style)Theme.Styles["choice"]).ToList(); if (k >= all.Count || tab != i) break; all[k].RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); n++; }
        Tab(i); foreach (var b in Inside(side).OfType<Slider>().ToList()) foreach (double q in new[] { 0, 1, 0.5 }) { b.Value = b.Minimum + (b.Maximum - b.Minimum) * q; n++; } return n;
    }
    public Picker OpenPicker() { Tab(2); foreach (var d in side.Children.OfType<DockPanel>()) foreach (var b in d.Children.OfType<Button>()) { b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); return picker; } return null; }
    /// A picture of the window's contents, `zoom` times as sharp as the screen.
    public void Snap(string path, double zoom = 1)
    {
        var root = (FrameworkElement)Content; if (zoom != 1) { sharp = zoom; placed = false; Draw(0.001f); UpdateLayout(); }
        Save(root, root.ActualWidth, root.ActualHeight, path, zoom); if (zoom != 1) { sharp = 1; placed = false; }
    }
    public void Save(FrameworkElement what, double w, double h, string path, double zoom)
    {
        var r = new RenderTargetBitmap((int)(w * zoom), (int)(h * zoom), 96 * zoom, 96 * zoom, PixelFormats.Pbgra32); var v = new DrawingVisual();
        using (var g = v.RenderOpen()) { var all = new Rect(0, 0, w, h); g.DrawRectangle(new SolidColorBrush(Paint(Mood.Part.page)), null, all); g.DrawRectangle(new VisualBrush(what) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top }, null, all); }
        r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = System.IO.File.Create(path)) e.Save(f);
    }
    public IEnumerable<string> ClickEverything()     // presses every move, tab and style
    {
        void Press(Button b) => b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        foreach (var m in moves) { Press(m.Value); yield return "move " + m.Key; }
        for (int i = Cursor; i >= 0; i--) { Press(sections[i]); yield return i == Cursor ? "cursor tab" : "tab " + Sections[i].icon; } Press(bone); yield return "bones on"; Press(bone); yield return "bones off";
        const int face = 3; foreach (var t in tiles.ToList()) { if (tab != face) Tab(face); Press(t.button); yield return "style " + model.Current.name; }        // a tab without pictures: drawing every animal again for each of them took two thirds of the whole test. ClickForm looks at those
    }
}

/// Rows that wrap, each one centred and about as long as the others.
sealed class Rows : System.Windows.Controls.Panel
{
    Size Place(double width, bool put)
    {
        var all = Children.Cast<UIElement>().ToList(); int Lines(double most) { int n = 1; double x = 0; foreach (var c in all) { double w = c.DesiredSize.Width; if (x > 0 && x + w > most) { n++; x = 0; } x += w; } return n; }
        double full = Math.Max(width, 1), narrow = all.Sum(c => c.DesiredSize.Width) / Lines(full); while (narrow < full && Lines(narrow) > Lines(full)) narrow += 4; narrow = Math.Min(narrow, full);
        double y = 0, at = 0; var row = new List<UIElement>();
        void Flush() { double h = 0, x = (width - at) / 2; foreach (var c in row) { if (put) c.Arrange(new Rect(new Point(x, y), c.DesiredSize)); x += c.DesiredSize.Width; h = Math.Max(h, c.DesiredSize.Height); } y += h; row.Clear(); at = 0; }
        foreach (var c in all) { if (row.Count > 0 && at + c.DesiredSize.Width > narrow) Flush(); row.Add(c); at += c.DesiredSize.Width; }
        Flush(); return new Size(width, y);
    }
    protected override Size MeasureOverride(Size s) { foreach (UIElement c in Children) c.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); return Place(double.IsInfinity(s.Width) ? 480 : s.Width, false); }
    protected override Size ArrangeOverride(Size s) { Place(s.Width, true); return s; }
}
