using System.Security.Cryptography;
using ClinicaRamirez.Api.Application.Identity;
using SkiaSharp;
namespace ClinicaRamirez.Api.Application.ClinicalCare;
public static class RadiographImages
{
    public const int MaxFileBytes = 20 * 1024 * 1024;
    public const int MaxTotalBytes = 60 * 1024 * 1024;
    public static (string Mime, int Width, int Height, string Hash) Validate(byte[] bytes, string fileName, string mime)
    {
        if (bytes.Length is 0 or > MaxFileBytes) throw new ApiException(400, "Cada imagen debe tener hasta 20 MB.");
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        bool png = bytes.AsSpan().StartsWith(new byte[] {137,80,78,71,13,10,26,10});
        bool jpeg = bytes.Length >= 3 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255;
        if (!(png && ext == ".png" && mime == "image/png" || jpeg && ext is ".jpg" or ".jpeg" && mime == "image/jpeg"))
            throw new ApiException(400, "Selecciona imágenes PNG o JPEG originales con formato y extensión válidos.");
        using var data = SKData.CreateCopy(bytes); using var codec = SKCodec.Create(data);
        if (codec == null || codec.Info.Width < 1 || codec.Info.Height < 1 || (long)codec.Info.Width * codec.Info.Height > 40000000 || codec.FrameCount > 1)
            throw new ApiException(400, "La imagen no es válida o supera 40 megapíxeles.");
        using var bitmap = new SKBitmap(codec.Info);
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success)
            throw new ApiException(400, "La imagen está incompleta o dañada.");
        return (mime, codec.Info.Width, codec.Info.Height, Convert.ToHexString(SHA256.HashData(bytes)));
    }
}
