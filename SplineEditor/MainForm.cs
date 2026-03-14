using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace SplineEditor;

public class MainForm : Form
{
    private readonly SplineCanvas _canvas;
    private readonly StatusStrip _statusStrip;
    private readonly ToolStripStatusLabel _coordLabel;
    private readonly ToolStripStatusLabel _nodeCountLabel;

    public MainForm()
    {
        Text = "Spline Editor - Catmull-Rom";
        ClientSize = new Size(1024, 768);
        StartPosition = FormStartPosition.CenterScreen;

        // Menu
        var menu = new MenuStrip();
        var fileMenu = new ToolStripMenuItem("&File");
        fileMenu.DropDownItems.Add("&Load Background Image...", null, OnLoadBackground);
        fileMenu.DropDownItems.Add("Background &Settings...", null, OnBackgroundSettings);
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add("&Export Nodes to CSV...", null, OnExportCsv);
        fileMenu.DropDownItems.Add("&Import Nodes from CSV...", null, OnImportCsv);
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add("E&xit", null, (_, _) => Close());

        var editMenu = new ToolStripMenuItem("&Edit");
        editMenu.DropDownItems.Add("&Delete Selected Node\tDel", null, OnDeleteNode);
        editMenu.DropDownItems.Add("&Clear All Nodes", null, OnClearNodes);

        var viewMenu = new ToolStripMenuItem("&View");
        viewMenu.DropDownItems.Add("&Coordinate System...", null, OnConfigureCoordSystem);
        viewMenu.DropDownItems.Add("&Clear Background", null, OnClearBackground);

        menu.Items.Add(fileMenu);
        menu.Items.Add(editMenu);
        menu.Items.Add(viewMenu);
        MainMenuStrip = menu;
        Controls.Add(menu);

        // Status bar
        _statusStrip = new StatusStrip();
        _coordLabel = new ToolStripStatusLabel("Position: --") { Spring = false, AutoSize = true };
        _nodeCountLabel = new ToolStripStatusLabel("Nodes: 0") { Spring = false, AutoSize = true };
        var helpLabel = new ToolStripStatusLabel(
            "LClick: add/drag | RClick: delete | DblClick: edit | ShiftLClick: add between nodes | MWheel: zoom | MDrag: pan")
        { Spring = true, TextAlign = ContentAlignment.MiddleRight };
        _statusStrip.Items.Add(_coordLabel);
        _statusStrip.Items.Add(new ToolStripSeparator());
        _statusStrip.Items.Add(_nodeCountLabel);
        _statusStrip.Items.Add(new ToolStripSeparator());
        _statusStrip.Items.Add(helpLabel);
        Controls.Add(_statusStrip);

        // Canvas
        _canvas = new SplineCanvas
        {
            Dock = DockStyle.Fill
        };
        _canvas.CoordSystem.Origin = new PointF(80, 80);
        _canvas.MouseWorldPositionChanged += (_, pt) =>
        {
            _coordLabel.Text = $"Position: ({pt.X:F2}, {pt.Y:F2})";
        };
        _canvas.NodesChanged += (_, _) =>
        {
            _nodeCountLabel.Text = $"Nodes: {_canvas.Nodes.Count}";
        };
        Controls.Add(_canvas);

        // Key handling
        KeyPreview = true;
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete)
            {
                _canvas.RemoveSelectedNode();
                _nodeCountLabel.Text = $"Nodes: {_canvas.Nodes.Count}";
            }
        };
    }

    private void OnLoadBackground(object? sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Select Background Image",
            Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tiff|All Files|*.*"
        };
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            try
            {
                _canvas.BackgroundImage2?.Dispose();
                _canvas.BackgroundImage2 = Image.FromFile(dlg.FileName);
                _canvas.Invalidate();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load image:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void OnBackgroundSettings(object? sender, EventArgs e)
    {
        using var dlg = new BackgroundSettingsDialog(
            _canvas.BgRawX1, _canvas.BgRawY1,
            _canvas.BgRawX2, _canvas.BgRawY2,
            _canvas.BgScale, _canvas.BgOpacity);
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            _canvas.BgRawX1 = dlg.RawX1;
            _canvas.BgRawY1 = dlg.RawY1;
            _canvas.BgRawX2 = dlg.RawX2;
            _canvas.BgRawY2 = dlg.RawY2;
            _canvas.BgScale = dlg.BgScale;
            _canvas.BgOpacity = dlg.BgOpacity;
            _canvas.Invalidate();
        }
    }

    private void OnClearBackground(object? sender, EventArgs e)
    {
        _canvas.BackgroundImage2?.Dispose();
        _canvas.BackgroundImage2 = null;
        _canvas.Invalidate();
    }

    private void OnExportCsv(object? sender, EventArgs e)
    {
        if (_canvas.Nodes.Count == 0)
        {
            MessageBox.Show("No nodes to export.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dlg = new SaveFileDialog
        {
            Title = "Export Nodes to CSV",
            Filter = "CSV Files|*.csv|All Files|*.*",
            DefaultExt = "csv"
        };
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("Index|X|Y|Delay");
                for (int i = 0; i < _canvas.Nodes.Count; i++)
                {
                    var pt = _canvas.Nodes[i];
                    sb.AppendLine($"{i}|{pt.X:F6}|{pt.Y:F6}|{_canvas.NodeDelays[i]}");
                }
                File.WriteAllText(dlg.FileName, sb.ToString());
                MessageBox.Show($"Exported {_canvas.Nodes.Count} nodes.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to export:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void OnImportCsv(object? sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Import Nodes from CSV",
            Filter = "CSV Files|*.csv|All Files|*.*"
        };
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            try
            {
                var lines = File.ReadAllLines(dlg.FileName);
                _canvas.Nodes.Clear();
                _canvas.NodeDelays.Clear();
                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var parts = line.Split('|');
                    if (parts.Length < 3) continue;
                    if (!float.TryParse(parts[1], out float x)) continue;
                    if (!float.TryParse(parts[2], out float y)) continue;
                    int delay = 0;
                    if (parts.Length >= 4) int.TryParse(parts[3], out delay);
                    _canvas.Nodes.Add(new PointF(x, y));
                    _canvas.NodeDelays.Add(Math.Clamp(delay, 0, 1000));
                }
                _canvas.Invalidate();
                _nodeCountLabel.Text = $"Nodes: {_canvas.Nodes.Count}";
                MessageBox.Show($"Imported {_canvas.Nodes.Count} nodes.", "Import", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to import:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void OnDeleteNode(object? sender, EventArgs e)
    {
        _canvas.RemoveSelectedNode();
        _nodeCountLabel.Text = $"Nodes: {_canvas.Nodes.Count}";
    }

    private void OnClearNodes(object? sender, EventArgs e)
    {
        if (_canvas.Nodes.Count > 0 &&
            MessageBox.Show("Clear all nodes?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            _canvas.ClearNodes();
            _nodeCountLabel.Text = "Nodes: 0";
        }
    }

    private void OnConfigureCoordSystem(object? sender, EventArgs e)
    {
        using var dlg = new CoordinateSystemDialog(_canvas.CoordSystem);
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            _canvas.CoordSystem.Origin = dlg.OriginValue;
            _canvas.CoordSystem.PixelsPerUnitX = dlg.ScaleXValue;
            _canvas.CoordSystem.PixelsPerUnitY = dlg.ScaleYValue;
            _canvas.Invalidate();
        }
    }
}
