using DriveVault.Business.DTOs.Files;

namespace DriveVault.Business.Abstract;

public interface IFileUploadService
{
    Task<FileItemDto> UploadAsync(
        Guid userId,
        UploadFileRequestDto metadata,
        Stream encryptedStream,
        long encryptedSizeBytes,
        CancellationToken ct = default);
}

public interface IFileDownloadService
{
    Task<IReadOnlyList<FileItemDto>> GetByFolderAsync(Guid userId, Guid? folderId, CancellationToken ct = default);
    Task<FileDownloadResultDto> DownloadAsync(Guid userId, Guid fileId, CancellationToken ct = default);
    Task DeleteAsync(Guid userId, Guid fileId, CancellationToken ct = default);
}
