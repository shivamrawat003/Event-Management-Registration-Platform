using QRCoder;

namespace EventPlatform.Web.Services;

public static class QrCode
{
    public static byte[] CreatePng(string text)
    {
        using var data = QRCodeGenerator.GenerateQrCode(text, QRCodeGenerator.ECCLevel.M);
        return new PngByteQRCode(data).GetGraphic(pixelsPerModule: 10);
    }
}
