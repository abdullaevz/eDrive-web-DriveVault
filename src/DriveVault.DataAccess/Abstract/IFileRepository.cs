using DriveVault.Entities.Concrete;

namespace DriveVault.DataAccess.Abstract;

public interface IFileRepository
{
    Task<IReadOnlyList<VaultFile>> GetByFolderAsync(Guid userId, Guid? folderId, CancellationToken ct = default);
    Task<IReadOnlyList<VaultFile>> GetByFolderIdsAsync(Guid userId, IEnumerable<Guid> folderIds, CancellationToken ct = default);
    Task<VaultFile?> GetByIdAsync(Guid userId, Guid fileId, CancellationToken ct = default);
    Task<long> GetTotalEncryptedBytesAsync(Guid userId, CancellationToken ct = default);
    Task<int> GetFileCountAsync(Guid userId, CancellationToken ct = default);
    Task AddAsync(VaultFile file, CancellationToken ct = default);
    void Remove(VaultFile file);
    Task SaveChangesAsync(CancellationToken ct = default);
}
