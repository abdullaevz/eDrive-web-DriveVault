namespace DriveVault.Entities.Concrete;

public class VaultFile
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid? FolderId { get; set; }

    // File ID in Google Drive or file name in Demo local storage
    public string ExternalStorageId { get; set; } = string.Empty;

    // Metadata encrypted client-side with VaultKey (AES-256-GCM)
    public string EncryptedName { get; set; } = string.Empty;
    public string NameNonce { get; set; } = string.Empty;
    public string EncryptedMimeType { get; set; } = string.Empty;
    public string MimeNonce { get; set; } = string.Empty;

    // Envelope encryption: unique per-file AES-256 key wrapped with VaultKey
    public string EncryptedFileKey { get; set; } = string.Empty;
    public string FileKeyNonce { get; set; } = string.Empty;

    // AES-256-GCM nonce used to encrypt the file content bytes
    public string ContentNonce { get; set; } = string.Empty;

    public long PlainSizeBytes { get; set; }
    public long EncryptedSizeBytes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public User User { get; set; } = null!;
    public VaultFolder? Folder { get; set; }
}
