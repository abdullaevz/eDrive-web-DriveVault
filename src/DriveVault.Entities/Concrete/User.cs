using DriveVault.Entities.Enums;

namespace DriveVault.Entities.Concrete;

public class User
{
    public Guid Id { get; set; }
    public string? GoogleSub { get; set; }
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public StorageProviderType StorageProvider { get; set; }

    // Zero-Knowledge Vault key metadata (Master Password and raw VaultKey never reach the server)
    public string? KdfSalt { get; set; }
    public int KdfIterations { get; set; } = 600_000;
    public string? EncryptedVaultKey { get; set; }
    public string? VaultKeyNonce { get; set; }
    public string? RecoveryEncryptedVaultKey { get; set; }
    public string? RecoveryKeyNonce { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ConnectedStorage? ConnectedStorage { get; set; }
    public ICollection<VaultFolder> Folders { get; set; } = new List<VaultFolder>();
    public ICollection<VaultFile> Files { get; set; } = new List<VaultFile>();

    public bool HasVault => !string.IsNullOrEmpty(EncryptedVaultKey) && !string.IsNullOrEmpty(KdfSalt);
}
