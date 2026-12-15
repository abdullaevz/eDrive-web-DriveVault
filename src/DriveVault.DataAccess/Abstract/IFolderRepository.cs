using DriveVault.Entities.Concrete;

namespace DriveVault.DataAccess.Abstract;

public interface IFolderRepository
{
    Task<IReadOnlyList<VaultFolder>> GetAllByUserAsync(Guid userId, CancellationToken ct = default);
    Task<VaultFolder?> GetByIdAsync(Guid userId, Guid folderId, CancellationToken ct = default);
    Task<bool> ExistsAsync(Guid userId, Guid folderId, CancellationToken ct = default);
    Task AddAsync(VaultFolder folder, CancellationToken ct = default);
    void Remove(VaultFolder folder);
    Task SaveChangesAsync(CancellationToken ct = default);
}
