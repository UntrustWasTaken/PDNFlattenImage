
using PaintDotNet.Effects;

namespace PDNFlattenImage;

public enum PngExportMode
{
    ChooseLocation,
    ChooseLocationAndSave,
    QuickExport
}

public sealed class ExportPngEffect : FlattenExportEffect
{
    public ExportPngEffect() : base(PngExportMode.ChooseLocation) { }
}

public sealed class ExportAndSavePngEffect : FlattenExportEffect
{
    public ExportAndSavePngEffect() : base(PngExportMode.ChooseLocationAndSave) { }
}

public sealed class QuickExportPngEffect : FlattenExportEffect
{
    public QuickExportPngEffect() : base(PngExportMode.QuickExport) { }
}

//public sealed class ExportJpegEffect : FlattenExportEffect
//{
//    public ExportJpegEffect() : base(ExportFormat.Jpeg, false) { }
//}

public abstract class FlattenExportEffect : BitmapEffect
{
    private readonly PngExportMode mode;

    private protected FlattenExportEffect(PngExportMode mode)
        : base(
            mode switch
            {
                PngExportMode.ChooseLocation => "Choose PNG Export Location",
                PngExportMode.ChooseLocationAndSave => "Choose PNG Export Location and Save",
                PngExportMode.QuickExport => "Quick Export PNG",
                _ => "PNG Export"
            },
            "Export flattened image",
            BitmapEffectOptions.Create() with { IsConfigurable = true })
    {
        this.mode = mode;
    }

    protected override IEffectConfigForm OnCreateConfigForm() =>
        new ExportConfigForm(mode);

    protected override void OnRender(IBitmapEffectOutput output)
    {
    }
}
