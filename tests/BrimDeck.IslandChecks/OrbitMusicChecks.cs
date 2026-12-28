using System.Reflection;
using System.Runtime.CompilerServices;
using BrimDeck;
using BrimDeck.Core;
using BrimDeck.Core.Notices;

// Music and island transition checks with no live audio, user profile or media files.
internal static class OrbitMusicChecks
{
    internal static int Run()
    {
        var player = (LocalPlayer)RuntimeHelpers.GetUninitializedObject(typeof(LocalPlayer));
        var memory = new MusicMemory { Queue = ["a","b","c","d"], Cursor = 0, Song = "a" };
        var songs = memory.Queue.ToDictionary(id => id,
            id => new LocalSong { Id = id, Album = id == "d" ? "Other" : "First", Offline = id == "b" });
        void Set(string name, object value) => typeof(LocalPlayer).GetField($"<{name}>k__BackingField",
            BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(player, value);
        Set("M", memory);
        Set("ById", songs);
        void Expect(params int[] wanted)
        {
            if (!player.Upcoming().SequenceEqual(wanted)) throw new InvalidOperationException("Unexpected queue preview");
        }
        Expect(2, 3);
        player.SleepMode = "Album"; Expect(2);
        player.SleepMode = "Track"; Expect();
        player.SleepMode = "";
        memory.Repeat = MediaRepeat.Track; Expect(0);
        memory.Cursor = 3; memory.Song = "d";
        memory.Repeat = MediaRepeat.None; Expect();
        memory.Repeat = MediaRepeat.List; Expect(0, 2);
        player.SleepMode = "Queue"; Expect();
        memory.Queue.Clear(); Expect();
        player.SleepMode = "";
        memory.Repeat = MediaRepeat.None;
        memory.Queue = ["a","b","a","c","d","a","c","d"];
        memory.Song = "a"; memory.Cursor = 0;
        Expect(2, 3, 4, 5, 6, 7);
        memory.Repeat = MediaRepeat.List; memory.Cursor = 5;
        Expect(6, 7, 0, 2, 3, 4);

        var hover = typeof(MainWindow).GetMethod("HoverPartOf", BindingFlags.Static | BindingFlags.NonPublic)!;
        var part = hover.Invoke(null, [CompactPart.Notices])!;
        if (part.GetType().GetProperty("Page")!.GetValue(part) != null)
            throw new InvalidOperationException("Notice icons redirected the opening page");

        var measure = typeof(MainWindow).GetMethod("MeasureAlert", BindingFlags.Static | BindingFlags.NonPublic)!;
        double Width(string label) => (double)measure.Invoke(null, [new SolarCard(SolarKind.Song, label)])!;
        if (!(Width("Alive") < Width("Sarve Kharaman") && Width(new string('a', 250)) < 300))
            throw new InvalidOperationException("Song alert sizing regression");
        double transport = (double)measure.Invoke(null, [new SolarCard(SolarKind.Resumed, "Alive")])!;
        if (transport - Width("Alive") != 26)
            throw new InvalidOperationException("Song alert still reserves the playback icon slot");
        CheckRibbonWheel();
        CheckQueueSlotAndTools();
        CheckLanding();
        CheckPresentation();
        CheckAlertHandoff();
        CheckSuppressedAlertRow();
        CheckNotchMotion();
        Console.WriteLine("Orbit music checks passed");
        return 0;
    }

    private static void CheckQueueSlotAndTools()
    {
        var slot = new System.Windows.Controls.Decorator();
        MainWindow.SetQueueSlot(slot, false, false);
        var row = slot.Child = new MainWindow.RibbonRow();
        MainWindow.SetQueueSlot(slot, true, true);
        if (slot.Height != 0 || slot.Opacity != 0 || !slot.HasAnimatedProperties)
            throw new InvalidOperationException("Queue flashed before its first animation tick");
        MainWindow.SetQueueSlot(slot, true, false);
        if (slot.Height <= 0 || slot.Opacity != 1 || slot.Child != row)
            throw new InvalidOperationException("Queue did not settle on its original row");
        MainWindow.SetQueueSlot(slot, false, false);
        if (slot.Child != null || slot.Height != 0 || slot.IsHitTestVisible)
            throw new InvalidOperationException("Hidden queue still holds space or catches input");
        if (SolarBadges.Countdown(85, "نوروز") != "۸۵ روز تا نوروز" ||
            SolarBadges.Countdown(103, "تعطیلی") != "۱۰۳ روز تا تعطیلی")
            throw new InvalidOperationException("Persian countdown digits");
        foreach (var kind in new[] { SolarKind.Sleep, SolarKind.Output })
        {
            var tool = MainWindow.MusicToolGlyph(kind, System.Windows.Media.Brushes.White);
            if (tool.Width != 18 || tool.Height != 18 || tool.Child is not System.Windows.Controls.Canvas canvas ||
                canvas.Children[0] is not System.Windows.Shapes.Path path ||
                (kind == SolarKind.Sleep
                    ? path.Stroke == null || path.Fill != null || path.StrokeThickness != 1.5
                    : path.Fill == null || path.Stroke != null))
                throw new InvalidOperationException("Mismatched toolbar glyphs");
        }
    }

    private static void CheckRibbonWheel()
    {
        int position = 0;
        var row = new MainWindow.RibbonRow { Advance = steps => position = Math.Clamp(position + steps, 0, 5) };
        void Wheel(int delta, int expected)
        {
            var args = new System.Windows.Input.MouseWheelEventArgs(System.Windows.Input.Mouse.PrimaryDevice,
                Environment.TickCount, delta) { RoutedEvent = System.Windows.Input.Mouse.PreviewMouseWheelEvent };
            row.RaiseEvent(args);
            if (!args.Handled || position != expected) throw new InvalidOperationException("Carousel wheel routing");
        }
        Wheel(120, 0);
        Wheel(-30, 0);
        Wheel(-90, 1);
        Wheel(-240, 3);
        Wheel(120, 2);
        Wheel(-360, 5);
        Wheel(-120, 5);
    }

    private static void CheckLanding()
    {
        foreach (var scale in new[] { 1, 1.25, 1.5, 1.75, 2, 2.25 })
        foreach (var size in new[] { 156.8, 151.2, 187.4 })
        foreach (var reverse in new[] { false, true })
        {
            double from = reverse ? size : 56, to = reverse ? 56 : size;
            double target = 250.4 + (from - to) / 2;
            var curve = new CompactLanding(250.4, from, target, to, scale);
            var prior = curve.Frame(0);
            for (int i = 1; i <= 120; i++)
            {
                var next = curve.Frame(i / 120d);
                int direction = Math.Sign(to - from);
                if (direction * (next.Left - prior.Left) > 1e-6 ||
                    direction * (next.Left + next.Width - prior.Left - prior.Width) < -1e-6)
                    throw new InvalidOperationException($"Edge reversed at {scale}x");
                prior = next;
            }
            if (curve.Frame(.99) != (target, to) || prior != (target, to))
                throw new InvalidOperationException("Compact surface jumps when the animation ends");
        }
        foreach (var (from, to) in new[] { (32d, 4d), (4d, 32d) })
        {
            var animation = MainWindow.FoldNotch(from, to, 800);
            var clock = animation.CreateClock();
            clock.Controller!.Begin();
            foreach (int ms in new[] { 368, 400, 432 })
            {
                clock.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(ms),
                    System.Windows.Media.Animation.TimeSeekOrigin.BeginTime);
                if (Math.Abs(animation.GetCurrentValue(from, to, clock)) > .0001)
                    throw new InvalidOperationException("Notch moved away from its edge while visible");
            }
        }
    }

