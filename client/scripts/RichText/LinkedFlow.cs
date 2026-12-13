using System.Collections.Generic;
using Godot;
using IRGuild.Client.Widgets;

namespace IRGuild.Client;

/// <summary>
/// The build folio's inputs → works → outputs diagram with each good and the works hoverable (good card, works card)
/// and clickable. Same drawing as <see cref="FlowDiagram"/>; hit-testing mirrors its layout (mock units).
/// </summary>
public partial class LinkedFlow : FlowDiagram
{
    private readonly IReadOnlyList<FlowToken> _ins, _outs;
    private readonly string _works;

    public LinkedFlow(IReadOnlyList<FlowToken> inputs, string building, string name, IReadOnlyList<FlowToken> outputs) : base(inputs, building, name, outputs)
    {
        _ins = inputs; _outs = outputs; _works = building;
        MouseFilter = MouseFilterEnum.Pass;
    }

    public override string _GetTooltip(Vector2 at)
    {
        const float tok = 84, arrow = 44, mill = 104;
        float x = at.X / Kit.U, w = Size.X;   // Size is already in mock units (MockControl)
        float total = _ins.Count * tok + arrow + mill + arrow + _outs.Count * tok;
        float x0 = (w - total) / 2;
        if (x < x0) return "";
        int i = (int)((x - x0) / tok);
        if (i < _ins.Count) return "@good:" + _ins[i].Good;
        float works = x0 + _ins.Count * tok + arrow;
        if (x >= works && x < works + mill) return "@arts:" + _works;
        float outs = works + mill + arrow;
        int j = (int)((x - outs) / tok);
        return x >= outs && j < _outs.Count ? "@good:" + _outs[j].Good : "";
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion) MouseDefaultCursorShape = _GetTooltip(GetLocalMousePosition()) != "" ? CursorShape.PointingHand : CursorShape.Arrow;
    }
}
