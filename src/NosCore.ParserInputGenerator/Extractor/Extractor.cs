//  __  _  __    __   ___ __  ___ ___
// |  \| |/__\ /' _/ / _//__\| _ \ __|
// | | ' | \/ |`._`.| \_| \/ | v / _|
// |_|\__|\__/ |___/ \__/\__/|_|_\___|
// -----------------------------------

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using NosCore.Archive;
using NosCore.ParserInputGenerator.I18N;

namespace NosCore.ParserInputGenerator.Extractor
{
    /// <summary>
    /// Implements file extraction functionality for NostaleData archives.
    /// </summary>
    public class Extractor : IExtractor
    {
        private readonly ILogger<Extractor> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="Extractor"/> class.
        /// </summary>
        /// <param name="logger">The logger instance.</param>
        public Extractor(ILogger<Extractor> logger)
        {
            _logger = logger;
        }

        /// <inheritdoc/>
        public Task ExtractAsync(FileInfo file, string dest) => ExtractAsync(file, dest, false);

        /// <inheritdoc/>
        public Task ExtractAsync(FileInfo file) => ExtractAsync(file, $".{Path.DirectorySeparatorChar}output{Path.DirectorySeparatorChar}");

        /// <inheritdoc/>
        public async Task ExtractAsync(FileInfo nosFile, string directory, bool rename)
        {
            async Task WriteFile(string fileName, MemoryStream decryptedContent)
            {
                if (rename && fileName.Contains("."))
                {
                    var name = fileName.Substring(0, fileName.IndexOf('.'));
                    var ext = fileName[fileName.IndexOf('.')..];
                    await using var fileStream =
                        File.Create(
                            $"{directory}{name}{nosFile.Name.Substring(nosFile.Name.LastIndexOf('_'), 3)}{ext}");
                    decryptedContent.Seek(0, SeekOrigin.Begin);
                    await decryptedContent.CopyToAsync(fileStream);
                }
                else
                {
                    await using var fileStream = File.Create($"{directory}{fileName}");
                    decryptedContent.Seek(0, SeekOrigin.Begin);
                    await decryptedContent.CopyToAsync(fileStream);
                }
      
            }

            try
            {
                var fileInfo = new FileInfo(directory);
                if (fileInfo.Directory != null && !fileInfo.Directory.Exists)
                {
                    Directory.CreateDirectory(fileInfo.Directory.FullName);
                }
                var bytes = await File.ReadAllBytesAsync(nosFile.FullName);
                var entries = NtDataArchive.IsNtData(bytes)
                    ? NtDataArchive.Read(bytes).Select(e => (Name: e.Id.ToString(), e.Content))
                    : NosArchive.Read(bytes).Select(e => (e.Name, e.Content));
                foreach (var (name, content) in entries)
                {
                    await using var stream = new MemoryStream(content);
                    await WriteFile(name, stream);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Extraction failed for {File}", nosFile.FullName);
                throw;
            }
        }
    }
}
