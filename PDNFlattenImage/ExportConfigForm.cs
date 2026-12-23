
using PaintDotNet.Effects;
using System.ComponentModel;
using System.IO;

namespace PDNFlattenImage;

internal sealed class ExportConfigForm : EffectConfigForm2, IEffectConfigForm
{
    private readonly PngExportMode mode;

    public ExportConfigForm(PngExportMode mode)
    {
        this.mode = mode;
    }

    protected override EffectConfigToken OnCreateInitialToken() => new ExportToken();
    protected override void OnUpdateDialogFromToken(EffectConfigToken token) { }
    protected override void OnUpdateTokenFromDialog(EffectConfigToken token) { }

    DialogResult IEffectConfigForm.ShowDialog(IWin32Window? owner)
    {
        switch (mode)
        {
            case PngExportMode.ChooseLocation:
                return ShowPngDialog(owner);

            case PngExportMode.ChooseLocationAndSave:
                return ShowPngDialogAndSave(owner);

            case PngExportMode.QuickExport:
                return ShowQuickPngDialog(owner);

            default:
                return DialogResult.Cancel;
        }
    }

    private DialogResult ShowPngDialog(IWin32Window? owner)
    {
        string? previousPath = PngExportSettings.LoadNextPath();

        using var dialog = new SaveFileDialog
        {
            Title = "Choose PNG export location / file name. This does not save a file.",
            Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.webp;*.pdn)|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.webp;*.pdn|All files (*.*)|*.*",
            DefaultExt = "png",
            FileName = previousPath != null
                ? Path.GetFileName(previousPath)
                : "Export.png",
            InitialDirectory = previousPath != null
                ? Path.GetDirectoryName(previousPath)
                : null,
            AddExtension = true,
            CheckPathExists = true,
            OverwritePrompt = false,
            RestoreDirectory = true,
            AutoUpgradeEnabled = true
        };

