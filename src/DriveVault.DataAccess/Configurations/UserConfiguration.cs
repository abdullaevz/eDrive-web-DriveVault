using DriveVault.Entities.Concrete;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DriveVault.DataAccess.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.GoogleSub).HasMaxLength(128);
        builder.Property(u => u.Email).IsRequired().HasMaxLength(256);
        builder.Property(u => u.DisplayName).IsRequired().HasMaxLength(200);
        builder.Property(u => u.StorageProvider).HasConversion<string>().HasMaxLength(32);

        builder.Property(u => u.KdfSalt).HasMaxLength(128);
        builder.Property(u => u.EncryptedVaultKey).HasMaxLength(512);
        builder.Property(u => u.VaultKeyNonce).HasMaxLength(64);
        builder.Property(u => u.RecoveryEncryptedVaultKey).HasMaxLength(512);
        builder.Property(u => u.RecoveryKeyNonce).HasMaxLength(64);

        builder.HasIndex(u => u.Email).IsUnique();
        builder.HasIndex(u => u.GoogleSub).IsUnique().HasFilter("\"GoogleSub\" IS NOT NULL");

        builder.Ignore(u => u.HasVault);
    }
}
