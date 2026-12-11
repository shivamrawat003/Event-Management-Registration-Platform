namespace EventPlatform.Web.Services;

/// <summary>An upload was refused. The message is safe to show to the user.</summary>
public class UploadException(string message) : Exception(message);

/// <summary>
/// Stores files on local disk. Images are public (wwwroot/uploads); files sent in by participants
/// are private (App_Data) and only reachable through ParticipantsController.
/// </summary>
public class FileStorage(IWebHostEnvironment env)
{
    private const long MaxBytes = 5 * 1024 * 1024;
    private static readonly string[] ImageExtensions = [".jpg", ".jpeg", ".png", ".gif", ".webp"];
    public static readonly string[] DocumentExtensions = [".pdf", ".doc", ".docx", ".jpg", ".jpeg", ".png"];

    private string ImageFolder => Path.Combine(env.WebRootPath, "uploads");
    private string DocumentFolder => Path.Combine(env.ContentRootPath, "App_Data", "registration-files");

    /// <summary>Returns the public URL path of the saved image.</summary>
    public async Task<string> SaveImageAsync(IFormFile file)
    {
        if (CheckFile(file, ImageExtensions) is string error) throw new UploadException(error);
        if (!await LooksLikeImageAsync(file)) throw new UploadException($"{file.FileName} is not a valid image.");
        return "/uploads/" + await SaveAsync(file, ImageFolder);
    }

    /// <summary>Saves the new image (if one was chosen), deletes the old one and returns the path to store.</summary>
    public async Task<string?> ReplaceImageAsync(string? currentPath, IFormFile? newFile)
    {
        if (newFile is null || newFile.Length == 0) return currentPath;
        var newPath = await SaveImageAsync(newFile);
        DeleteImage(currentPath);
        return newPath;
    }

    public void DeleteImage(string? path)
    {
        if (path is not null) File.Delete(Path.Combine(ImageFolder, Path.GetFileName(path)));
    }

    /// <summary>Returns the generated file name.</summary>
    public Task<string> SaveDocumentAsync(IFormFile file) => SaveAsync(file, DocumentFolder);

    public string GetDocumentPath(string storedName) => Path.Combine(DocumentFolder, Path.GetFileName(storedName));

    public void DeleteDocument(string storedName) => File.Delete(GetDocumentPath(storedName));

    /// <summary>Returns an error message, or null when the file is acceptable.</summary>
    public static string? CheckFile(IFormFile file, string[] allowedExtensions)
    {
        if (file.Length == 0) return "The file is empty.";
        if (file.Length > MaxBytes) return "The file must be 5 MB or smaller.";
        return allowedExtensions.Contains(Path.GetExtension(file.FileName).ToLowerInvariant())
            ? null
            : $"Allowed file types: {string.Join(", ", allowedExtensions)}.";
    }

    private static async Task<string> SaveAsync(IFormFile file, string folder)
    {
        Directory.CreateDirectory(folder);
        // Never trust the uploaded name: only its (already checked) extension is kept.
        var name = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();
        await using var target = File.Create(Path.Combine(folder, name));
        await file.CopyToAsync(target);
        return name;
    }

    /// <summary>Checks the first bytes, because an extension alone proves nothing.</summary>
    private static async Task<bool> LooksLikeImageAsync(IFormFile file)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        if (read < header.Length) return false;
        var bytes = header.AsSpan();
        return bytes.StartsWith((byte[])[0xFF, 0xD8, 0xFF])                   // JPEG
            || bytes.StartsWith((byte[])[0x89, 0x50, 0x4E, 0x47])             // PNG
            || bytes.StartsWith("GIF8"u8)
            || (bytes.StartsWith("RIFF"u8) && bytes[8..].StartsWith("WEBP"u8));
    }
}
