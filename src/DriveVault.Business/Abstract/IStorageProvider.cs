using DriveVault.Entities.Concrete;
using DriveVault.Entities.Enums;

namespace DriveVault.Business.Abstract;

public interface IStorageProvider
{
    Task<string> UploadEncryptedAsync(
        User user,
        Guid vaultFileId,
        Stream encryptedContent,
        long contentLength,
        CancellationToken ct = default);

    Task<Stream> DownloadEncryptedAsync(
        User user,
        string externalStorageId,
        CancellationToken ct = default);

    Task DeleteAsync(
        User user,
        string externalStorageId,
        CancellationToken ct = default);
}

public interface IStorageProviderFactory
{
    IStorageProvider Resolve(StorageProviderType providerType);
}
