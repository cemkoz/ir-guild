using System;
using System.Collections.Generic;
using Godot;
using IRGuild.Client.Widgets;

namespace IRGuild.Client;

/// <summary>
/// Nested, lockable tooltips (Paradox style). Hover a link or any control with a tooltip: a card appears after
/// <see cref="ShowDelay"/>. Keep hovering for <see cref="LockDelay"/> and it locks (a gilt rule fills along its foot,
/// then the border turns solid ink and a pin appears): the cursor can then move into it, and links inside open
/// further cards, recursively. An unlocked card closes when the cursor leaves its source; a locked one when the
/// cursor has been outside it and all its children for <see cref="Grace"/>. Middle-click locks at once;
/// Esc or a click elsewhere closes all.
///
/// Every control's ordinary TooltipText is shown this way too (as auto-linked rich text), so the whole UI gets
/// styled, lockable tooltips without per-screen changes; Godot's own tooltip is switched off in project.godot.
/// Card look: graphics spec 2026-12-13 (PaperLight fill, double rule, title in the link's kind ink, gilt lock rule).
/// </summary>
public partial class Tips : CanvasLayer
{
    public const double ShowDelay = 0.25, LockDelay = 1.1, Grace = 0.35;
    public const float MaxWidth = 420;

    private static Tips? _instance;

    /// <summary>Builds a card's body for a link key ("good:cotton_yarn"); set by Main. Returns (title, body).</summary>
    public static Func<string, (string title, Control body)?>? Content;
    /// <summary>Follows a link key on click (Compendium, trends page…); set by Main.</summary>
    public static Action<string>? FollowLink;

    private sealed class Tip
    {
        public required string Key;
        public required Control Source;
        public required PanelContainer Panel;
        public required Control Holder;
        public required ColorRect LockBar;
        public required Control Pin;
        public bool SourceHover = true, Locked;
        public double Age, Outside;
    }

    private readonly List<Tip> _stack = new();
    private (string key, Control source, int depth, Func<(string, Control)?> build, double t)? _pending;
    private Control _root = null!;
    private Theme? _theme;
    private Control? _nativeSource;
    private string? _nativeText;

    public static Tips? Instance => _instance;

    /// <summary>Adds the tooltip layer to the scene tree once (called from Main._Ready via the RichText partial).</summary>
    public static void Install(Node host)
    {
        if (_instance != null && IsInstanceValid(_instance)) return;
        _instance = new Tips { Layer = 120 };
        _instance._theme = (host as Control)?.Theme;
        host.GetTree().Root.CallDeferred(Node.MethodName.AddChild, _instance);
    }

