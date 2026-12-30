namespace Renomaly.Caretaker;

/// <summary>His files, which are inside this DLL: the 3D model, the picture on its surface, and the outfits.</summary>
public static class CaretakerFiles
{
    /// <summary>The 3D model, for <see cref="CaretakerModel.Read"/>.</summary>
    public const string Model = "caretaker.bin";

    /// <summary>The picture on its surface, for <see cref="Painting.Read"/>.</summary>
    public const string Skin = "caretaker-skin.png";

    /// <summary>Reads one of them.</summary>
    /// <param name="name">Its name, such as <see cref="Model"/> or what <see cref="CaretakerOutfit.File"/> gives.</param>
    /// <exception cref="FileNotFoundException">There's no such file.</exception>
    public static byte[] Read(string name)
    {
        using var file = typeof(CaretakerFiles).Assembly.GetManifestResourceStream(name) ?? throw new FileNotFoundException("The file isn't inside the DLL.", name);
        using MemoryStream copy = new();
        file.CopyTo(copy);
        return copy.ToArray();
    }
}
