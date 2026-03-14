using System;
using System.Drawing;
using System.Windows.Forms;

namespace SplineEditor;

public class CoordinateSystemDialog : Form
{
    private readonly NumericUpDown _originX;
    private readonly NumericUpDown _originY;
    private readonly NumericUpDown _scaleX;
    private readonly NumericUpDown _scaleY;

    public PointF OriginValue => new((float)_originX.Value, (float)_originY.Value);
    public float ScaleXValue => (float)_scaleX.Value;
    public float ScaleYValue => (float)_scaleY.Value;

    public CoordinateSystemDialog(CoordinateSystem current)
    {
        Text = "Coordinate System";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;

        int y = 15;
        int labelX = 15;
        int labelW = 130;
        int inputX = 150;
        int inputW = 140;
        int formW = 310;

        AddLabel("Origin X (pixels):", labelX, y, labelW);
        _originX = AddNumeric(inputX, y, inputW, -10000, 10000, (decimal)current.Origin.X);
        y += 35;

        AddLabel("Origin Y (pixels):", labelX, y, labelW);
        _originY = AddNumeric(inputX, y, inputW, -10000, 10000, (decimal)current.Origin.Y);
        y += 35;

        AddLabel("Pixels per unit X:", labelX, y, labelW);
        _scaleX = AddNumeric(inputX, y, inputW, 0.001m, 1000, (decimal)current.PixelsPerUnitX, 3);
        y += 35;

        AddLabel("Pixels per unit Y:", labelX, y, labelW);
        _scaleY = AddNumeric(inputX, y, inputW, 0.001m, 1000, (decimal)current.PixelsPerUnitY, 3);
        y += 35;

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(formW - 180, y), Width = 80 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(formW - 90, y), Width = 80 };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;

        ClientSize = new Size(formW, y + 40);
    }

    private void AddLabel(string text, int x, int y, int w)
    {
        var lbl = new Label { Text = text, Location = new Point(x, y + 3), Width = w, AutoSize = false };
        Controls.Add(lbl);
    }

    private NumericUpDown AddNumeric(int x, int y, int w, decimal min, decimal max, decimal val, int decimalPlaces = 1)
    {
        var nud = new NumericUpDown
        {
            Location = new Point(x, y),
            Width = w,
            Minimum = min,
            Maximum = max,
            DecimalPlaces = decimalPlaces,
            Increment = decimalPlaces <= 1 ? 1m : (decimal)Math.Pow(10, -decimalPlaces),
            Value = Math.Clamp(val, min, max)
        };
        Controls.Add(nud);
        return nud;
    }
}
