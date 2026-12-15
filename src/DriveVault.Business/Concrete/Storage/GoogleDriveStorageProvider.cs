using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DriveVault.Business.Abstract;
using DriveVault.Business.Exceptions;
using DriveVault.DataAccess.Abstract;
using DriveVault.Entities.Concrete;
using Microsoft.Extensions.Caching.Memory;

namespace DriveVault.Business.Concrete.Storage;

public class GoogleDriveStorageProvider(
    HttpClient httpClient,
    IGoogleOAuthClient googleOAuthClient,
    IUserRepository userRepository,
    IMemoryCache cache) : IStorageProvider
{
    private const string DriveFilesEndpoint = "https://www.googleapis.com/drive/v3/files";
    private const string DriveUploadEndpoint = "https://www.googleapis.com/upload/drive/v3/files?uploadType=multipart&fields=id";

    public async Task<string> UploadEncryptedAsync(
        User user,
        Guid vaultFileId,
        Stream encryptedContent,
        long contentLength,
        CancellationToken ct = default)
    {
        var accessToken = await GetAccessTokenForUserAsync(user, ct);
        var rootFolderId = await EnsureRootVaultFolderAsync(user, accessToken, ct);

        var metadataJson = JsonSerializer.Serialize(new
        {
            name = $"{vaultFileId:N}.enc",
            parents = new[] { rootFolderId },
            mimeType = "application/octet-stream",
            appProperties = new Dictionary<string, string>
            {
                ["app"] = "DriveVault",
                ["vaultFileId"] = vaultFileId.ToString("N")
            }
        });

        using var multipart = new MultipartContent("related");
        var metadataPart = new StringContent(metadataJson, Encoding.UTF8, "application/json");
        var mediaPart = new StreamContent(encryptedContent);
        mediaPart.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

        multipart.Add(metadataPart);
        multipart.Add(mediaPart);

        using var request = new HttpRequestMessage(HttpMethod.Post, DriveUploadEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = multipart;

        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(ct);
            throw new ExternalStorageException($"Google Drive upload failed: {err}");
        }

        var result = await response.Content.ReadFromJsonAsync<DriveFileCreatedResponse>(ct)
            ?? throw new ExternalStorageException("Google Drive returned empty upload response.");

        return result.Id;
    }

    public async Task<Stream> DownloadEncryptedAsync(User user, string externalStorageId, CancellationToken ct = default)
    {
        var accessToken = await GetAccessTokenForUserAsync(user, ct);
        var url = $"{DriveFilesEndpoint}/{Uri.EscapeDataString(externalStorageId)}?alt=media";

        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            response.Dispose();
            throw new NotFoundException("Encrypted file was not found in Google Drive (it may have been deleted manually).");
        }

        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(ct);
            response.Dispose();
            throw new ExternalStorageException($"Google Drive download failed: {err}");
        }

        return await response.Content.ReadAsStreamAsync(ct);
    }

    public async Task DeleteAsync(User user, string externalStorageId, CancellationToken ct = default)
    {
        var accessToken = await GetAccessTokenForUserAsync(user, ct);
        var url = $"{DriveFilesEndpoint}/{Uri.EscapeDataString(externalStorageId)}";

        using var request = new HttpRequestMessage(HttpMethod.Delete, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await httpClient.SendAsync(request, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return;

        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(ct);
            throw new ExternalStorageException($"Google Drive delete failed: {err}");
        }
    }

    private async Task<string> GetAccessTokenForUserAsync(User user, CancellationToken ct)
    {
        if (user.ConnectedStorage is null || string.IsNullOrEmpty(user.ConnectedStorage.ProtectedRefreshToken))
            throw new BusinessRuleException("Google Drive is not connected for this account.");

        return await googleOAuthClient.GetAccessTokenAsync(user.Id, user.ConnectedStorage.ProtectedRefreshToken, ct);
    }

    private async Task<string> EnsureRootVaultFolderAsync(User user, string accessToken, CancellationToken ct)
    {
        var cacheKey = $"google:root_folder:{user.Id}";
        if (cache.TryGetValue(cacheKey, out string? cachedFolderId) && !string.IsNullOrEmpty(cachedFolderId))
            return cachedFolderId;

        if (!string.IsNullOrEmpty(user.ConnectedStorage?.RootDriveFolderId))
        {
            cache.Set(cacheKey, user.ConnectedStorage.RootDriveFolderId, TimeSpan.FromMinutes(30));
            return user.ConnectedStorage.RootDriveFolderId;
        }

        var metadataJson = JsonSerializer.Serialize(new
        {
            name = "DriveVault (Encrypted)",
            mimeType = "application/vnd.google-apps.folder"
        });

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{DriveFilesEndpoint}?fields=id");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = new StringContent(metadataJson, Encoding.UTF8, "application/json");

        using var response = await httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            throw new ExternalStorageException("Failed to create DriveVault root folder in Google Drive.");

        var created = await response.Content.ReadFromJsonAsync<DriveFileCreatedResponse>(ct)
            ?? throw new ExternalStorageException("Empty folder creation response from Google Drive.");

        if (user.ConnectedStorage is not null)
        {
            user.ConnectedStorage.RootDriveFolderId = created.Id;
            await userRepository.SaveChangesAsync(ct);
        }

        cache.Set(cacheKey, created.Id, TimeSpan.FromMinutes(30));
        return created.Id;
    }

    private sealed class DriveFileCreatedResponse
    {
        [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
    }
}
