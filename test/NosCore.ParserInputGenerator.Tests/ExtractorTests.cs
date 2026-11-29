using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NosCore.Archive;

namespace NosCore.ParserInputGenerator.Tests;

[TestClass]
public class ExtractorTests
{
    [TestMethod]
    public async Task ExtractWritesEachEntryWithTheArchiveLanguageSuffix()
    {
        var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var archive = new FileInfo(Path.Combine(folder, "NScliData_UK.NOS"));
            var content = Encoding.ASCII.GetBytes("VNUM\t1\r\nEND\n");
            await File.WriteAllBytesAsync(archive.FullName,
                NosArchive.Write([new NosArchive.Entry(0, "Item.dat", 0, content)]));
            var output = folder + Path.DirectorySeparatorChar;

            await new Extractor.Extractor(NullLogger<Extractor.Extractor>.Instance).ExtractAsync(archive, output, true);

            CollectionAssert.AreEqual(content, await File.ReadAllBytesAsync(Path.Combine(folder, "Item_UK.dat")));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}
