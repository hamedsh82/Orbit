// Orbit · inline shortcuts keep the full library and editable queue available.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using BrimDeck.Core;

namespace BrimDeck;
public partial class MainWindow
{
    Grid? _playerGrid;
    StackPanel? _drawerArea;
    int _playerTheme;
    bool? _drawerVisible;
    bool _queueShown, _albumsShown;
    void ReleaseDrawerHost()
    {
        _playerGrid = null;
        _drawerArea = null;
        _drawerVisible = null;
        _queueShown = _albumsShown = false;
    }
    bool _showAlbums, _showNext;
    int _albumStart = -1;
    string? _lastCarouselAlbum;
    // A track change recreates the player header twice (title, then artwork).
    // Keep the viewport, loaded thumbnails and running animation through both passes.
    // The title, the gaps between tiles and the end stops all own the wheel.
    // Fractional deltas from a touchpad move a card only after a full step.
    internal sealed class RibbonRow : Grid
    {
        private int _remainder;
        private long _lastWheel;
        internal Action<int>? Advance { get; set; }
        internal RibbonRow() => Background = Brushes.Transparent;

        internal void Turn(int delta)
        {
            long now = Environment.TickCount64;
            if (now - _lastWheel >= HorizontalSwipe.Quiet.TotalMilliseconds ||
                Math.Sign(_remainder) != Math.Sign(delta)) _remainder = 0;
            _lastWheel = now;
            _remainder += delta;
            int steps = _remainder / Mouse.MouseWheelDeltaForOneLine;
            _remainder %= Mouse.MouseWheelDeltaForOneLine;
            if (steps != 0) Advance?.Invoke(steps);
        }
        protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
        {
            e.Handled = true;
            Turn(-e.Delta);
        }
    }

    private bool TurnRibbonAtPointer(int delta)
    {
        if (!GesturesAllowed || !LocalActive || _localPage != "Playing" ||
            _drawerArea is not { IsVisible: true, IsHitTestVisible: true }) return false;
        var point = BrimDeck.Native.WindowsHost.Cursor();
        var row = _showNext && _queueRibbon is { } queue && ScreenBounds(queue.Root).Contains(point)
            ? queue.Root : _showAlbums && _albumRibbon is { } albums && ScreenBounds(albums.Root).Contains(point)
            ? albums.Root : null;
        if (row == null) return false;
        row.Turn(delta);
        return true;
    }

    private sealed record AlbumRibbon(List<LocalSong> Catalog, int Theme, RibbonRow Root, Action Refresh);
    private AlbumRibbon? _albumRibbon;
    private sealed record QueueRibbon(List<LocalSong> Catalog, List<string> Queue, int Revision, int Theme, RibbonRow Root, Action Refresh);
    private QueueRibbon? _queueRibbon;

