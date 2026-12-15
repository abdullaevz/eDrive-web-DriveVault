using DriveVault.Entities.Concrete;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DriveVault.DataAccess.Configurations;

public class ConnectedStorageConfiguration : IEntityTypeConfiguration<ConnectedStorage>
{
    public void Configure(EntityTypeBuilder<ConnectedStorage> builder)
    {
        builder.ToTable("connected_storages");
        builder.HasKey(cs => cs.Id);

        builder.Property(cs => cs.ProtectedRefreshToken).IsRequired().HasMaxLength(2048);
        builder.Property(cs => cs.RootDriveFolderId).HasMaxLength(256);

        builder.HasIndex(cs => cs.UserId).IsUnique();

        builder.HasOne(cs => cs.User)
            .WithOne(u => u.ConnectedStorage)
            .HasForeignKey<ConnectedStorage>(cs => cs.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
