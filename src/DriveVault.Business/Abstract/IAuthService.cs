using DriveVault.Business.DTOs.Auth;

namespace DriveVault.Business.Abstract;

public interface IAuthService
{
    AuthConfigDto GetAuthConfig();
    Task<UserProfileDto> LoginDemoAsync(DemoLoginDto? dto, CancellationToken ct = default);
    string BuildGoogleLoginUrl();
    Task<UserProfileDto> CompleteGoogleLoginAsync(string code, string state, CancellationToken ct = default);
    Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken ct = default);
    Task<UserProfileDto> SetupVaultAsync(Guid userId, SetupVaultDto dto, CancellationToken ct = default);
    Task ChangeVaultPasswordAsync(Guid userId, ChangeVaultPasswordDto dto, CancellationToken ct = default);
}
