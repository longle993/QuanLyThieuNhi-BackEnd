using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Persistence;
using QuanLyThieuNhi.Persistence.Services;

if (args.Length != 2 || args[0] is not ("--dry-run" or "--apply"))
{
    Console.Error.WriteLine("Cách dùng: LegacyCheckInImporter --dry-run|--apply <credentials.json>");
    return 2;
}

var connection = Environment.GetEnvironmentVariable("CHECKIN_IMPORT_SQL_CONNECTION");
if (string.IsNullOrWhiteSpace(connection))
{
    Console.Error.WriteLine("Thiếu biến môi trường CHECKIN_IMPORT_SQL_CONNECTION.");
    return 2;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

try
{
    await using var inputFile = File.OpenRead(args[1]);
    var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };
    var input = await JsonSerializer.DeserializeAsync<LegacyCredentialImport>(inputFile, options, stop.Token);
    if (input?.Credentials is null || input.Mappings is null ||
        input.Credentials.Any(x => x is null) || input.Mappings.Any(x => x is null))
    {
        Console.Error.WriteLine("JSON cần mảng credentials và mappings hợp lệ.");
        return 2;
    }

    var dbOptions = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).Options;
    await using var db = new AppDbContext(dbOptions);
    var apply = args[0] == "--apply";
    var report = await new LegacyCredentialImporter(db, TimeProvider.System).ImportAsync(input, apply, stop.Token);
    Console.WriteLine(JsonSerializer.Serialize(new { apply, report }, options));
    return report.Conflict == 0 && report.MissingMapping == 0 ? 0 : 3;
}
catch (OperationCanceledException)
{
    return 130;
}
catch (Exception exception)
{
    // The input and the connection can contain sensitive data.
    Console.Error.WriteLine($"Chuyển mã thẻ thất bại ({exception.GetType().Name}).");
    return 1;
}
