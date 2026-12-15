using DriveVault.Business.Abstract;
using DriveVault.Business.DTOs.Auth;
using DriveVault.Business.Exceptions;
using DriveVault.Business.Options;
using DriveVault.DataAccess.Abstract;
using DriveVault.Entities.Concrete;
using DriveVault.Entities.Enums;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace DriveVault.Business.Concrete;

public class AuthService(
    IUserRepository userRepository,
    IFileRepository fileRepository,
    IGoogleOAuthClient googleOAuthClient,
    ITokenProtector tokenProtector,
    IValidator<SetupVaultDto> setupVaultValidator,
    IValidator<ChangeVaultPasswordDto> changePasswordValidator,
    IOptions<GoogleAuthOptions> googleOptions,
    IOptions<LocalStorageOptions> localStorageOptions) : IAuthService
{
    public AuthConfigDto GetAuthConfig() =>
        new(googleOptions.Value.IsConfigured, localStorageOptions.Value.MaxFileSizeBytes);

    public async Task<UserProfileDto> LoginDemoAsync(DemoLoginDto? dto, CancellationToken ct = default)
    {
        var email = string.IsNullOrWhiteSpace(dto?.Email)
            ? "demo@drivevault.local"
            : dto.Email.Trim().ToLowerInvariant();

        var displayName = string.IsNullOrWhiteSpace(dto?.DisplayName)
            ? "Demo User"
            : dto.DisplayName.Trim();

        var user = await userRepository.GetByEmailAsync(email, includeStorage: false, ct);
        if (user is null)
        {
            user = new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                DisplayName = displayName,
                StorageProvider = StorageProviderType.DemoLocal,
                CreatedAt = DateTimeOffset.UtcNow
            };

            await userRepository.AddAsync(user, ct);
            await userRepository.SaveChangesAsync(ct);
        }

        return await MapProfileAsync(user, ct);
    }

    public string BuildGoogleLoginUrl() => googleOAuthClient.CreateAuthorizationUrl();

    public async Task<UserProfileDto> CompleteGoogleLoginAsync(string code, string state, CancellationToken ct = default)
    {
        var (tokens, userInfo) = await googleOAuthClient.ExchangeCodeAsync(code, state, ct);

        var user = await userRepository.GetByGoogleSubAsync(userInfo.Sub, includeStorage: true, ct)
            ?? await userRepository.GetByEmailAsync(userInfo.Email.ToLowerInvariant(), includeStorage: true, ct);

        if (user is null)
        {
            user = new User
            {
                Id = Guid.NewGuid(),
                GoogleSub = userInfo.Sub,
                Email = userInfo.Email.ToLowerInvariant(),
                DisplayName = userInfo.Name,
                StorageProvider = StorageProviderType.GoogleDrive,
                CreatedAt = DateTimeOffset.UtcNow
            };
            await userRepository.AddAsync(user, ct);
        }
        else
        {
            user.GoogleSub = userInfo.Sub;
            user.DisplayName = userInfo.Name;
            user.StorageProvider = StorageProviderType.GoogleDrive;
        }

        if (!string.IsNullOrWhiteSpace(tokens.RefreshToken))
        {
            var protectedToken = tokenProtector.Protect(tokens.RefreshToken);
            if (user.ConnectedStorage is null)
            {
                var storage = new ConnectedStorage
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    ProtectedRefreshToken = protectedToken,
                    ConnectedAt = DateTimeOffset.UtcNow
                };
                await userRepository.AddConnectedStorageAsync(storage, ct);
            }
            else
            {
                user.ConnectedStorage.ProtectedRefreshToken = protectedToken;
                user.ConnectedStorage.ConnectedAt = DateTimeOffset.UtcNow;
            }
        }
        else if (user.ConnectedStorage is null)
        {
            throw new ExternalStorageException("Google did not return a refresh token. Please revoke access and reconnect with consent.");
        }

        await userRepository.SaveChangesAsync(ct);
        return await MapProfileAsync(user, ct);
    }

    public async Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await userRepository.GetByIdAsync(userId, includeStorage: false, ct)
            ?? throw new UnauthorizedVaultException("User session is no longer valid.");

        return await MapProfileAsync(user, ct);
    }

    public async Task<UserProfileDto> SetupVaultAsync(Guid userId, SetupVaultDto dto, CancellationToken ct = default)
    {
        await setupVaultValidator.ValidateAndThrowAsync(dto, ct);

        var user = await userRepository.GetByIdAsync(userId, includeStorage: false, ct)
            ?? throw new NotFoundException("User not found.");

        if (user.HasVault)
            throw new ConflictException("Vault is already initialized for this account.");

        user.KdfSalt = dto.KdfSalt;
        user.KdfIterations = dto.KdfIterations;
        user.EncryptedVaultKey = dto.EncryptedVaultKey;
        user.VaultKeyNonce = dto.VaultKeyNonce;
        user.RecoveryEncryptedVaultKey = dto.RecoveryEncryptedVaultKey;
        user.RecoveryKeyNonce = dto.RecoveryKeyNonce;

        await userRepository.SaveChangesAsync(ct);
        return await MapProfileAsync(user, ct);
    }

    public async Task ChangeVaultPasswordAsync(Guid userId, ChangeVaultPasswordDto dto, CancellationToken ct = default)
    {
        await changePasswordValidator.ValidateAndThrowAsync(dto, ct);

        var user = await userRepository.GetByIdAsync(userId, includeStorage: false, ct)
            ?? throw new NotFoundException("User not found.");

        if (!user.HasVault)
            throw new BusinessRuleException("Vault has not been initialized yet.");

        // Envelope Encryption benefit: re-encrypt only the VaultKey, none of the stored files need re-encryption
        user.KdfSalt = dto.KdfSalt;
        user.KdfIterations = dto.KdfIterations;
        user.EncryptedVaultKey = dto.EncryptedVaultKey;
        user.VaultKeyNonce = dto.VaultKeyNonce;

        await userRepository.SaveChangesAsync(ct);
    }

    private async Task<UserProfileDto> MapProfileAsync(User user, CancellationToken ct)
    {
        var totalFiles = await fileRepository.GetFileCountAsync(user.Id, ct);
        var totalBytes = await fileRepository.GetTotalEncryptedBytesAsync(user.Id, ct);

        return new UserProfileDto(
            user.Id,
            user.Email,
            user.DisplayName,
            user.StorageProvider.ToString(),
            user.HasVault,
            user.KdfSalt,
            user.KdfIterations,
            user.EncryptedVaultKey,
            user.VaultKeyNonce,
            user.RecoveryEncryptedVaultKey,
            user.RecoveryKeyNonce,
            totalFiles,
            totalBytes);
    }
}
