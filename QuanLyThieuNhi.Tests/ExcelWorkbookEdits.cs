using System.IO.Compression;
using System.Xml.Linq;
using ClosedXML.Excel;

namespace QuanLyThieuNhi.Tests;

internal static class ExcelWorkbookEdits
{
    // ClosedXML parses leading-zero custom property strings as numbers on a second save.
    // Keep the original typed properties when the fixture edits worksheet cells.
    public static byte[] Save(XLWorkbook workbook, byte[] original, string? property = null, string? value = null)
    {
        const string part = "docProps/custom.xml";
        using var source = new ZipArchive(new MemoryStream(original));
        using var originalXml = source.GetEntry(part)!.Open();
        var properties = XDocument.Load(originalXml);
        if (property is not null)
        {
            var target = properties.Root!.Elements().Single(node => (string?)node.Attribute("name") == property);
            target.Elements().Single().Value = value!;
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        using (var destination = new ZipArchive(stream, ZipArchiveMode.Update, leaveOpen: true))
        {
            destination.GetEntry(part)?.Delete();
            using var updatedXml = destination.CreateEntry(part).Open();
            properties.Save(updatedXml);
        }
        return stream.ToArray();
    }
}