    // Keep outgoing content in the same slot while the other view fades in.
    void RevealMusicPane(FrameworkElement pane, bool visible, bool animate)
    {
        pane.IsHitTestVisible = visible;
        double from = pane.Visibility == Visibility.Visible ? pane.Opacity : 0;
        pane.BeginAnimation(OpacityProperty, null);
        double target = visible ? 1 : 0;
        if (!animate || !Animates || from == target)
        {
            pane.Opacity = target;
            pane.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            return;
        }
        // Keep the live opacity until WPF advances the new clock, including rapid reversals.
        pane.Opacity = from;
        pane.Visibility = Visibility.Visible;
        var fade = new DoubleAnimation(from, target, TimeSpan.FromMilliseconds(visible ? 215 : 125)) {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseOut } };
        fade.Completed += (_, _) => {
            if (pane.IsHitTestVisible != visible) return;
            pane.Opacity = target;
            pane.BeginAnimation(OpacityProperty, null);
            if (!visible) pane.Visibility = Visibility.Collapsed;
        };
        pane.BeginAnimation(OpacityProperty, fade);
    }
    const int AlbumSlots = 7;
    const double AlbumsHeight = 97, NextHeight = 65;
    double DrawerHeight => (_showAlbums ? AlbumsHeight : 0) + (_showNext ? NextHeight : 0);

    void ToggleDrawer(bool albums)
    {
        if (albums) _showAlbums = !_showAlbums;
        else _showNext = !_showNext;
        _localLyrics = false;
        ShowPage(DeckPage.Music, true);
        _localUpdate?.Invoke();
    }

    // The island clips the slide. Holding the inner viewports at their old size keeps
    // the bottom row visible until the queue above it has actually finished folding.
    void SetPageViewport(double height, bool sliding)
    {
        bool hold = sliding && _showAlbums && !_showNext && !_localLyrics && _albumsShown &&
            _localPage == "Playing" && _drawerVisible == true &&
            _drawerArea?.Children[0] is Decorator { Height: > 0 } &&
            IsMusicPage && LocalActive;
        double previous = Math.Max(ContentCanvas.MinHeight, ContentCanvas.Height);
        ExpandedContent.MinHeight = ContentCanvas.MinHeight = hold && previous > height ? previous : 0;
        ExpandedContent.Height = ContentCanvas.Height = height;
    }

    internal static void SetQueueSlot(Decorator slot, bool open, bool animate, Action? closed = null)
    {
        double end = open ? NextHeight : 0;
        double start = double.IsNaN(slot.Height) ? 0 : slot.Height;
        double opacity = start <= 0 ? 0 : slot.Opacity;
        slot.IsHitTestVisible = open;
        void Settle()
        {
            SetImmediate(slot, HeightProperty, end);
            SetImmediate(slot, OpacityProperty, open ? 1d : 0d);
            slot.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            if (!open)
            {
                slot.Child = null;
                closed?.Invoke();
            }
        }
        if (!animate || Math.Abs(start - end) < .1) { Settle(); return; }

        // Do not lay out the final size before the first tick of the new clock.
        SetImmediate(slot, HeightProperty, start);
        SetImmediate(slot, OpacityProperty, opacity);
        slot.Visibility = Visibility.Visible;
        var time = TimeSpan.FromMilliseconds(PanelMotion.Reshape);
        var height = new DoubleAnimation(start, end, time) { EasingFunction = Soft.InOut };
        height.Completed += (_, _) => {
            if (Math.Abs(slot.Height - end) < .1 && Equals(slot.ReadLocalValue(IsHitTestVisibleProperty), open))
                Settle();
        };
        slot.BeginAnimation(HeightProperty, height);
        slot.BeginAnimation(OpacityProperty, new DoubleAnimation(opacity, open ? 1 : 0, time) {
            EasingFunction = new SineEase { EasingMode = open ? EasingMode.EaseIn : EasingMode.EaseOut }
        });
    }

    void MusicDrawers(Grid root, StackPanel actions)
    {
        var albums = Symbol("albumStrip", "Album Carousel", () => ToggleDrawer(true), false, 35, 18);
        var next = Symbol("nextCards", "Queue", () => ToggleDrawer(false), false, 35, 18);
        actions.Children.Add(albums);
        actions.Children.Add(next);
        var area = _drawerArea ??= new StackPanel { ClipToBounds = true, VerticalAlignment = VerticalAlignment.Top };
        if (area.Parent != root)
        {
            area.Children.Add(new Decorator { ClipToBounds = true });
            area.Children.Add(new Decorator());
            TextOptions.SetTextHintingMode(area, TextHintingMode.Animated);
            LP(root, area, 0, 2);
        }
        var upcoming = (Decorator)area.Children[0];
        var carousel = (Decorator)area.Children[1];
        void Sync()
        {
            ((UIElement)next.Content).Opacity = _showNext ? 1 : .55;
            ((UIElement)albums.Content).Opacity = _showAlbums ? 1 : .55;
            bool open = _showNext || _showAlbums;
            if (_drawerVisible != open) RevealMusicPane(area, open, _drawerVisible.HasValue);
            bool slideQueue = _drawerVisible == true && _albumsShown && _showAlbums && Animates;
            _drawerVisible = open;
            if (!open) return;
            bool queueChanged = _queueShown != _showNext;
            _queueShown = _showNext;
            _albumsShown = _showAlbums;
            if (!_showAlbums) carousel.Child = null;
            carousel.Visibility = _showAlbums ? Visibility.Visible : Visibility.Collapsed;
            if (_showNext)
            {
                if (_queueRibbon is not { } queue || queue.Catalog != Library.Songs || queue.Queue != LM.Queue ||
                    queue.Revision != Library.QueueRevision || queue.Theme != Look.Generation)
                    _queueRibbon = queue = NextCards();
                if (upcoming.Child != queue.Root)
                {
                    if (queue.Root.Parent is Decorator old) old.Child = null;
                    upcoming.Child = queue.Root;
                }
                queue.Refresh();
            }
            if (_showAlbums)
            {
                if (_albumRibbon is not { } ribbon || ribbon.Catalog != Library.Songs || ribbon.Theme != Look.Generation)
                    _albumRibbon = ribbon = AlbumStrip();
                if (carousel.Child != ribbon.Root)
                {
                    if (ribbon.Root.Parent is Decorator old) old.Child = null;
                    carousel.Child = ribbon.Root;
                }
                ribbon.Refresh();
            }
            // A changing slot pushes the existing album strip in place. Its
            // scroll transform and its children are never restarted by this motion.
            if (queueChanged || double.IsNaN(upcoming.Height))
                SetQueueSlot(upcoming, _showNext, slideQueue, () => {
                    if (_drawerArea == area && !_showNext && ContentCanvas.MinHeight > 0)
                        ExpandedContent.MinHeight = ContentCanvas.MinHeight = 0;
                });
            if (!_showNext && !upcoming.HasAnimatedProperties) upcoming.Child = null;
        }
        Sync();
        _localUpdate += Sync;
    }

    // One retained, clipped strip. Only materialize the visible interval and a small
    // prefetch margin. A rapid second gesture starts at the current presentation X.
    FrameworkElement SlidingStrip(RibbonRow root, Grid arrows, int column, int count, int slots, int initial,
        string noun, Func<int, FrameworkElement> create, out Action<int> scrollTo,
        Action<int>? remember = null, Action<int>? evict = null)
    {
        var viewport = new Canvas { ClipToBounds = true };
        var offset = new TranslateTransform();
        var track = new Canvas { RenderTransform = offset };
        viewport.Children.Add(track);
        var tiles = new Dictionary<int, Grid>();
        int limit = Math.Max(0, count - slots), start = Math.Clamp(initial, 0, limit), revision = 0;
        Button left = null!, right = null!;
        left = Symbol("back", "Previous " + noun, () => Move(-1), false, 28, 14);
        right = Symbol("forward", "More " + noun, () => Move(1), false, 28, 14);
        LP(arrows, left, column);
        LP(arrows, right, column + 1);
        void Bounds()
        {
            left.IsEnabled = start > 0;
            right.IsEnabled = start < limit;
            ((UIElement)left.Content).Opacity = left.IsEnabled ? 1 : .32;
            ((UIElement)right.Content).Opacity = right.IsEnabled ? 1 : .32;
            remember?.Invoke(start);
        }
        void Populate(double step, double from)
        {
            int first = Math.Max(0, Math.Min(start, (int)Math.Floor(from)) - 2);
            int last = Math.Min(count, Math.Max(start, (int)Math.Ceiling(from)) + slots + 2);
            foreach (var i in tiles.Keys.Where(i => i < first || i >= last).ToArray())
            {
                evict?.Invoke(i);
                track.Children.Remove(tiles[i]);
                tiles.Remove(i);
            }
            for (int i = first; i < last; i++)
            {
                if (!tiles.TryGetValue(i, out var slot))
                {
                    slot = new Grid();
                    LP(slot, create(i));
                    tiles.Add(i, slot);
                    track.Children.Add(slot);
                }
                slot.Width = step;
                slot.Height = viewport.ActualHeight;
                Canvas.SetLeft(slot, i * step);
            }
        }
        void Layout(bool animate)
        {
            int generation = ++revision;
            double step = viewport.ActualWidth / slots;
            if (step <= 0 || viewport.ActualHeight <= 0) return;
            double from = offset.X, to = -start * step;
            offset.BeginAnimation(TranslateTransform.XProperty, null);
            if (!animate || !Animates || Math.Abs(from - to) < .1)
            {
                offset.X = to;
                Populate(step, start);
                return;
            }
            // A remote skip can jump thousands of albums. Bound prefetch to nearby artwork.
            if (Math.Abs(from - to) > step * (slots + 2)) from = to + Math.Sign(from - to) * step;
            // WPF can arrange the reattached strip before the animation's first tick.
            // Keep the presentation position as the base value until the glide finishes.
            offset.X = from;
            Populate(step, -from / step);
            var glide = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(360)) {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.HoldEnd };
            glide.Completed += (_, _) => {
                if (generation != revision) return;
                offset.X = to;
                offset.BeginAnimation(TranslateTransform.XProperty, null);
                Populate(step, start);
            };
            offset.BeginAnimation(TranslateTransform.XProperty, glide);
        }
        void Move(int direction) => ScrollTo(start + direction);
        void ScrollTo(int index)
        {
            int target = Math.Clamp(index, 0, limit);
            if (target == start) return;
            start = target;
            Bounds();
            Layout(true);
        }
        Bounds();
        scrollTo = ScrollTo;
        viewport.SizeChanged += (_, _) => Layout(false);
        root.Advance = Move;
        return viewport;
    }

    QueueRibbon NextCards()
    {
        // Preserve queue slots, including repeated copies of the same recording.
        var indices = LM.Queue.Select((id, index) => (index, id))
            .Where(item => Library.ById.TryGetValue(item.id, out var track) && !track.Offline).ToArray();
        int cursor = LM.Cursor;
        int Current() => Array.FindIndex(indices, item => item.index == cursor);
        int selected = Current();
        var row = new RibbonRow { VerticalAlignment = VerticalAlignment.Top };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(87) });
        row.ColumnDefinitions.Add(new ColumnDefinition());
        row.Height = NextHeight;
        var title = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        title.Children.Add(LB(LT("Queue  ›", 14, LInk, true), "Open full queue", () => LocalGo("Queue"), 82, 24));
        var arrows = LGrid(-1, -1);
        arrows.HorizontalAlignment = HorizontalAlignment.Center;
        title.Children.Add(arrows);
        LP(row, title);
        var visible = new Dictionary<int, Button>();
        var strip = SlidingStrip(row, arrows, 0, indices.Length, 2, selected, "tracks", Card,
            out var scrollTo, evict: i => visible.Remove(i));
        LP(row, strip, 1);
        if (indices.Length == 0) LP(row, LT("No available tracks", 12, LSoft), 1);
        return new QueueRibbon(Library.Songs, LM.Queue, Library.QueueRevision, Look.Generation, row, Refresh);

        void Refresh()
        {
            if (cursor == LM.Cursor) return;
            cursor = LM.Cursor;
            selected = Current();
            foreach (var (i, button) in visible) Paint(button, i);
            if (selected >= 0) scrollTo(selected);
        }
        void Paint(Button button, int i)
        {
            button.Background = i == selected ? SolarInk("#32C6C6D0") : SolarInk("#119A9AA2");
        }
        FrameworkElement Card(int i)
        {
            var (index, id) = indices[i];
            if (!Library.ById.TryGetValue(id, out var song)) return new Grid();
            var card = LGrid(-1, 0);
            card.Margin = new Thickness(5, 0, 9, 0);
            LP(card, LocalThumb(song));
            var details = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            details.Children.Add(LT(song.Title, 12, LInk, true));
            details.Children.Add(LT(LocalCatalog.Time(song.Seconds), 11, LSoft));
            LP(card, details, 1);
            var button = LB(card, $"Play {song.Title} · {song.Artist}", () => {
                if (index < LM.Queue.Count && LM.Queue[index] == song.Id) Library.PlayIndex(index);
                else LocalRefresh();
            }, 0, 48, dimOnPress: false);
            button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            button.Margin = new Thickness(5, 0, 0, 0);
            visible.Add(i, button);
            Paint(button, i);
            return button;
        }
    }

    AlbumRibbon AlbumStrip()
    {
        var albums = Library.Songs.GroupBy(s => s.AlbumKey).Select(g => g.First()).ToList();
        var current = Library.Song?.AlbumKey;
        int active = albums.FindIndex(s => s.AlbumKey == current);
        if (_albumStart < 0 || current != _lastCarouselAlbum) _albumStart = active - AlbumSlots / 2;
        _lastCarouselAlbum = current;
        var root = new RibbonRow { Height = AlbumsHeight, ClipToBounds = true };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(29) });
        root.RowDefinitions.Add(new RowDefinition());
        var header = LGrid(-1, 0, -1, -1, -1);
        LP(header, LB(LT("Local Music  ›", 14, LInk, true), "Open library", () => LocalGo("Library"), 104, 27));
        LP(header, LB(LT("Albums", 12, LSoft), "All albums", () => Browse("Albums"), 63, 26), 2);
        LP(root, header);
        var visible = new Dictionary<int, SolarBorder>();
        var badge = new SolarBorder { Background = SolarInk("#D5101014"), CornerRadius = new(5.5),
            Width = 19, Height = 19, Margin = new(3), VerticalAlignment = VerticalAlignment.Bottom,
            HorizontalAlignment = HorizontalAlignment.Right, Child = LiveBars(11, 11, Brushes.White, barWidth: 1.8) };
        Action<int> scrollTo = null!;
        LP(root, SlidingStrip(root, header, 3, albums.Count, AlbumSlots, _albumStart, "albums", Tile,
            out scrollTo, i => _albumStart = i, Evict), 0, 1);
        return new AlbumRibbon(Library.Songs, Look.Generation, root, Refresh);

        void Evict(int i)
        {
            if (visible.Remove(i, out var border) && border.Child is Grid tile && badge.Parent == tile) tile.Children.Remove(badge);
        }
        void Refresh()
        {
            badge.Visibility = Library.Playing ? Visibility.Visible : Visibility.Collapsed;
            string? album = Library.Song?.AlbumKey;
            if (album == current) return;
            if (visible.TryGetValue(active, out var old)) old.BorderBrush = Brushes.Transparent;
            if (badge.Parent is Grid previous) previous.Children.Remove(badge);
            current = _lastCarouselAlbum = album;
            active = albums.FindIndex(s => s.AlbumKey == current);
            if (active < 0) return;
            if (visible.TryGetValue(active, out var selected))
            {
                selected.BorderBrush = LInk;
                LP((Grid)selected.Child, badge);
            }
            scrollTo(active - AlbumSlots / 2);
        }
        FrameworkElement Tile(int i)
        {
            var song = albums[i];
            var tile = new Grid();
            var art = LocalThumb(song, size: 54, corner: 13);
            art.Margin = new Thickness(0);
            LP(tile, art);
            if (i == active) LP(tile, badge);
            var border = new SolarBorder { CornerRadius = new(16.5), BorderThickness = new(1.5),
                BorderBrush = i == active ? LInk : Brushes.Transparent, Padding = new(4), Child = tile };
            visible.Add(i, border);
            var button = LB(border, song.Album + " · " + song.AlbumArtist, () => {
                if (i == active) scrollTo(i - AlbumSlots / 2);
                Library.PlayAlbum(song.AlbumKey);
            }, 65, 65, dimOnPress: false);
            button.IsEnabled = !song.Offline;
            return button;
        }
    }
}
