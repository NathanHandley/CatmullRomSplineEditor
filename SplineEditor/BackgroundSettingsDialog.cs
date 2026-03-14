using System;
using System.Drawing;
using System.Windows.Forms;

namespace SplineEditor;

public class BackgroundSettingsDialog : Form
{
    private readonly NumericUpDown _x1, _y1, _x2, _y2, _scale;
    private readonly Label _sx1, _sy1, _sx2, _sy2;
    private readonly TrackBar _opacitySlider;
    private readonly Label _opacityValueLabel;

    public float RawX1 => (float)_x1.Value;
    public float RawY1 => (float)_y1.Value;
    public float RawX2 => (float)_x2.Value;
    public float RawY2 => (float)_y2.Value;
    public float BgScale => (float)_scale.Value;
    public int BgOpacity => _opacitySlider.Value;

    // The actual world coordinates used for image placement
    public float WorldX1 => BgScale == 0 ? 0 : RawX1 / BgScale;
    public float WorldY1 => BgScale == 0 ? 0 : RawY1 / BgScale;
    public float WorldX2 => BgScale == 0 ? 0 : RawX2 / BgScale;
    public float WorldY2 => BgScale == 0 ? 0 : RawY2 / BgScale;

    public BackgroundSettingsDialog(float rawX1, float rawY1, float rawX2, float rawY2, float scale, int opacity)
    {
        Text = "Background Image Settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;

        int y = 15;
        int labelX = 15;
        int labelW = 105;
        int inputX = 125;
        int inputW = 110;
        int eqX = 240;
        int scaledX = 255;
        int scaledW = 110;
        int formW = 380;

        // Scale field at the top
        AddLabel("Scale:", labelX, y, labelW);
        _scale = AddNumeric(inputX, y, inputW, 0.001m, 100000, (decimal)scale, 4);
        _scale.ValueChanged += (_, _) => UpdateScaledLabels();
        y += 35;

        AddLabel("Start X (Up):", labelX, y, labelW);
        _x1 = AddNumeric(inputX, y, inputW, -100000, 100000, (decimal)rawX1);
        AddLabel("=", eqX, y, 15);
        _sx1 = AddReadOnlyLabel(scaledX, y, scaledW);
        _x1.ValueChanged += (_, _) => UpdateScaledLabels();
        y += 35;

        AddLabel("Start Y (Left):", labelX, y, labelW);
        _y1 = AddNumeric(inputX, y, inputW, -100000, 100000, (decimal)rawY1);
        AddLabel("=", eqX, y, 15);
        _sy1 = AddReadOnlyLabel(scaledX, y, scaledW);
        _y1.ValueChanged += (_, _) => UpdateScaledLabels();
        y += 35;

        AddLabel("End X (Down):", labelX, y, labelW);
        _x2 = AddNumeric(inputX, y, inputW, -100000, 100000, (decimal)rawX2);
        AddLabel("=", eqX, y, 15);
        _sx2 = AddReadOnlyLabel(scaledX, y, scaledW);
        _x2.ValueChanged += (_, _) => UpdateScaledLabels();
        y += 35;

        AddLabel("End Y (Right):", labelX, y, labelW);
        _y2 = AddNumeric(inputX, y, inputW, -100000, 100000, (decimal)rawY2);
        AddLabel("=", eqX, y, 15);
        _sy2 = AddReadOnlyLabel(scaledX, y, scaledW);
        _y2.ValueChanged += (_, _) => UpdateScaledLabels();
        y += 40;

        AddLabel("Opacity:", labelX, y, labelW);
        _opacitySlider = new TrackBar
        {
            Location = new Point(inputX, y - 5),
            Width = 150,
            Minimum = 0,
            Maximum = 255,
            TickFrequency = 25,
            Value = Math.Clamp(opacity, 0, 255)
        };
        _opacityValueLabel = new Label
        {
            Text = _opacitySlider.Value.ToString(),
            Location = new Point(inputX + 155, y),
            Width = 35,
            AutoSize = false
        };
        _opacitySlider.ValueChanged += (_, _) => _opacityValueLabel.Text = _opacitySlider.Value.ToString();
        Controls.Add(_opacitySlider);
        Controls.Add(_opacityValueLabel);
        y += 50;

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(formW - 180, y), Width = 80 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(formW - 90, y), Width = 80 };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;

        ClientSize = new Size(formW, y + 40);

        UpdateScaledLabels();
    }

    private void UpdateScaledLabels()
    {
        float s = (float)_scale.Value;
        if (s == 0) s = 1;
        _sx1.Text = ((float)_x1.Value / s).ToString("F4");
        _sy1.Text = ((float)_y1.Value / s).ToString("F4");
        _sx2.Text = ((float)_x2.Value / s).ToString("F4");
        _sy2.Text = ((float)_y2.Value / s).ToString("F4");
    }

    private void AddLabel(string text, int x, int y, int w)
    {
        var lbl = new Label { Text = text, Location = new Point(x, y + 3), Width = w, AutoSize = false };
        Controls.Add(lbl);
    }

    private Label AddReadOnlyLabel(int x, int y, int w)
    {
        var lbl = new Label
        {
            Location = new Point(x, y + 3),
            Width = w,
            AutoSize = false,
            BorderStyle = BorderStyle.Fixed3D,
            BackColor = SystemColors.Control,
            TextAlign = ContentAlignment.MiddleLeft
        };
        Controls.Add(lbl);
        return lbl;
    }

    private NumericUpDown AddNumeric(int x, int y, int w, decimal min, decimal max, decimal val, int decimalPlaces = 2)
    {
        var nud = new NumericUpDown
        {
            Location = new Point(x, y),
            Width = w,
            Minimum = min,
            Maximum = max,
            DecimalPlaces = decimalPlaces,
            Increment = decimalPlaces <= 1 ? 1m : 0.5m,
            Value = Math.Clamp(val, min, max)
        };
        Controls.Add(nud);
        return nud;
    }
}
