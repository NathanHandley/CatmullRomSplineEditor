using System;
using System.Drawing;
using System.Windows.Forms;

namespace SplineEditor;

public class NodeEditDialog : Form
{
    private readonly NumericUpDown _xInput;
    private readonly NumericUpDown _yInput;
    private readonly NumericUpDown _delayInput;

    public float WorldX => (float)_xInput.Value;
    public float WorldY => (float)_yInput.Value;
    public int Delay => (int)_delayInput.Value;

    public NodeEditDialog(int nodeIndex, PointF current, int delay)
    {
        Text = $"Edit Node {nodeIndex}";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(250, 160);

        var lblX = new Label { Text = "X:", Location = new Point(15, 18), AutoSize = true };
        _xInput = new NumericUpDown
        {
            Location = new Point(60, 15),
            Width = 160,
            Minimum = -100000,
            Maximum = 100000,
            DecimalPlaces = 4,
            Increment = 0.1m,
            Value = (decimal)Math.Clamp(current.X, -100000f, 100000f)
        };

        var lblY = new Label { Text = "Y:", Location = new Point(15, 53), AutoSize = true };
        _yInput = new NumericUpDown
        {
            Location = new Point(60, 50),
            Width = 160,
            Minimum = -100000,
            Maximum = 100000,
            DecimalPlaces = 4,
            Increment = 0.1m,
            Value = (decimal)Math.Clamp(current.Y, -100000f, 100000f)
        };

        var lblDelay = new Label { Text = "Delay:", Location = new Point(15, 88), AutoSize = true };
        _delayInput = new NumericUpDown
        {
            Location = new Point(60, 85),
            Width = 160,
            Minimum = 0,
            Maximum = 1000,
            Increment = 1,
            Value = Math.Clamp(delay, 0, 1000)
        };

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(60, 120), Width = 80 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(150, 120), Width = 80 };

        Controls.AddRange(new Control[] { lblX, _xInput, lblY, _yInput, lblDelay, _delayInput, ok, cancel });
        AcceptButton = ok;
        CancelButton = cancel;
    }
}
