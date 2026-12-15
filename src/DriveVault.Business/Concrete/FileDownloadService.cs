using DriveVault.Business.Abstract;
using DriveVault.Business.DTOs.Files;
using DriveVault.Business.Exceptions;
using DriveVault.DataAccess.Abstract;

namespace DriveVault.Business.Concrete;

public class FileDownloadService(
    IUserRepository userRepository,
    IFileRepository fileRepository,
    IStorageProviderFactory storageFactory) : IFileDownloadService
{
    public async Task<IReadOnlyList<FileItemDto>> GetByFolderAsync(Guid userId, Guid? folderId, CancellationToken ct = default)
    {
        var files = await fileRepository.GetByFolderAsync(userId, folderId, ct);
        return files.Select(f => new FileItemDto(
            f.Id,
            f.FolderId,
            f.EncryptedName,
            f.NameNonce,
            f.EncryptedMimeType,
            f.MimeNonce,
            f.EncryptedFileKey,
            f.FileKeyNonce,
            f.ContentNonce,
            f.PlainSizeBytes,
            f.EncryptedSizeBytes,
            f.CreatedAt)).ToList();
    }

    public async Task<FileDownloadResultDto> DownloadAsync(Guid userId, Guid fileId, CancellationToken ct = default)
    {
        var file = await fileRepository.GetByIdAsync(userId, fileId, ct)
            ?? throw new NotFoundException("File not found.");

        var user = await userRepository.GetByIdAsync(userId, includeStorage: true, ct)
            ?? throw new NotFoundException("User not found.");

        var provider = storageFactory.Resolve(user.StorageProvider);
        var stream = await provider.DownloadEncryptedAsync(user, file.ExternalStorageId, ct);

        return new FileDownloadResultDto(
            stream,
            file.EncryptedSizeBytes,
            file.ContentNonce,
            file.EncryptedFileKey,
            file.FileKeyNonce);
    }

    public async Task DeleteAsync(Guid userId, Guid fileId, CancellationToken ct = default)
    {
        var file = await fileRepository.GetByIdAsync(userId, fileId, ct)
            ?? throw new NotFoundException("File not found.");

        var user = await userRepository.GetByIdAsync(userId, includeStorage: true, ct)
            ?? throw new NotFoundException("User not found.");

        var provider = storageFactory.Resolve(user.StorageProvider);
        await provider.DeleteAsync(user, file.ExternalStorageId, ct);

        fileRepository.Remove(file);
        await fileRepository.SaveChangesAsync(ct);
    }
}
