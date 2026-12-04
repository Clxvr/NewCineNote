using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Hosting;

namespace CineNote.Services
{
    public class AvatarService
    {
        public const long MaxFileSizeBytes = 5 * 1024 * 1024;

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp",
            ".gif"
        };

        private readonly IWebHostEnvironment _environment;

        public AvatarService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public async Task<(bool Success, string Message, string? Path)> SaveAvatarAsync(
            IBrowserFile file, int userId)
        {
            if (file == null || file.Size == 0)
            {
                return (false, "Выберите файл изображения.", null);
            }

            if (file.Size > MaxFileSizeBytes)
            {
                return (false, "Файл слишком большой. Максимальный размер — 5 МБ.", null);
            }

            string extension = Path.GetExtension(file.Name).ToLowerInvariant();

            if (!AllowedExtensions.Contains(extension))
            {
                return (false, "Поддерживаются изображения JPG, PNG, WEBP и GIF.", null);
            }

            if (!string.IsNullOrWhiteSpace(file.ContentType) &&
                !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                return (false, "Выбранный файл не является изображением.", null);
            }

            string webRoot = _environment.WebRootPath
                ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

            string folder = Path.Combine(webRoot, "uploads", "avatars");
            Directory.CreateDirectory(folder);

            string fileName = $"user-{userId}-{Guid.NewGuid():N}{extension}";
            string fullPath = Path.Combine(folder, fileName);

            await using (var input = file.OpenReadStream(MaxFileSizeBytes))
            await using (var output = File.Create(fullPath))
            {
                await input.CopyToAsync(output);
            }

            return (true, "Аватар обновлён.", $"/uploads/avatars/{fileName}");
        }

        public void DeleteAvatar(string? avatarPath)
        {
            if (string.IsNullOrWhiteSpace(avatarPath))
            {
                return;
            }

            try
            {
                string webRoot = _environment.WebRootPath
                    ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

                string relative = avatarPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                string root = Path.GetFullPath(Path.Combine(webRoot, "uploads", "avatars"));
                string fullPath = Path.GetFullPath(Path.Combine(webRoot, relative));

                if (!fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
            }
            catch
            {
                // Удаление старого файла не должно ломать смену аватара.
            }
        }
    }
}
