using PaintDotNet.Effects;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;

namespace PDNFlattenImage;

internal sealed class ExportConfigForm : EffectConfigForm2
{
    private static string? nextPath;

    private readonly PngExportMode mode;

    public ExportConfigForm(PngExportMode mode) => this.mode = mode;

    protected override EffectConfigToken OnCreateInitialToken() => new ExportToken();
    protected override void OnUpdateDialogFromToken(EffectConfigToken token) { }
    protected override void OnUpdateTokenFromDialog(EffectConfigToken token) { }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Opacity = 0;   // hide the blank form

        try
        {
            if (mode == PngExportMode.QuickExport)
            {
                if (nextPath == null)
                    MessageBox.Show(this, "Choose an export location first.", "Quick Export PNG");
                else
                    Export(nextPath);
            }
            else if (AskForPath() is string path)
            {
                if (mode == PngExportMode.ChooseLocationAndSave)
                    Export(path);
                else
                    nextPath = path;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "PNG export failed",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }

    private string? AskForPath()
    {
        using var dialog = new SaveFileDialog
        {
            Title = mode == PngExportMode.ChooseLocation
                ? "Choose PNG export location (nothing is saved yet)"
                : "Save a flattened PNG copy",
            Filter = "PNG or Paint.NET files|*.png;*.pdn|All files|*.*",
            FileName = Path.GetFileName(nextPath) ?? "Export.png",
            InitialDirectory = Path.GetDirectoryName(nextPath),
            OverwritePrompt = false,
            RestoreDirectory = true
        };

        return dialog.ShowDialog(this) == DialogResult.OK
            ? Path.ChangeExtension(dialog.FileName, ".png")
            : null;
    }

    private void Export(string path)
    {
        string target = FirstFreePath(path);

        using (Bitmap snapshot = DocumentSnapshot.Capture(Environment.Document))
        using (var stream = new FileStream(target, FileMode.CreateNew))
        {
            snapshot.Save(stream, ImageFormat.Png);
        }

        nextPath = FirstFreePath(target);
    }

    
    private static string FirstFreePath(string path)
    {
        if (!File.Exists(path))
            return path;

        string directory = Path.GetDirectoryName(path)!;
        string name = Path.GetFileNameWithoutExtension(path);
        long number = 0;

        int split = name.LastIndexOf('_');
        if (split > 0 && long.TryParse(name[(split + 1)..], NumberStyles.None,
                CultureInfo.InvariantCulture, out long existing))
        {
            number = existing;
            name = name[..split];
        }

        string candidate;
        do
        {
            candidate = Path.Combine(directory, $"{name}_{++number}.png");
        }
        while (File.Exists(candidate));

        return candidate;
    }

    private sealed class ExportToken : EffectConfigToken
    {
        public ExportToken() { }
        private ExportToken(ExportToken source) : base(source) { }
        public override object Clone() => new ExportToken(this);
    }
}