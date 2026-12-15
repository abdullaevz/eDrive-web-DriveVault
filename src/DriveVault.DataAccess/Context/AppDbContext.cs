using DriveVault.Entities.Concrete;
using Microsoft.EntityFrameworkCore;

namespace DriveVault.DataAccess.Context;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<ConnectedStorage> ConnectedStorages => Set<ConnectedStorage>();
    public DbSet<VaultFolder> VaultFolders => Set<VaultFolder>();
    public DbSet<VaultFile> VaultFiles => Set<VaultFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
