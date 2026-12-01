using QRCoder;

namespace QuanLyThieuNhi.Models;

internal static class QrPng
{
    public static byte[] Render(string code) => PngByteQRCodeHelper.GetQRCode(code, QRCodeGenerator.ECCLevel.M, 8);
}
