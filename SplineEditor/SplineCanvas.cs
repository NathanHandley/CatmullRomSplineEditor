using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace SplineEditor;

public class SplineCanvas : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<PointF> Nodes { get; } = new();

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<int> NodeDelays { get; } = new();

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public CoordinateSystem CoordSystem { get; set; } = new();

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image? BackgroundImage2 { get; set; }

    // Background image placement (raw values and scale; actual world coords = raw / scale)
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float BgRawX1 { get; set; } = 0f;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float BgRawY1 { get; set; } = 0f;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float BgRawX2 { get; set; } = 10f;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float BgRawY2 { get; set; } = 10f;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float BgScale { get; set; } = 0.29f;

    public float BgWorldX1 => BgScale == 0 ? 0 : BgRawX1 / BgScale;
    public float BgWorldY1 => BgScale == 0 ? 0 : BgRawY1 / BgScale;
    public float BgWorldX2 => BgScale == 0 ? 0 : BgRawX2 / BgScale;
    public float BgWorldY2 => BgScale == 0 ? 0 : BgRawY2 / BgScale;

    // Background opacity: 0 = fully transparent, 255 = fully opaque
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int BgOpacity { get; set; } = 128;

    public int? SelectedNodeIndex { get; private set; }
    public event EventHandler<PointF>? MouseWorldPositionChanged;
    public event EventHandler? NodesChanged;

    private int? _dragIndex;
    private const float NodeRadius = 6f;
    private const float HitRadius = 10f;

    // Middle-mouse panning state
    private bool _isPanning;
    private Point _panStartMouse;
    private PointF _panStartOrigin;

    // Zoom factor per wheel tick
    private const float ZoomFactor = 1.15f;

    public SplineCanvas()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    public void ClearNodes()
    {
        Nodes.Clear();
        NodeDelays.Clear();
        SelectedNodeIndex = null;
        _dragIndex = null;
        NodesChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    public void RemoveSelectedNode()
    {
        if (SelectedNodeIndex is int idx && idx >= 0 && idx < Nodes.Count)
        {
            Nodes.RemoveAt(idx);
            NodeDelays.RemoveAt(idx);
            SelectedNodeIndex = null;
            NodesChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    /// Returns the squared distance from point p to the line segment a–b.
    private static float PointToSegmentDistSq(PointF p, PointF a, PointF b)
    {
        float abx = b.X - a.X, aby = b.Y - a.Y;
        float apx = p.X - a.X, apy = p.Y - a.Y;
        float lenSq = abx * abx + aby * aby;
        float t = lenSq == 0 ? 0 : Math.Clamp((apx * abx + apy * aby) / lenSq, 0f, 1f);
        float cx = a.X + t * abx - p.X;
        float cy = a.Y + t * aby - p.Y;
        return cx * cx + cy * cy;
    }

    private int? HitTestNode(PointF screenPt)
    {
        for (int i = Nodes.Count - 1; i >= 0; i--)
        {
            PointF sp = CoordSystem.WorldToScreen(Nodes[i], Width, Height);
            float dx = sp.X - screenPt.X;
            float dy = sp.Y - screenPt.Y;
            if (dx * dx + dy * dy <= HitRadius * HitRadius)
                return i;
        }
        return null;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        var screenPt = new PointF(e.X, e.Y);
        int? hit = HitTestNode(screenPt);

        if (e.Button == MouseButtons.Middle)
        {
            _isPanning = true;
            _panStartMouse = e.Location;
            _panStartOrigin = CoordSystem.Origin;
            Cursor = Cursors.SizeAll;
            return;
        }

        if (e.Button == MouseButtons.Left)
        {
            if (hit.HasValue)
            {
                SelectedNodeIndex = hit.Value;
                _dragIndex = hit.Value;
            }
            else
            {
                PointF world = CoordSystem.ScreenToWorld(screenPt, Width, Height);

                bool shiftHeld = (ModifierKeys & Keys.Shift) != 0;
                if (shiftHeld && Nodes.Count >= 2)
                {
                    // Insert between the two nodes of the nearest segment
                    int bestSeg = 0;
                    float bestDist = float.MaxValue;
                    for (int i = 0; i < Nodes.Count - 1; i++)
                    {
                        float d = PointToSegmentDistSq(world, Nodes[i], Nodes[i + 1]);
                        if (d < bestDist) { bestDist = d; bestSeg = i; }
                    }
                    int insertIdx = bestSeg + 1;
                    Nodes.Insert(insertIdx, world);
                    NodeDelays.Insert(insertIdx, 0);
                    SelectedNodeIndex = insertIdx;
                }
                else
                {
                    Nodes.Add(world);
                    NodeDelays.Add(0);
                    SelectedNodeIndex = Nodes.Count - 1;
                }

                _dragIndex = SelectedNodeIndex;
                NodesChanged?.Invoke(this, EventArgs.Empty);
            }
            Invalidate();
        }
        else if (e.Button == MouseButtons.Right && hit.HasValue)
        {
            Nodes.RemoveAt(hit.Value);
            NodeDelays.RemoveAt(hit.Value);
            SelectedNodeIndex = null;
            _dragIndex = null;
            NodesChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var screenPt = new PointF(e.X, e.Y);
        PointF world = CoordSystem.ScreenToWorld(screenPt, Width, Height);
        MouseWorldPositionChanged?.Invoke(this, world);

        if (_isPanning && e.Button == MouseButtons.Middle)
        {
            float dx = e.X - _panStartMouse.X;
            float dy = e.Y - _panStartMouse.Y;

            // Y+ is left, so dragging right decreases origin; X+ is up, so dragging down decreases origin.
            float ox = _panStartOrigin.X - dx;
            float oy = _panStartOrigin.Y - dy;

            CoordSystem.Origin = new PointF(ox, oy);
            Invalidate();
            return;
        }

        if (_dragIndex is int idx && e.Button == MouseButtons.Left)
        {
            Nodes[idx] = world;
            NodesChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Middle && _isPanning)
        {
            _isPanning = false;
            Cursor = Cursors.Default;
        }
        if (e.Button == MouseButtons.Left)
            _dragIndex = null;
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button != MouseButtons.Left) return;

        var screenPt = new PointF(e.X, e.Y);
        int? hit = HitTestNode(screenPt);
        if (!hit.HasValue) return;

        int idx = hit.Value;
        SelectedNodeIndex = idx;

        using var dlg = new NodeEditDialog(idx, Nodes[idx], NodeDelays[idx]);
        if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Nodes[idx] = new PointF(dlg.WorldX, dlg.WorldY);
            NodeDelays[idx] = dlg.Delay;
            NodesChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);

        // World position under the mouse before zoom
        var screenPt = new PointF(e.X, e.Y);
        PointF worldBefore = CoordSystem.ScreenToWorld(screenPt, Width, Height);

        // Apply zoom
        float factor = e.Delta > 0 ? ZoomFactor : 1f / ZoomFactor;
        CoordSystem.PixelsPerUnitX = Math.Clamp(CoordSystem.PixelsPerUnitX * factor, 0.001f, 1000f);
        CoordSystem.PixelsPerUnitY = Math.Clamp(CoordSystem.PixelsPerUnitY * factor, 0.001f, 1000f);

        // After zoom, the same world point would map to a different screen position.
        // Adjust origin so worldBefore still maps to the same screen pixel.
        PointF screenAfter = CoordSystem.WorldToScreen(worldBefore, Width, Height);
        float dsx = screenPt.X - screenAfter.X;
        float dsy = screenPt.Y - screenAfter.Y;

        float ox = CoordSystem.Origin.X - dsx;
        float oy = CoordSystem.Origin.Y - dsy;
        CoordSystem.Origin = new PointF(ox, oy);

        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);

        DrawBackgroundImage(g);
        DrawGrid(g);
        DrawAxes(g);
        DrawSpline(g);
        DrawNodes(g);
    }

    private void DrawBackgroundImage(Graphics g)
    {
        if (BackgroundImage2 == null) return;

        PointF s1 = CoordSystem.WorldToScreen(new PointF(BgWorldX1, BgWorldY1), Width, Height);
        PointF s2 = CoordSystem.WorldToScreen(new PointF(BgWorldX2, BgWorldY2), Width, Height);

        float left = Math.Min(s1.X, s2.X);
        float top = Math.Min(s1.Y, s2.Y);
        float w = Math.Abs(s2.X - s1.X);
        float h = Math.Abs(s2.Y - s1.Y);
        if (w < 1 || h < 1) return;

        var destRect = new RectangleF(left, top, w, h);

        int alpha = Math.Clamp(BgOpacity, 0, 255);
        if (alpha == 255)
        {
            g.DrawImage(BackgroundImage2, destRect);
        }
        else
        {
            var cm = new ColorMatrix { Matrix33 = alpha / 255f };
            using var attrs = new ImageAttributes();
            attrs.SetColorMatrix(cm);
            var dest = new Rectangle((int)left, (int)top, (int)w, (int)h);
            g.DrawImage(BackgroundImage2, dest,
                0, 0, BackgroundImage2.Width, BackgroundImage2.Height,
                GraphicsUnit.Pixel, attrs);
        }
    }

    /// <summary>
    /// Compute a nice grid step using a 1-2-5 sequence so that grid lines stay
    /// roughly 50-150 pixels apart, similar to GIMP / Photoshop behaviour.
    /// </summary>
    private static float NiceStep(float pixelsPerUnit)
    {
        // Target: one grid line every ~80 screen pixels.
        float rawStep = 80f / pixelsPerUnit;

        // Find the power-of-10 just below rawStep.
        double mag = Math.Pow(10, Math.Floor(Math.Log10(rawStep)));

        float ratio = (float)(rawStep / mag);

        // Snap to the nearest 1-2-5 multiple.
        if (ratio < 1.5f) return (float)(1.0 * mag);
        if (ratio < 3.5f) return (float)(2.0 * mag);
        if (ratio < 7.5f) return (float)(5.0 * mag);
        return (float)(10.0 * mag);
    }

    private void GetVisibleWorldBounds(out float minX, out float maxX, out float minY, out float maxY)
    {
        PointF topLeft = CoordSystem.ScreenToWorld(new PointF(0, 0), Width, Height);
        PointF botRight = CoordSystem.ScreenToWorld(new PointF(Width, Height), Width, Height);
        minX = Math.Min(topLeft.X, botRight.X);
        maxX = Math.Max(topLeft.X, botRight.X);
        minY = Math.Min(topLeft.Y, botRight.Y);
        maxY = Math.Max(topLeft.Y, botRight.Y);
    }

    private void DrawGrid(Graphics g)
    {
        GetVisibleWorldBounds(out float minX, out float maxX, out float minY, out float maxY);

        // X is vertical (screen Y), Y is horizontal (screen X)
        float stepX = NiceStep(CoordSystem.PixelsPerUnitX);
        float stepY = NiceStep(CoordSystem.PixelsPerUnitY);

        using var pen = new Pen(Color.FromArgb(40, Color.Gray), 1f);

        float startX = (float)Math.Floor(minX / stepX) * stepX;
        for (float wx = startX; wx <= maxX; wx += stepX)
        {
            PointF sa = CoordSystem.WorldToScreen(new PointF(wx, minY), Width, Height);
            PointF sb = CoordSystem.WorldToScreen(new PointF(wx, maxY), Width, Height);
            g.DrawLine(pen, sa, sb);
        }

        float startY = (float)Math.Floor(minY / stepY) * stepY;
        for (float wy = startY; wy <= maxY; wy += stepY)
        {
            PointF sa = CoordSystem.WorldToScreen(new PointF(minX, wy), Width, Height);
            PointF sb = CoordSystem.WorldToScreen(new PointF(maxX, wy), Width, Height);
            g.DrawLine(pen, sa, sb);
        }
    }

    private void DrawAxes(Graphics g)
    {
        using var pen = new Pen(Color.FromArgb(120, Color.Black), 1.5f);
        using var font = new Font("Segoe UI", 8f);
        using var brush = new SolidBrush(Color.FromArgb(150, Color.Black));

        GetVisibleWorldBounds(out float minX, out float maxX, out float minY, out float maxY);

        // Axes
        PointF xLeft = CoordSystem.WorldToScreen(new PointF(minX, 0), Width, Height);
        PointF xRight = CoordSystem.WorldToScreen(new PointF(maxX, 0), Width, Height);
        g.DrawLine(pen, xLeft, xRight);

        PointF yTop = CoordSystem.WorldToScreen(new PointF(0, minY), Width, Height);
        PointF yBot = CoordSystem.WorldToScreen(new PointF(0, maxY), Width, Height);
        g.DrawLine(pen, yTop, yBot);

        // Tick labels use the same adaptive step as the grid.
        float stepX = NiceStep(CoordSystem.PixelsPerUnitX);
        float stepY = NiceStep(CoordSystem.PixelsPerUnitY);

        // Format string: show enough decimals to distinguish ticks.
        string fmtX = FormatForStep(stepX);
        string fmtY = FormatForStep(stepY);

        float startX = (float)Math.Floor(minX / stepX) * stepX;
        for (float wx = startX; wx <= maxX; wx += stepX)
        {
            if (Math.Abs(wx) < stepX * 0.01f) continue;
            PointF sp = CoordSystem.WorldToScreen(new PointF(wx, 0), Width, Height);
            g.DrawString(wx.ToString(fmtX), font, brush, sp.X - 8, sp.Y + 2);
        }

        float startY = (float)Math.Floor(minY / stepY) * stepY;
        for (float wy = startY; wy <= maxY; wy += stepY)
        {
            if (Math.Abs(wy) < stepY * 0.01f) continue;
            PointF sp = CoordSystem.WorldToScreen(new PointF(0, wy), Width, Height);
            g.DrawString(wy.ToString(fmtY), font, brush, sp.X + 4, sp.Y - 6);
        }
    }

    private static string FormatForStep(float step)
    {
        if (step >= 1f) return "G6";
        int decimals = (int)Math.Ceiling(-Math.Log10(step));
        return $"F{decimals}";
    }

    private void DrawSpline(Graphics g)
    {
        if (Nodes.Count < 2) return;

        var worldPts = CatmullRom.GenerateCurvePoints(Nodes);
        if (worldPts.Count < 2) return;

        var screenPts = new PointF[worldPts.Count];
        for (int i = 0; i < worldPts.Count; i++)
            screenPts[i] = CoordSystem.WorldToScreen(worldPts[i], Width, Height);

        using var pen = new Pen(Color.DodgerBlue, 2.5f);
        g.DrawLines(pen, screenPts);
    }

    private void DrawNodes(Graphics g)
    {
        for (int i = 0; i < Nodes.Count; i++)
        {
            PointF sp = CoordSystem.WorldToScreen(Nodes[i], Width, Height);
            bool selected = (i == SelectedNodeIndex);

            float r = selected ? NodeRadius + 2 : NodeRadius;
            var rect = new RectangleF(sp.X - r, sp.Y - r, r * 2, r * 2);

            bool hasDelay = NodeDelays[i] > 0;
            Color fillColor = selected ? Color.OrangeRed : (hasDelay ? Color.MediumPurple : Color.White);
            Color outlineColor = selected ? Color.DarkRed : (hasDelay ? Color.Purple : Color.DodgerBlue);
            using var fill = new SolidBrush(fillColor);
            using var outline = new Pen(outlineColor, 2f);
            g.FillEllipse(fill, rect);
            g.DrawEllipse(outline, rect);

            // Node index label
            using var font = new Font("Segoe UI", 7f, FontStyle.Bold);
            using var textBrush = new SolidBrush(Color.Black);
            g.DrawString(i.ToString(), font, textBrush, sp.X + r + 2, sp.Y - r);
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }
}