    private static void CheckPresentation()
    {
        var notices = new AttentionCoordinator();
        var now = DateTimeOffset.UtcNow;
        var toast = new AttentionItem {
            Kind = AttentionKind.Notice, Lane = "preview", Key = "capture",
            Payload = new Notice { Origin = NoticeOrigin.Windows }, Duration = TimeSpan.FromSeconds(2)
        };
        notices.Submit(toast, now);
        notices.Presented(toast, now.AddMilliseconds(700));
        notices.Presented(toast, now.AddMilliseconds(1400));
        notices.Tick(now.AddMilliseconds(2050));
        if (notices.Current("preview") != toast) throw new InvalidOperationException("Notice expired during presentation");
        notices.Tick(now.AddMilliseconds(2750));
        if (notices.Current("preview") != null) throw new InvalidOperationException("Repeated presentation reset the timer");
    }

    private static void CheckAlertHandoff()
    {
        var gate = new MainWindow.FlashGate();
        for (long i = 1; i < 501; i += 2)
        {
            if (!gate.Accept(i, false)) throw new InvalidOperationException("New copy suppressed");
            gate.Interrupt();
            if (gate.Accept(i, false)) throw new InvalidOperationException("Replayed copy");
            if (gate.Accept(i + 1, true) || gate.Accept(i + 1, false))
                throw new InvalidOperationException("Stale flash after a notice");
            if (!gate.Accept(0, false)) throw new InvalidOperationException("Clock did not resume");
        }
        var secondDisplay = new MainWindow.FlashGate();
        if (!secondDisplay.Accept(500, false)) throw new InvalidOperationException("Cross-display suppression");
    }

