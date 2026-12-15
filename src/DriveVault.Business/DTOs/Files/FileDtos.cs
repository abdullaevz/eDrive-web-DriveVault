namespace DriveVault.Business.DTOs.Files;

public record FileItemDto(
    Guid Id,
    Guid? FolderId,
    string EncryptedName,
    string NameNonce,
    string EncryptedMimeType,
    string MimeNonce,
    string EncryptedFileKey,
    string FileKeyNonce,
    string ContentNonce,
    long PlainSizeBytes,
    long EncryptedSizeBytes,
    DateTimeOffset CreatedAt);

public record UploadFileRequestDto(
    Guid? FolderId,
    string EncryptedName,
    string NameNonce,
    string EncryptedMimeType,
    string MimeNonce,
    string EncryptedFileKey,
    string FileKeyNonce,
    string ContentNonce,
    long PlainSizeBytes);

public record FileDownloadResultDto(
    Stream ContentStream,
    long EncryptedSizeBytes,
    string ContentNonce,
    string EncryptedFileKey,
    string FileKeyNonce);
