using DriveVault.Business.Abstract;
using DriveVault.Business.DTOs.Files;
using DriveVault.Business.Exceptions;
using DriveVault.Business.Options;
using DriveVault.DataAccess.Abstract;
using DriveVault.Entities.Concrete;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace DriveVault.Business.Concrete;

public class FileUploadService(
    IUserRepository userRepository,
    IFolderRepository folderRepository,
    IFileRepository fileRepository,
    IStorageProviderFactory storageFactory,
    IValidator<UploadFileRequestDto> validator,
    IOptions<LocalStorageOptions> storageOptions) : IFileUploadService
{
    public async Task<FileItemDto> UploadAsync(
        Guid userId,
        UploadFileRequestDto metadata,
        Stream encryptedStream,
        long encryptedSizeBytes,
        CancellationToken ct = default)
    {
        await validator.ValidateAndThrowAsync(metadata, ct);

        if (encryptedSizeBytes <= 0)
            throw new BusinessRuleException("Encrypted file payload cannot be empty.");

        if (encryptedSizeBytes > storageOptions.Value.MaxFileSizeBytes)
            throw new BusinessRuleException($"File exceeds the maximum allowed limit of {storageOptions.Value.MaxFileSizeBytes / (1024 * 1024)} MB.");

        var user = await userRepository.GetByIdAsync(userId, includeStorage: true, ct)
            ?? throw new NotFoundException("User not found.");

        if (!user.HasVault)
            throw new BusinessRuleException("Vault must be initialized before uploading files.");

        if (metadata.FolderId.HasValue)
        {
            var folderExists = await folderRepository.ExistsAsync(userId, metadata.FolderId.Value, ct);
            if (!folderExists)
                throw new NotFoundException("Target folder not found.");
        }

        var vaultFileId = Guid.NewGuid();
        var provider = storageFactory.Resolve(user.StorageProvider);

        var externalStorageId = await provider.UploadEncryptedAsync(
            user,
            vaultFileId,
            encryptedStream,
            encryptedSizeBytes,
            ct);

        var entity = new VaultFile
        {
            Id = vaultFileId,
            UserId = userId,
            FolderId = metadata.FolderId,
            ExternalStorageId = externalStorageId,
            EncryptedName = metadata.EncryptedName,
            NameNonce = metadata.NameNonce,
            EncryptedMimeType = metadata.EncryptedMimeType,
            MimeNonce = metadata.MimeNonce,
            EncryptedFileKey = metadata.EncryptedFileKey,
            FileKeyNonce = metadata.FileKeyNonce,
            ContentNonce = metadata.ContentNonce,
            PlainSizeBytes = metadata.PlainSizeBytes,
            EncryptedSizeBytes = encryptedSizeBytes,
            CreatedAt = DateTimeOffset.UtcNow
        };

        try
        {
            await fileRepository.AddAsync(entity, ct);
            await fileRepository.SaveChangesAsync(ct);
        }
        catch
        {
            // Clean up orphaned blob if DB write fails
            await provider.DeleteAsync(user, externalStorageId, CancellationToken.None);
            throw;
        }

        return new FileItemDto(
            entity.Id,
            entity.FolderId,
            entity.EncryptedName,
            entity.NameNonce,
            entity.EncryptedMimeType,
            entity.MimeNonce,
            entity.EncryptedFileKey,
            entity.FileKeyNonce,
            entity.ContentNonce,
            entity.PlainSizeBytes,
            entity.EncryptedSizeBytes,
            entity.CreatedAt);
    }
}
