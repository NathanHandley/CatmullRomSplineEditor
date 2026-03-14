using System;
using System.Collections.Generic;
using System.Drawing;

namespace SplineEditor;

public static class CatmullRom
{
    public static PointF Interpolate(PointF p0, PointF p1, PointF p2, PointF p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;

        float x = 0.5f * (
            (2f * p1.X) +
            (-p0.X + p2.X) * t +
            (2f * p0.X - 5f * p1.X + 4f * p2.X - p3.X) * t2 +
            (-p0.X + 3f * p1.X - 3f * p2.X + p3.X) * t3);

        float y = 0.5f * (
            (2f * p1.Y) +
            (-p0.Y + p2.Y) * t +
            (2f * p0.Y - 5f * p1.Y + 4f * p2.Y - p3.Y) * t2 +
            (-p0.Y + 3f * p1.Y - 3f * p2.Y + p3.Y) * t3);

        return new PointF(x, y);
    }

    public static List<PointF> GenerateCurvePoints(List<PointF> controlPoints, int segmentsPerSpan = 32)
    {
        var result = new List<PointF>();
        if (controlPoints.Count < 2)
            return result;

        for (int i = 0; i < controlPoints.Count - 1; i++)
        {
            PointF p0 = controlPoints[Math.Max(i - 1, 0)];
            PointF p1 = controlPoints[i];
            PointF p2 = controlPoints[i + 1];
            PointF p3 = controlPoints[Math.Min(i + 2, controlPoints.Count - 1)];

            for (int s = 0; s < segmentsPerSpan; s++)
            {
                float t = s / (float)segmentsPerSpan;
                result.Add(Interpolate(p0, p1, p2, p3, t));
            }
        }

        result.Add(controlPoints[^1]);
        return result;
    }
}
