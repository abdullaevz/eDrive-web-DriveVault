namespace DriveVault.Business.DTOs.Folders;

public record FolderDto(
    Guid Id,
    Guid? ParentFolderId,
    string EncryptedName,
    string NameNonce,
    DateTimeOffset CreatedAt);

public record CreateFolderDto(
    Guid? ParentFolderId,
    string EncryptedName,
    string NameNonce);