    public override void _Ready()
    {
        _root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Theme = _theme };   // the client's fonts and colours
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);
    }

    public override void _ExitTree() { if (_instance == this) _instance = null; }

    // ---- Sources ----

    internal static void HoverLink(RichLabel l, string key) => _instance?.Request(key, l, l.Depth, () => Build(key));
    internal static void LeaveLink(RichLabel l, string key) => _instance?.Release(key, l);

    public static void Follow(string key)
    {
        _instance?.CloseFrom(0);
        FollowLink?.Invoke(key);
    }

    /// <summary>Gives a control a rich tooltip (markup, links allowed) in place of TooltipText.</summary>
    public static void Attach(Control c, string markup) => Attach(c, () => (null, Body(markup, DepthOf(c) + 1)));

    /// <summary>Gives a control a tooltip built on demand: optional title and a body.</summary>
    public static void Attach(Control c, Func<(string? title, Control body)> build)
    {
        c.TooltipText = "";
        if (c.MouseFilter == Control.MouseFilterEnum.Ignore) c.MouseFilter = Control.MouseFilterEnum.Pass;
        string key = "ctl:" + c.GetInstanceId();
        c.MouseEntered += () => _instance?.Request(key, c, DepthOf(c), () => { var (t, b) = build(); return (t ?? "", b); });
        c.MouseExited += () => _instance?.Release(key, c);
    }

    private static (string, Control)? Build(string key) => Content?.Invoke(key);

    /// <summary>A body of rich text for a card at <paramref name="depth"/> (links in it open the next card).</summary>
    public static RichLabel Body(string markup, int depth, int size = 15)
    {
        var l = Rich.Label(markup, size);
        l.Depth = depth;
        l.CustomMinimumSize = new Vector2(Ui.Scale(260), 0);
        return l;
    }

    /// <summary>The tooltip level a control sits in: 0 in the main UI, n+1 inside the n-th card.</summary>
    public static int DepthOf(Control c)
    {
        if (_instance == null) return 0;
        for (int i = _instance._stack.Count - 1; i >= 0; i--)
            if (_instance._stack[i].Panel.IsAncestorOf(c)) return i + 1;
        return 0;
    }

    // ---- Stack ----

    private void Request(string key, Control source, int depth, Func<(string, Control)?> build)
    {
        if (depth > _stack.Count) return;   // source is in a card that is already closing
        if (depth < _stack.Count && _stack[depth].Key == key && _stack[depth].Source == source)
        {
            _stack[depth].SourceHover = true;
            return;
        }
        // A new source at this level: cards at this level and above that aren't locked go now.
        if (depth < _stack.Count && !_stack[depth].Locked) CloseFrom(depth);
        _pending = (key, source, depth, build, 0);
    }

    private void Release(string key, Control source)
    {
        if (_pending is { } p && p.key == key && p.source == source) _pending = null;
        foreach (var t in _stack) if (t.Key == key && t.Source == source) t.SourceHover = false;
    }

    private void CloseFrom(int depth)
    {
        for (int i = _stack.Count - 1; i >= depth; i--)
        {
            _stack[i].Holder.QueueFree();
            _stack.RemoveAt(i);
        }
        if (_pending is { } p && p.depth >= depth) _pending = null;
    }

    public static void CloseAll() => _instance?.CloseFrom(0);

    private bool _pinned;

    /// <summary>Headless check (--tip a,b,c): opens a chain of locked cards at <paramref name="at"/>, stepping down-right.</summary>
    public static void DebugChain(IEnumerable<string> keys, Vector2 at)
    {
        if (_instance == null) return;
        _instance._pinned = true;
        foreach (var k in keys)
        {
            if (Build(k) is not { } c) continue;
            _instance.Open(k, _instance._root, c.Item1, c.Item2, at);
            LockTip(_instance._stack[^1]);
            at += new Vector2(Ui.Scale(150), Ui.Scale(90));
        }
    }

    /// <summary>Headless check (--mouse x,y[;x,y…]): the cursor visits each point in turn, 2 s apart.</summary>
    public static List<Vector2>? DebugMouse;
    private double _debugT;

    public override void _Process(double dt)
    {
        if (DebugMouse is { Count: > 0 } dm)
        {
            _debugT += dt;
            var at = dm[Math.Min(dm.Count - 1, (int)(_debugT / 2.0))];
            // Warp the real cursor (a parsed event alone doesn't count as the mouse being in the window), then a
            // small jiggle so motion events keep coming.
            Input.WarpMouse(at + new Vector2((int)(_debugT * 10) % 2, 0));
        }
        PollNative();
        var mouse = _root.GetGlobalMousePosition();

        if (_pending is { } p)
        {
            p.t += dt;
            _pending = p;
            if (p.t >= ShowDelay && IsInstanceValid(p.source) && p.source.IsVisibleInTree())
            {
                _pending = null;
                if (p.depth < _stack.Count) CloseFrom(p.depth);
                if (p.depth == _stack.Count && p.build() is { } content) Open(p.key, p.source, content.Item1, content.Item2, mouse);
            }
        }

        // Lock: a card locks once its source has been hovered for LockDelay.
        foreach (var t in _stack)
        {
            if (t.Locked) continue;
            if (!t.SourceHover) continue;
            t.Age += dt;
            float f = (float)Math.Clamp(t.Age / LockDelay, 0, 1);
            t.LockBar.Size = new Vector2((t.Panel.Size.X - 2) * f, 2);
            if (t.Age >= LockDelay) LockTip(t);
        }

        if (_pinned) return;
        // Survival, from the top: a card stays while its source is hovered, or (locked) while the cursor is in it or
        // in a card above it.
        bool above = false;
        for (int i = _stack.Count - 1; i >= 0; i--)
        {
            var t = _stack[i];
            if (!IsInstanceValid(t.Source) || !t.Source.IsVisibleInTree()) t.SourceHover = false;
            bool inside = t.Locked && t.Panel.GetGlobalRect().Grow(2).HasPoint(mouse);
            bool alive = t.SourceHover || (t.Locked && (inside || above));
            if (alive) { t.Outside = 0; above = true; continue; }
            if (t.Locked && (t.Outside += dt) < Grace) { above = true; continue; }
            CloseFrom(i);
            above = false;
        }
    }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && _nativeText is { } nk && nk.StartsWith('@')
            && _nativeSource != null && IsInstanceValid(_nativeSource) && _nativeSource.GetGlobalRect().HasPoint(_root.GetGlobalMousePosition()))
        {
            Follow(nk[1..]);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_stack.Count == 0) return;
        if (e is InputEventKey { Pressed: true, Keycode: Key.Escape }) { CloseFrom(0); GetViewport().SetInputAsHandled(); return; }
        // Middle-click locks the newest card at once.
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Middle })
        {
            var top = _stack[^1];
            if (!top.Locked) { LockTip(top); GetViewport().SetInputAsHandled(); }
            return;
        }
        // A click outside every locked card closes them.
        if (e is InputEventMouseButton { Pressed: true } mb)
        {
            var at = _root.GetGlobalMousePosition();
            bool inAny = false;
            foreach (var t in _stack) if (t.Panel.GetGlobalRect().HasPoint(at)) inAny = true;
            if (!inAny) CloseFrom(0);
        }
    }

    /// <summary>Ordinary TooltipText (and _GetTooltip) on any control, shown as a rich card.</summary>
    private void PollNative()
    {
        var h = GetViewport().GuiGetHoveredControl();
        string? text = null;
        if (h != null && h is not RichLabel)
        {
            text = h.GetTooltip(h.GetLocalMousePosition());
            if (string.IsNullOrEmpty(text)) text = null;
        }
        if (h == _nativeSource && text == _nativeText) return;
        if (_nativeSource != null && IsInstanceValid(_nativeSource)) Release(_nativeText is { } nt && (nt.StartsWith('@') || nt.StartsWith('~')) ? nt[1..] : "native", _nativeSource);
        _nativeSource = text == null ? null : h;
        _nativeText = text;
        if (h != null && text != null)
        {
            var src = h;
            int depth = DepthOf(src);
            // "@good:cotton_yarn" as a control's tooltip shows that link's card and a click follows it;
            // "~good:cotton_yarn" shows the card only (the control's own click stays, e.g. a folio row).
            if (text.StartsWith('@') || text.StartsWith('~')) { string key = text[1..]; Request(key, src, depth, () => Build(key)); }
            else Request("native", src, depth, () => ("", Body(Rich.Auto(text), depth + 1)));
        }
    }

    private void Open(string key, Control source, string title, Control body, Vector2 mouse)
    {
        int depth = _stack.Count;
        // holder (positioned) > panel (card) + lock rule + pin, so the PanelContainer doesn't stretch the decorations.
        var holder = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        var panel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", CardBox(false));
        panel.Draw += () =>
        {
            // The cartouche double rule: a PaperEdge rule 4px inside the ink border.
            var r = new Rect2(Vector2.Zero, panel.Size).Grow(-5);
            panel.DrawRect(r, Palette.PaperEdge, false, 1);
        };
        var col = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 6);
        panel.AddChild(col);
        var kindInk = key is "native" || key.StartsWith("ctl:", StringComparison.Ordinal) ? UiTheme.Ink : Rich.Ink(Rich.KindOf(key));
        if (title != "")
        {
            var head = new Label { Text = title, MouseFilter = Control.MouseFilterEnum.Ignore };
            head.AddThemeFontOverride("font", Kit.Bold);
            head.AddThemeFontSizeOverride("font_size", Ui.Scale(18));
            head.AddThemeColorOverride("font_color", kindInk);
            col.AddChild(head);
            col.AddChild(new ColorRect { Color = Palette.PaperEdge, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });
        }
        if (body is RichLabel rl) rl.Depth = depth + 1;
        foreach (var r in FindRich(body)) r.Depth = depth + 1;
        col.AddChild(body);
        var lockBar = new ColorRect { Color = Palette.Gilt, MouseFilter = Control.MouseFilterEnum.Ignore, Size = new Vector2(0, 2) };
        var pin = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false, Size = new Vector2(10, 10) };
        pin.Draw += () => pin.DrawCircle(new Vector2(5, 5), 3.5f, Palette.Gilt);
        holder.AddChild(panel);
        holder.AddChild(lockBar);
        holder.AddChild(pin);
        _root.AddChild(holder);
        SetInputOff(panel);
        var tip = new Tip { Key = key, Source = source, Panel = panel, Holder = holder, LockBar = lockBar, Pin = pin };
        _stack.Add(tip);
        holder.Modulate = new Color(1, 1, 1, 0);   // shown once placed (its size is known a frame later)
        Callable.From(() => Place(tip, mouse)).CallDeferred();
        panel.Resized += () => Decorate(tip);
    }

    private static IEnumerable<RichLabel> FindRich(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            if (c is RichLabel r) yield return r;
            foreach (var x in FindRich(c)) yield return x;
        }
    }

    private void Place(Tip t, Vector2 mouse)
    {
        if (!IsInstanceValid(t.Panel)) return;
        float max = Ui.Scale((int)MaxWidth);
        t.Panel.ResetSize();
        if (t.Panel.Size.X > max) { t.Panel.Size = new Vector2(max, 0); t.Panel.ResetSize(); }
        var view = _root.GetViewportRect().Size;
        var size = t.Panel.Size;
        var at = mouse + new Vector2(18, 22);
        if (at.X + size.X > view.X - 4) at.X = Math.Max(4, mouse.X - size.X - 12);
        if (at.Y + size.Y > view.Y - 4) at.Y = Math.Max(4, view.Y - size.Y - 4);
        t.Holder.Position = at;
        t.Holder.Modulate = Colors.White;
        Decorate(t);
    }

    private static void Decorate(Tip t)
    {
        if (!IsInstanceValid(t.Panel)) return;
        var s = t.Panel.Size;
        t.LockBar.Position = new Vector2(1, s.Y - 3);
        t.Pin.Position = new Vector2(s.X - 16, 6);
    }

    private static void LockTip(Tip t)
    {
        t.Locked = true;
        t.LockBar.Visible = false;
        t.Pin.Visible = true;
        t.Pin.QueueRedraw();
        t.Panel.AddThemeStyleboxOverride("panel", CardBox(true));
        t.Panel.MouseFilter = Control.MouseFilterEnum.Stop;
        SetInputOn(t.Panel);
    }

    /// <summary>Until a card locks, nothing in it takes the mouse (or it would steal the hover from its source).</summary>
    private static void SetInputOff(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            if (c is Control ctl)
            {
                if (ctl.MouseFilter != Control.MouseFilterEnum.Ignore) ctl.SetMeta("tip_mf", (int)ctl.MouseFilter);
                ctl.MouseFilter = Control.MouseFilterEnum.Ignore;
            }
            SetInputOff(c);
        }
        if (n is Control self && self.MouseFilter != Control.MouseFilterEnum.Ignore) { self.SetMeta("tip_mf", (int)self.MouseFilter); self.MouseFilter = Control.MouseFilterEnum.Ignore; }
    }

    private static void SetInputOn(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            if (c is Control ctl && ctl.HasMeta("tip_mf")) ctl.MouseFilter = (Control.MouseFilterEnum)(int)ctl.GetMeta("tip_mf");
            SetInputOn(c);
        }
    }

    /// <summary>PaperLight card, Ink rule with a PaperEdge inner rule (the cartouche double rule); locked = 2px Ink.</summary>
    private static StyleBoxFlat CardBox(bool locked)
    {
        var sb = new StyleBoxFlat
        {
            BgColor = Palette.PaperLight, BorderColor = Palette.Ink,
            ShadowColor = new Color(Palette.Ink, 0.18f), ShadowSize = 6, ShadowOffset = new Vector2(2, 3),
            ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 12, ContentMarginBottom = 12,
            ExpandMarginLeft = 0,
        };
        sb.SetBorderWidthAll(locked ? 2 : 1);
        sb.SetCornerRadiusAll(0);
        return sb;
    }
}
