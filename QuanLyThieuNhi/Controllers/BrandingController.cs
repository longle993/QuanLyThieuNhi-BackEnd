using System.Buffers.Binary;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Authorization;

namespace QuanLyThieuNhi.Controllers;

[Route("api/[controller]")]
[Route("api/checkin-ops/branding")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BrandingController(IConfiguration configuration, IWebHostEnvironment environment) : BaseController
{
    private const int MaxLogoBytes = 1_000_000;
    private const int MaxLogoDimension = 1024;
    private static readonly SemaphoreSlim Writer = new(1);
    private static readonly BrandingState Default = new("Vận hành điểm danh", "default", null);

    [AllowAnonymous]
    [HttpGet]
    public async Task<BrandingDto> Get(CancellationToken ct) =>
        Describe(await ReadAsync(StatePath(), ct));

    [AllowAnonymous]
    [HttpGet("logo")]
    public async Task<IActionResult> Logo(CancellationToken ct)
    {
        var branding = await ReadAsync(StatePath(), ct);
        if (branding.Logo is null)
            return NotFound();

        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
        return File(branding.Logo, "image/png");
    }

    [HttpPut]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [RequestSizeLimit(1_400_000)]
    public async Task<BrandingDto> Set([FromBody] UpdateBrandingRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (name.Length == 0 || name.Any(char.IsControl) || request.RemoveLogo && request.LogoBase64 is not null)
            throw AndroidFailure.Validation("Tên web hoặc thao tác với logo không hợp lệ.");
        var logo = DecodeLogo(request.LogoBase64);
        var path = StatePath() ?? throw new AndroidFailure(503, "BRANDING_NOT_CONFIGURED", "Chưa cấu hình nơi lưu thông tin web.");

        await Writer.WaitAsync(ct);
        try
        {
            var previous = await ReadAsync(path, ct);
            if (previous.Version != request.Version)
                throw new AndroidFailure(409, "VERSION_CONFLICT", "Thông tin web vừa thay đổi. Hãy tải lại.");

            var next = new BrandingState(name, Guid.NewGuid().ToString("N"), request.RemoveLogo ? null : logo ?? previous.Logo);
            await WriteAsync(path, next, ct);
            return Describe(next);
        }
        finally
        {
            Writer.Release();
        }
    }

    private string? StatePath()
    {
        var setting = configuration["CheckInBranding:StateFile"];
        if (string.IsNullOrWhiteSpace(setting))
            return null;
        if (!Path.IsPathFullyQualified(setting))
            throw new InvalidOperationException("CheckInBranding:StateFile phải là đường dẫn tuyệt đối.");

        var path = Path.GetFullPath(setting);
        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var relative = Path.GetRelativePath(webRoot, path);
        if (!Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new InvalidOperationException("Tệp thông tin web phải nằm ngoài thư mục phục vụ tệp tĩnh.");
        return path;
    }

    private static async Task<BrandingState> ReadAsync(string? path, CancellationToken ct)
    {
        if (path is null)
            return Default;

        try
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete,
                bufferSize: 4096, useAsync: true);
            return await JsonSerializer.DeserializeAsync<BrandingState>(stream, cancellationToken: ct)
                ?? throw new InvalidDataException("Tệp thông tin web không hợp lệ.");
        }
        catch (FileNotFoundException)
        {
            return Default;
        }
        catch (DirectoryNotFoundException)
        {
            return Default;
        }
    }

    private static async Task WriteAsync(string path, BrandingState state, CancellationToken ct)
    {
        var directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, Path.GetRandomFileName());
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                bufferSize: 4096, useAsync: true))
            {
                await JsonSerializer.SerializeAsync(stream, state, cancellationToken: ct);
                await stream.FlushAsync(ct);
            }
            System.IO.File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            System.IO.File.Delete(temporary);
        }
    }

    private static byte[]? DecodeLogo(string? base64)
    {
        if (base64 is null)
            return null;
        if (base64.Length > ((MaxLogoBytes + 2) / 3) * 4)
            throw AndroidFailure.Validation("Logo PNG tối đa 1 MB.");
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(base64);
        }
        catch (FormatException)
        {
            throw AndroidFailure.Validation("Logo phải là ảnh PNG mã hóa Base64.");
        }

        var png = bytes.AsSpan();
        ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10];
        if (png.Length < 57 || png.Length > MaxLogoBytes || !png.StartsWith(signature) ||
            BinaryPrimitives.ReadUInt32BigEndian(png[8..]) != 13 || !png.Slice(12, 4).SequenceEqual("IHDR"u8))
            throw AndroidFailure.Validation("Logo phải là ảnh PNG tối đa 1 MB.");
        var width = BinaryPrimitives.ReadUInt32BigEndian(png[16..]);
        var height = BinaryPrimitives.ReadUInt32BigEndian(png[20..]);
        if (width is 0 or > MaxLogoDimension || height is 0 or > MaxLogoDimension)
            throw AndroidFailure.Validation("Logo tối đa 1024 × 1024 pixel.");

        var hasImageData = false;
        for (var offset = 33; offset <= png.Length - 12;)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(png[offset..]);
            if (length > png.Length - offset - 12)
                break;
            var type = png.Slice(offset + 4, 4);
            if (type.SequenceEqual("IDAT"u8))
                hasImageData = true;
            offset += (int)length + 12;
            if (type.SequenceEqual("IEND"u8))
            {
                if (hasImageData && length == 0 && offset == png.Length)
                    return bytes;
                break;
            }
        }
        throw AndroidFailure.Validation("Dữ liệu ảnh PNG không hợp lệ.");
    }

    private BrandingDto Describe(BrandingState state)
    {
        var prefix = Request.Path.StartsWithSegments("/api/checkin-ops/branding")
            ? "/api/checkin-ops/branding"
            : "/api/Branding";
        return new(state.Name, state.Logo is null ? null : prefix + "/logo?v=" + state.Version, state.Version);
    }

    private sealed record BrandingState(string Name, string Version, byte[]? Logo);
    public sealed record BrandingDto(string Name, string? LogoUrl, string Version);
    public sealed record UpdateBrandingRequest([Required, MaxLength(100)] string Name, [Required, MaxLength(64)] string Version,
        string? LogoBase64, bool RemoveLogo = false);
}
