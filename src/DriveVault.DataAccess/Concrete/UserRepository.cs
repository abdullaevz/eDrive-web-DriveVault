using DriveVault.DataAccess.Abstract;
using DriveVault.DataAccess.Context;
using DriveVault.Entities.Concrete;
using Microsoft.EntityFrameworkCore;

namespace DriveVault.DataAccess.Concrete;

public class UserRepository(AppDbContext dbContext) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, bool includeStorage = false, CancellationToken ct = default)
    {
        IQueryable<User> query = dbContext.Users;
        if (includeStorage)
            query = query.Include(u => u.ConnectedStorage);

        return query.FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public Task<User?> GetByGoogleSubAsync(string googleSub, bool includeStorage = false, CancellationToken ct = default)
    {
        IQueryable<User> query = dbContext.Users;
        if (includeStorage)
            query = query.Include(u => u.ConnectedStorage);

        return query.FirstOrDefaultAsync(u => u.GoogleSub == googleSub, ct);
    }

    public Task<User?> GetByEmailAsync(string email, bool includeStorage = false, CancellationToken ct = default)
    {
        IQueryable<User> query = dbContext.Users;
        if (includeStorage)
            query = query.Include(u => u.ConnectedStorage);

        return query.FirstOrDefaultAsync(u => u.Email == email, ct);
    }

    public async Task AddAsync(User user, CancellationToken ct = default)
    {
        await dbContext.Users.AddAsync(user, ct);
    }

    public async Task AddConnectedStorageAsync(ConnectedStorage storage, CancellationToken ct = default)
    {
        await dbContext.ConnectedStorages.AddAsync(storage, ct);
    }

    public Task SaveChangesAsync(CancellationToken ct = default) => dbContext.SaveChangesAsync(ct);
}
