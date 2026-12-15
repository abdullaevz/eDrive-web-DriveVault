using DriveVault.DataAccess.Abstract;
using DriveVault.DataAccess.Context;
using DriveVault.Entities.Concrete;
using Microsoft.EntityFrameworkCore;

namespace DriveVault.DataAccess.Concrete;

public class FolderRepository(AppDbContext dbContext) : IFolderRepository
{
    public async Task<IReadOnlyList<VaultFolder>> GetAllByUserAsync(Guid userId, CancellationToken ct = default)
    {
        return await dbContext.VaultFolders
            .AsNoTracking()
            .Where(f => f.UserId == userId)
            .OrderBy(f => f.CreatedAt)
            .ToListAsync(ct);
    }

    public Task<VaultFolder?> GetByIdAsync(Guid userId, Guid folderId, CancellationToken ct = default)
    {
        return dbContext.VaultFolders
            .FirstOrDefaultAsync(f => f.UserId == userId && f.Id == folderId, ct);
    }

    public Task<bool> ExistsAsync(Guid userId, Guid folderId, CancellationToken ct = default)
    {
        return dbContext.VaultFolders
            .AsNoTracking()
            .AnyAsync(f => f.UserId == userId && f.Id == folderId, ct);
    }

    public async Task AddAsync(VaultFolder folder, CancellationToken ct = default)
    {
        await dbContext.VaultFolders.AddAsync(folder, ct);
    }

    public void Remove(VaultFolder folder) => dbContext.VaultFolders.Remove(folder);

    public Task SaveChangesAsync(CancellationToken ct = default) => dbContext.SaveChangesAsync(ct);
}
