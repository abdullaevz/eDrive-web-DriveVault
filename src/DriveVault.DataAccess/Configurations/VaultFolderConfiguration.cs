using DriveVault.Entities.Concrete;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DriveVault.DataAccess.Configurations;

public class VaultFolderConfiguration : IEntityTypeConfiguration<VaultFolder>
{
    public void Configure(EntityTypeBuilder<VaultFolder> builder)
    {
        builder.ToTable("vault_folders");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.EncryptedName).IsRequired().HasMaxLength(1024);
        builder.Property(f => f.NameNonce).IsRequired().HasMaxLength(64);

        builder.HasIndex(f => new { f.UserId, f.ParentFolderId });

        builder.HasOne(f => f.User)
            .WithMany(u => u.Folders)
            .HasForeignKey(f => f.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(f => f.ParentFolder)
            .WithMany(f => f.SubFolders)
            .HasForeignKey(f => f.ParentFolderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
