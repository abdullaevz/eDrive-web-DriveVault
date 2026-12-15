using DriveVault.Business.DTOs.Folders;

namespace DriveVault.Business.Abstract;

public interface IFolderService
{
    Task<IReadOnlyList<FolderDto>> GetAllAsync(Guid userId, CancellationToken ct = default);
    Task<FolderDto> CreateAsync(Guid userId, CreateFolderDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid userId, Guid folderId, CancellationToken ct = default);
}
