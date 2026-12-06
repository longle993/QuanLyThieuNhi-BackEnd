using System.Security.Cryptography;
using System.Text;

namespace QuanLyThieuNhi.Persistence;

internal static class Sha256Hex
{
    internal static string FromUtf8(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
