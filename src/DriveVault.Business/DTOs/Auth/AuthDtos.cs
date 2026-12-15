namespace DriveVault.Business.DTOs.Auth;

public record UserProfileDto(
    Guid Id,
    string Email,
    string DisplayName,
    string StorageProvider,
    bool HasVault,
    string? KdfSalt,
    int KdfIterations,
    string? EncryptedVaultKey,
    string? VaultKeyNonce,
    string? RecoveryEncryptedVaultKey,
    string? RecoveryKeyNonce,
    int TotalFiles,
    long TotalEncryptedBytes);

public record AuthConfigDto(bool GoogleOAuthConfigured, long MaxFileSizeBytes);

public record DemoLoginDto(string? Email, string? DisplayName);

public record SetupVaultDto(
    string KdfSalt,
    int KdfIterations,
    string EncryptedVaultKey,
    string VaultKeyNonce,
    string RecoveryEncryptedVaultKey,
    string RecoveryKeyNonce);

public record ChangeVaultPasswordDto(
    string KdfSalt,
    int KdfIterations,
    string EncryptedVaultKey,
    string VaultKeyNonce);
