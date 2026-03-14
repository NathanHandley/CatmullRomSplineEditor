using System;
using System.Drawing;

namespace SplineEditor;

public class CoordinateSystem
{
    public PointF Origin { get; set; } = new(0, 0);
    public float PixelsPerUnitX { get; set; } = 50f;
    public float PixelsPerUnitY { get; set; } = 50f;

    // Fixed layout: X+ up (vertical), Y+ left (horizontal)

    public PointF WorldToScreen(PointF world, int canvasWidth, int canvasHeight)
    {
        // World Y drives horizontal (positive left)
        float sx = canvasWidth - Origin.X - world.Y * PixelsPerUnitY;
        // World X drives vertical (positive up)
        float sy = canvasHeight - Origin.Y - world.X * PixelsPerUnitX;

        return new PointF(sx, sy);
    }

    public PointF ScreenToWorld(PointF screen, int canvasWidth, int canvasHeight)
    {
        float wy = (canvasWidth - Origin.X - screen.X) / PixelsPerUnitY;
        float wx = (canvasHeight - Origin.Y - screen.Y) / PixelsPerUnitX;

        return new PointF(wx, wy);
    }
}
