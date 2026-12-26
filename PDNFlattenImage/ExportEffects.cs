using PaintDotNet;
using PaintDotNet.Effects;
using PaintDotNet.Imaging;
using PaintDotNet.Rendering;

namespace PDNFlattenImage;

public enum PngExportMode { ChooseLocation, ChooseLocationAndSave, QuickExport }

public sealed class ExportPngEffect : FlattenExportEffect
{
    public ExportPngEffect()
        : base("Choose PNG Export Location", PngExportMode.ChooseLocation) { }
}

public sealed class ExportAndSavePngEffect : FlattenExportEffect
{
    public ExportAndSavePngEffect()
        : base("Choose PNG Export Location and Save", PngExportMode.ChooseLocationAndSave) { }
}

public sealed class QuickExportPngEffect : FlattenExportEffect
{
    public QuickExportPngEffect()
        : base("Quick Export PNG", PngExportMode.QuickExport) { }
}

public abstract class FlattenExportEffect : BitmapEffect
{
    private readonly PngExportMode mode;

    private protected FlattenExportEffect(string name, PngExportMode mode)
        : base(name, "Export flattened image",
               BitmapEffectOptions.Create() with { IsConfigurable = true })
    {
        this.mode = mode;
    }

    protected override IEffectConfigForm OnCreateConfigForm() => new ExportConfigForm(mode);

    // Copy the image through unchanged
    protected override void OnRender(IBitmapEffectOutput output)
    {
        using var source = Environment.GetSourceBitmapBgra32();
        using var sourceLock = source.Lock(new RectInt32(0, 0, source.Size));
        using var outputLock = output.LockBgra32();

        sourceLock.AsRegionPtr()
            .Slice(output.Bounds.Location, output.Bounds.Size)
            .CopyTo(outputLock.AsRegionPtr());
    }
}