namespace DriveVault.Business.Abstract;

public interface ITokenProtector
{
    string Protect(string plainText);
    string Unprotect(string protectedText);
}

public record GoogleTokenResponse(string AccessToken, string? RefreshToken, int ExpiresInSeconds);
public record GoogleUserInfo(string Sub, string Email, string Name);

public interface IGoogleOAuthClient
{
    string CreateAuthorizationUrl();
    Task<(GoogleTokenResponse Tokens, GoogleUserInfo UserInfo)> ExchangeCodeAsync(string code, string state, CancellationToken ct = default);
    Task<string> GetAccessTokenAsync(Guid userId, string protectedRefreshToken, CancellationToken ct = default);
}
