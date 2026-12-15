using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using DriveVault.Business.Abstract;
using DriveVault.Business.Exceptions;
using DriveVault.Business.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace DriveVault.Business.Concrete.Security;

public class GoogleOAuthClient(
    HttpClient httpClient,
    IMemoryCache cache,
    ITokenProtector tokenProtector,
    IOptions<GoogleAuthOptions> options) : IGoogleOAuthClient
{
    private const string AuthEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
    private const string TokenEndpoint = "https://oauth2.googleapis.com/token";
    private const string UserInfoEndpoint = "https://openidconnect.googleapis.com/v1/userinfo";
    private const string Scopes = "openid email profile https://www.googleapis.com/auth/drive.file";

    private readonly GoogleAuthOptions _options = options.Value;

    public string CreateAuthorizationUrl()
    {
        EnsureConfigured();

        var state = Base64UrlEncode(RandomNumberGenerator.GetBytes(24));
        var codeVerifier = Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var codeChallenge = Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(codeVerifier)));

        // Store PKCE verifier & anti-CSRF state in IMemoryCache for 5 minutes
        cache.Set(GetStateCacheKey(state), codeVerifier, TimeSpan.FromMinutes(5));

        var redirectUri = BuildRedirectUri();
        var query = new Dictionary<string, string>
        {
            ["client_id"] = _options.ClientId,
            ["redirect_uri"] = redirectUri,
            ["response_type"] = "code",
            ["scope"] = Scopes,
            ["access_type"] = "offline",
            ["prompt"] = "consent",
            ["state"] = state,
            ["code_challenge"] = codeChallenge,
            ["code_challenge_method"] = "S256"
        };

        var qs = string.Join("&", query.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value)}"));
        return $"{AuthEndpoint}?{qs}";
    }

    public async Task<(GoogleTokenResponse Tokens, GoogleUserInfo UserInfo)> ExchangeCodeAsync(
        string code,
        string state,
        CancellationToken ct = default)
    {
        EnsureConfigured();

        var cacheKey = GetStateCacheKey(state);
        if (!cache.TryGetValue(cacheKey, out string? codeVerifier) || string.IsNullOrEmpty(codeVerifier))
            throw new UnauthorizedVaultException("Invalid or expired OAuth state.");

        cache.Remove(cacheKey);

        using var tokenRequest = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret,
            ["code"] = code,
            ["code_verifier"] = codeVerifier,
            ["grant_type"] = "authorization_code",
            ["redirect_uri"] = BuildRedirectUri()
        });

        using var tokenHttpResponse = await httpClient.PostAsync(TokenEndpoint, tokenRequest, ct);
        if (!tokenHttpResponse.IsSuccessStatusCode)
        {
            var err = await tokenHttpResponse.Content.ReadAsStringAsync(ct);
            throw new ExternalStorageException($"Google OAuth token exchange failed: {err}");
        }

        var tokenPayload = await tokenHttpResponse.Content.ReadFromJsonAsync<GoogleTokenPayload>(ct)
            ?? throw new ExternalStorageException("Empty token response from Google.");

        using var userInfoReq = new HttpRequestMessage(HttpMethod.Get, UserInfoEndpoint);
        userInfoReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenPayload.AccessToken);

        using var userInfoRes = await httpClient.SendAsync(userInfoReq, ct);
        if (!userInfoRes.IsSuccessStatusCode)
            throw new ExternalStorageException("Failed to fetch Google user profile.");

        var userPayload = await userInfoRes.Content.ReadFromJsonAsync<GoogleUserPayload>(ct)
            ?? throw new ExternalStorageException("Empty user profile from Google.");

        var tokens = new GoogleTokenResponse(tokenPayload.AccessToken, tokenPayload.RefreshToken, tokenPayload.ExpiresIn);
        var userInfo = new GoogleUserInfo(userPayload.Sub, userPayload.Email, userPayload.Name ?? userPayload.Email);
        return (tokens, userInfo);
    }

    public async Task<string> GetAccessTokenAsync(Guid userId, string protectedRefreshToken, CancellationToken ct = default)
    {
        EnsureConfigured();

        var cacheKey = $"google:access_token:{userId}";
        if (cache.TryGetValue(cacheKey, out string? cachedToken) && !string.IsNullOrEmpty(cachedToken))
            return cachedToken;

        var refreshToken = tokenProtector.Unprotect(protectedRefreshToken);

        using var refreshReq = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret,
            ["refresh_token"] = refreshToken,
            ["grant_type"] = "refresh_token"
        });

        using var response = await httpClient.PostAsync(TokenEndpoint, refreshReq, ct);
        if (!response.IsSuccessStatusCode)
            throw new ExternalStorageException("Failed to refresh Google Drive access token. Please reconnect your Google account.");

        var payload = await response.Content.ReadFromJsonAsync<GoogleTokenPayload>(ct)
            ?? throw new ExternalStorageException("Empty refresh token response from Google.");

        // Cache access token slightly below its actual lifetime (typically 3600s -> ~55 min)
        var ttlSeconds = Math.Max(60, payload.ExpiresIn - 300);
        cache.Set(cacheKey, payload.AccessToken, TimeSpan.FromSeconds(ttlSeconds));
        return payload.AccessToken;
    }

    private string BuildRedirectUri() => $"{_options.PublicBaseUrl.TrimEnd('/')}/api/auth/google/callback";

    private static string GetStateCacheKey(string state) => $"google:oauth_state:{state}";

    private void EnsureConfigured()
    {
        if (!_options.IsConfigured)
            throw new BusinessRuleException("Google OAuth is not configured on the server. Use Demo Mode or configure GoogleAuth:ClientId and ClientSecret.");
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private sealed class GoogleTokenPayload
    {
        [JsonPropertyName("access_token")] public string AccessToken { get; set; } = string.Empty;
        [JsonPropertyName("refresh_token")] public string? RefreshToken { get; set; }
        [JsonPropertyName("expires_in")] public int ExpiresIn { get; set; } = 3600;
    }

    private sealed class GoogleUserPayload
    {
        [JsonPropertyName("sub")] public string Sub { get; set; } = string.Empty;
        [JsonPropertyName("email")] public string Email { get; set; } = string.Empty;
        [JsonPropertyName("name")] public string? Name { get; set; }
    }
}