        dialog.FileOk += (_, e) =>
        {
            string selectedPath = dialog.FileName;

            if (Path.GetExtension(selectedPath).Equals(".pdn", StringComparison.OrdinalIgnoreCase))
            {
                selectedPath = Path.ChangeExtension(selectedPath, ".png");
                dialog.FileName = selectedPath;
            }

            if (!ImageExporter.HasValidExtension(selectedPath, ExportFormat.Png))
            {
            e.Cancel = true;
                MessageBox.Show(owner,
                    "Use a file name that ends with .png or select a Paint.NET (.pdn) file.",
                    "Choose PNG export location",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        };

        if (dialog.ShowDialog(owner) != DialogResult.OK)
            return DialogResult.Cancel;

        if (!PngExportSettings.SaveNextPath(dialog.FileName))
        {
            MessageBox.Show(owner,
                "The export location could not be remembered.",
                "Choose PNG export location",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        return DialogResult.Cancel;
    }

    private DialogResult ShowQuickPngDialog(IWin32Window? owner)
    {
        string? nextPath = PngExportSettings.LoadNextPath();

        if (nextPath == null)
        {
            MessageBox.Show(owner,
                "No PNG export location has been selected yet.\n\nUse 'Choose PNG Export Location' first.",
                "Quick Export PNG",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            return DialogResult.Cancel;
        }

        try
        {
            while (File.Exists(nextPath))
            {
                nextPath = PngExportSettings.GetNextAvailablePath(nextPath);
            }

            using Bitmap snapshot = DocumentSnapshot.Capture(Environment.Document);

            ImageExporter.Save(snapshot, nextPath, ExportFormat.Png, false);

            string followingPath =
                PngExportSettings.GetNextAvailablePath(nextPath);

            if (!PngExportSettings.SaveNextPath(followingPath))
            {
                MessageBox.Show(owner,
                    "The PNG was exported, but the next filename could not be remembered.",
                    "Quick Export PNG",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            return DialogResult.Cancel;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
            or System.Runtime.InteropServices.ExternalException or ArgumentException
            or OutOfMemoryException or NotSupportedException or Win32Exception)
        {
            MessageBox.Show(owner,
                $"The image could not be exported.\n\n{ex.Message}",
                "Quick Export PNG",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);

            return DialogResult.Cancel;
        }
    }

    private DialogResult ShowPngDialogAndSave(IWin32Window? owner)
    {
        string? previousPath = PngExportSettings.LoadNextPath();

        using var dialog = new SaveFileDialog
        {
            Title = "Choose PNG export location and save a flattened copy",
            Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.webp;*.pdn)|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.webp;*.pdn|All files (*.*)|*.*",
            FileName = previousPath != null
                ? Path.GetFileName(previousPath)
                : "Export.png",
            InitialDirectory = previousPath != null
                ? Path.GetDirectoryName(previousPath)
                : null,
            CheckFileExists = false,
            CheckPathExists = true,
            RestoreDirectory = true,
            OverwritePrompt = false,
        };

        if (dialog.ShowDialog(owner) != DialogResult.OK)
            return DialogResult.Cancel;

        try
        {
            string selectedPath = dialog.FileName;

            if (Path.GetExtension(selectedPath).Equals(".pdn", StringComparison.OrdinalIgnoreCase))
                selectedPath = Path.ChangeExtension(selectedPath, ".png");

            if (Path.GetExtension(selectedPath).Equals(".png", StringComparison.OrdinalIgnoreCase) == false)
                selectedPath = Path.ChangeExtension(selectedPath, ".png");

            // Find an available filename without overwriting an existing file.
            while (File.Exists(selectedPath))
            {
                selectedPath = PngExportSettings.GetNextAvailablePath(selectedPath);
            }

            using Bitmap snapshot = DocumentSnapshot.Capture(Environment.Document);

            ImageExporter.Save(snapshot, selectedPath, ExportFormat.Png, false);

            string followingPath =
                PngExportSettings.GetNextAvailablePath(selectedPath);

            if (!PngExportSettings.SaveNextPath(followingPath))
            {
                MessageBox.Show(owner,
                    "The PNG was exported, but the next filename could not be remembered.",
                    "PNG Export",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            return DialogResult.Cancel;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
            or System.Runtime.InteropServices.ExternalException or ArgumentException
            or OutOfMemoryException or NotSupportedException or Win32Exception)
        {
            MessageBox.Show(owner,
                $"The image could not be exported.\n\n{ex.Message}",
                "PNG Export",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);

            return DialogResult.Cancel;
        }
    }

    //private DialogResult ShowJpegDialog(IWin32Window? owner)
    //{
    //    using var dialog = new SaveFileDialog
    //    {
    //        Title = "Export flatten image - JPEG",
    //        Filter = "JPEG image (*.jpg;*.jpeg)|*.jpg;*.jpeg",
    //        DefaultExt = "jpg",
    //        FileName = "Export.jpg",
    //        AddExtension = true,
    //        CheckPathExists = true,
    //        OverwritePrompt = true,
    //        RestoreDirectory = true,
    //        AutoUpgradeEnabled = true
    //    };

    //    bool overwriteApproved = false;

    //    dialog.FileOk += (_, e) =>
    //    {
    //        if (!ImageExporter.HasValidExtension(dialog.FileName, format))
    //        {
    //            e.Cancel = true;
    //            MessageBox.Show(owner,
    //                "Use a file name that ends with .jpg or .jpeg.",
    //                "Export flatten image",
    //                MessageBoxButtons.OK,
    //                MessageBoxIcon.Information);
    //            return;
    //        }

    //        overwriteApproved = File.Exists(dialog.FileName);
    //    };

    //    while (true)
    //    {
    //        try
    //        {
    //            if (dialog.ShowDialog(owner) != DialogResult.OK)
    //                return DialogResult.Cancel;

    //            using Bitmap snapshot = DocumentSnapshot.Capture(Environment.Document);

    //            ImageExporter.Save(snapshot, dialog.FileName, format, overwriteApproved);

    //            return DialogResult.Cancel;
    //        }
    //        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
    //            or System.Runtime.InteropServices.ExternalException or ArgumentException
    //            or OutOfMemoryException or NotSupportedException or Win32Exception)
    //        {
    //            MessageBox.Show(owner,
    //                $"The image could not be exported.\n\n{ex.Message}\n\nSelect another file name or cancel.",
    //                "Export flatten image", MessageBoxButtons.OK, MessageBoxIcon.Error);
    //        }
    //    }
    //}

    [Serializable]
    private sealed class ExportToken : EffectConfigToken
    {
        public ExportToken() { }

        private ExportToken(ExportToken source) : base(source) { }

        public override object Clone() => new ExportToken(this);
    }
}
