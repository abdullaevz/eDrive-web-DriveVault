using DriveVault.Entities.Concrete;

namespace DriveVault.DataAccess.Abstract;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, bool includeStorage = false, CancellationToken ct = default);
    Task<User?> GetByGoogleSubAsync(string googleSub, bool includeStorage = false, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string email, bool includeStorage = false, CancellationToken ct = default);
    Task AddAsync(User user, CancellationToken ct = default);
    Task AddConnectedStorageAsync(ConnectedStorage storage, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
