using DriveVault.Entities.Concrete;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DriveVault.DataAccess.Configurations;

public class VaultFileConfiguration : IEntityTypeConfiguration<VaultFile>
{
    public void Configure(EntityTypeBuilder<VaultFile> builder)
    {
        builder.ToTable("vault_files");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.ExternalStorageId).IsRequired().HasMaxLength(512);
        builder.Property(f => f.EncryptedName).IsRequired().HasMaxLength(2048);
        builder.Property(f => f.NameNonce).IsRequired().HasMaxLength(64);
        builder.Property(f => f.EncryptedMimeType).IsRequired().HasMaxLength(512);
        builder.Property(f => f.MimeNonce).IsRequired().HasMaxLength(64);
        builder.Property(f => f.EncryptedFileKey).IsRequired().HasMaxLength(512);
        builder.Property(f => f.FileKeyNonce).IsRequired().HasMaxLength(64);
        builder.Property(f => f.ContentNonce).IsRequired().HasMaxLength(64);

        builder.HasIndex(f => new { f.UserId, f.FolderId });
        builder.HasIndex(f => f.ExternalStorageId);

        builder.HasOne(f => f.User)
            .WithMany(u => u.Files)
            .HasForeignKey(f => f.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(f => f.Folder)
            .WithMany(folder => folder.Files)
            .HasForeignKey(f => f.FolderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
