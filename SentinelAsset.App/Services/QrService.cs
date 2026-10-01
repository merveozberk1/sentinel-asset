using QRCoder;

namespace SentinelAsset.App.Services;

// Verilen metinden (ekipman kodu) QR kod görseli üretir.
public static class QrService
{
    // PNG dosyasının byte'larını döndürür. Hem ekranda göstermek hem dosyaya kaydetmek için kullanılır.
    public static byte[] CreatePng(string text, int pixelsPerModule = 14)
    {
        using var generator = new QRCodeGenerator();
        using QRCodeData data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data);
        return png.GetGraphic(pixelsPerModule);
    }
}
