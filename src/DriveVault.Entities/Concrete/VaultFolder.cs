namespace DriveVault.Entities.Concrete;

public class VaultFolder
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid? ParentFolderId { get; set; }

    // Encrypted client-side with VaultKey (AES-256-GCM)
    public string EncryptedName { get; set; } = string.Empty;
    public string NameNonce { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public User User { get; set; } = null!;
    public VaultFolder? ParentFolder { get; set; }
    public ICollection<VaultFolder> SubFolders { get; set; } = new List<VaultFolder>();
    public ICollection<VaultFile> Files { get; set; } = new List<VaultFile>();
}