    private static void CheckSuppressedAlertRow()
    {
        // Fullscreen can suppress SolarPaint for the entire flash. Normal layout
        // restores the parent on return, but there is no alert panel to unmount.
        var deck = (MainWindow)RuntimeHelpers.GetUninitializedObject(typeof(MainWindow));
        deck.Compact = new System.Windows.Controls.Grid();
        deck.CompactRings = new System.Windows.Controls.StackPanel();
        deck.Compact.Children.Add(deck.CompactRings);
        var hold = typeof(MainWindow).GetMethod("HoldCompactRow", BindingFlags.Instance | BindingFlags.NonPublic)!;
        for (int i = 0; i < 2; i++)
        {
            hold.Invoke(deck, null);
            if (deck.Compact.Visibility != System.Windows.Visibility.Hidden)
                throw new InvalidOperationException("Compact row visible during alert handoff");
            deck.Compact.Visibility = System.Windows.Visibility.Visible;
            deck.Compact.Opacity = 1;
            if (deck.CompactRings.Opacity != 1)
                throw new InvalidOperationException("Suppressed alert left the compact row transparent");
        }
    }

    private static void CheckNotchMotion()
    {
        foreach (double gap in new[] { 0, 4.8, 11, 21.25 })
        foreach (int duration in new[] { 120, 330, 700 })
        {
            var inward = MainWindow.FoldGap(gap, 0, duration);
            var outward = MainWindow.FoldGap(0, gap, duration);
            var one = inward.CreateClock();
            var two = outward.CreateClock();
            one.Controller!.Begin();
            two.Controller!.Begin();
            for (int i = 0; i <= 100; i++)
            {
                one.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(duration * i / 100d),
                    System.Windows.Media.Animation.TimeSeekOrigin.BeginTime);
                two.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(duration * (100-i) / 100d),
                    System.Windows.Media.Animation.TimeSeekOrigin.BeginTime);
                double x = inward.GetCurrentValue(new System.Windows.Thickness(), new System.Windows.Thickness(), one).Top;
                double y = outward.GetCurrentValue(new System.Windows.Thickness(), new System.Windows.Thickness(), two).Top;
                if (Math.Abs(x - y) > .001 || (i >= 46 && x > .001) || (i == 0 && Math.Abs(gap - x) > .001))
                    throw new InvalidOperationException($"Notch gap drift at {duration}ms, {gap} DIP, step {i}");
            }
        }
    }
}
