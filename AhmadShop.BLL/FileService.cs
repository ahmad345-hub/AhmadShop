
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.IO;

namespace AhmadShop.BLL
{
    public class FileService : IFileService
    {
        private readonly ILogger<FileService> _logger;

        private static readonly string[] AllowedExtensions = { ".jpg", ".png", ".webp" };

        private const long MaxFileSize = 2 * 1024 * 1024; // 2MB

        private static readonly string ImagesPath = Path.Combine(
            Directory.GetCurrentDirectory(),
            "wwwroot",
            "images"
        );

        public FileService(ILogger<FileService> logger)
        {
            _logger = logger;
        }

        public async Task<string?> UploadAsync(
            IFormFile file,
            CancellationToken cancellationToken = default)
        {
            if (file is null || file.Length == 0 || file.Length > MaxFileSize)
            {
                _logger.LogWarning("Image upload failed: Invalid file or file size.");
                return null;
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!AllowedExtensions.Contains(extension))
            {
                _logger.LogWarning(
                    "Image upload failed: Unsupported file extension {Extension}.",
                    extension);

                return null;
            }

            var fileName = Guid.NewGuid().ToString() + extension;

            Directory.CreateDirectory(ImagesPath);

            var filePath = Path.Combine(ImagesPath, fileName);

            await using var stream = File.Create(filePath);

            await file.CopyToAsync(stream, cancellationToken);

            _logger.LogInformation("Image uploaded successfully: {FileName}.", fileName);

            return fileName;
        }

        public void Delete(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return;

            var safeFileName = Path.GetFileName(fileName);

            var filePath = Path.Combine(ImagesPath, safeFileName);

            if (File.Exists(filePath))
            {
                File.Delete(filePath);

                _logger.LogInformation("Image deleted successfully: {FileName}.", safeFileName);
            }
            else
            {
                _logger.LogWarning("Image deletion skipped: File {FileName} was not found.", safeFileName);
            }
        }
    }
}
