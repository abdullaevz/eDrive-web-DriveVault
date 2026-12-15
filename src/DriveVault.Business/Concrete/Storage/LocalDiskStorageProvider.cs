using DriveVault.Business.Abstract;
using DriveVault.Business.Exceptions;
using DriveVault.Business.Options;
using DriveVault.Entities.Concrete;
using Microsoft.Extensions.Options;

namespace DriveVault.Business.Concrete.Storage;

public class LocalDiskStorageProvider(IOptions<LocalStorageOptions> options) : IStorageProvider
{
    private readonly string _rootDirectory = Path.GetFullPath(options.Value.RootPath);

    public async Task<string> UploadEncryptedAsync(
        User user,
        Guid vaultFileId,
        Stream encryptedContent,
        long contentLength,
        CancellationToken ct = default)
    {
        var userDir = GetSafeUserDirectory(user.Id);
        Directory.CreateDirectory(userDir);

        var fileName = $"{vaultFileId:N}.enc";
        var fullPath = GetSafeFilePath(userDir, fileName);

        await using var fileStream = new FileStream(
            fullPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);

        await encryptedContent.CopyToAsync(fileStream, ct);
        return fileName;
    }

    public Task<Stream> DownloadEncryptedAsync(User user, string externalStorageId, CancellationToken ct = default)
    {
        var userDir = GetSafeUserDirectory(user.Id);
        var fullPath = GetSafeFilePath(userDir, externalStorageId);

        if (!File.Exists(fullPath))
            throw new NotFoundException("Encrypted file blob not found in demo storage.");

        Stream stream = new FileStream(
            fullPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            useAsync: true);

        return Task.FromResult(stream);
    }

    public Task DeleteAsync(User user, string externalStorageId, CancellationToken ct = default)
    {
        var userDir = GetSafeUserDirectory(user.Id);
        var fullPath = GetSafeFilePath(userDir, externalStorageId);

        if (File.Exists(fullPath))
            File.Delete(fullPath);

        return Task.CompletedTask;
    }

    private string GetSafeUserDirectory(Guid userId)
    {
        var path = Path.GetFullPath(Path.Combine(_rootDirectory, userId.ToString("N")));
        if (!path.StartsWith(_rootDirectory, StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("Invalid storage path.");
        return path;
    }

    private static string GetSafeFilePath(string userDir, string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Contains("..") || Path.IsPathRooted(fileName))
            throw new BusinessRuleException("Invalid storage file identifier.");

        var cleanName = Path.GetFileName(fileName);
        var fullPath = Path.GetFullPath(Path.Combine(userDir, cleanName));
        if (!fullPath.StartsWith(userDir, StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("Invalid storage path.");

        return fullPath;
    }
}
