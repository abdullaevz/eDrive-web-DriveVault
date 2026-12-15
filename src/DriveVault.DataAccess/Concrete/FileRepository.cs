using DriveVault.DataAccess.Abstract;
using DriveVault.DataAccess.Context;
using DriveVault.Entities.Concrete;
using Microsoft.EntityFrameworkCore;

namespace DriveVault.DataAccess.Concrete;

public class FileRepository(AppDbContext dbContext) : IFileRepository
{
    public async Task<IReadOnlyList<VaultFile>> GetByFolderAsync(Guid userId, Guid? folderId, CancellationToken ct = default)
    {
        return await dbContext.VaultFiles
            .AsNoTracking()
            .Where(f => f.UserId == userId && f.FolderId == folderId)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<VaultFile>> GetByFolderIdsAsync(Guid userId, IEnumerable<Guid> folderIds, CancellationToken ct = default)
    {
        var ids = folderIds.ToList();
        return await dbContext.VaultFiles
            .AsNoTracking()
            .Where(f => f.UserId == userId && f.FolderId.HasValue && ids.Contains(f.FolderId.Value))
            .ToListAsync(ct);
    }

    public Task<VaultFile?> GetByIdAsync(Guid userId, Guid fileId, CancellationToken ct = default)
    {
        return dbContext.VaultFiles
            .FirstOrDefaultAsync(f => f.UserId == userId && f.Id == fileId, ct);
    }

    public async Task<long> GetTotalEncryptedBytesAsync(Guid userId, CancellationToken ct = default)
    {
        return await dbContext.VaultFiles
            .AsNoTracking()
            .Where(f => f.UserId == userId)
            .SumAsync(f => (long?)f.EncryptedSizeBytes, ct) ?? 0L;
    }

    public Task<int> GetFileCountAsync(Guid userId, CancellationToken ct = default)
    {
        return dbContext.VaultFiles
            .AsNoTracking()
            .CountAsync(f => f.UserId == userId, ct);
    }

    public async Task AddAsync(VaultFile file, CancellationToken ct = default)
    {
        await dbContext.VaultFiles.AddAsync(file, ct);
    }

    public void Remove(VaultFile file) => dbContext.VaultFiles.Remove(file);

    public Task SaveChangesAsync(CancellationToken ct = default) => dbContext.SaveChangesAsync(ct);
}
