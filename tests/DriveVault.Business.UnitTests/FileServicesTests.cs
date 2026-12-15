using DriveVault.Business.Abstract;
using DriveVault.Business.Concrete;
using DriveVault.Business.DTOs.Files;
using DriveVault.Business.Exceptions;
using DriveVault.Business.Options;
using DriveVault.Business.Validation;
using DriveVault.DataAccess.Abstract;
using DriveVault.Entities.Concrete;
using DriveVault.Entities.Enums;
using NSubstitute;

namespace DriveVault.Business.UnitTests;

public class FileServicesTests
{
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();
    private readonly IFolderRepository _folderRepo = Substitute.For<IFolderRepository>();
    private readonly IFileRepository _fileRepo = Substitute.For<IFileRepository>();
    private readonly IStorageProviderFactory _storageFactory = Substitute.For<IStorageProviderFactory>();
    private readonly IStorageProvider _storageProvider = Substitute.For<IStorageProvider>();

    public FileServicesTests()
    {
        _storageFactory.Resolve(Arg.Any<StorageProviderType>()).Returns(_storageProvider);
    }

    private static UploadFileRequestDto CreateValidUploadDto(Guid? folderId = null) => new(
        FolderId: folderId,
        EncryptedName: Convert.ToBase64String(new byte[32]),
        NameNonce: Convert.ToBase64String(new byte[12]),
        EncryptedMimeType: Convert.ToBase64String(new byte[24]),
        MimeNonce: Convert.ToBase64String(new byte[12]),
        EncryptedFileKey: Convert.ToBase64String(new byte[48]),
        FileKeyNonce: Convert.ToBase64String(new byte[12]),
        ContentNonce: Convert.ToBase64String(new byte[12]),
        PlainSizeBytes: 1024);

    [Fact]
    public async Task UploadAsync_UploadsEncryptedBlob_AndPersistsMetadata()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            StorageProvider = StorageProviderType.DemoLocal,
            KdfSalt = Convert.ToBase64String(new byte[16]),
            EncryptedVaultKey = Convert.ToBase64String(new byte[48])
        };
        _userRepo.GetByIdAsync(user.Id, true, Arg.Any<CancellationToken>()).Returns(user);
        _storageProvider.UploadEncryptedAsync(user, Arg.Any<Guid>(), Arg.Any<Stream>(), 1040, Arg.Any<CancellationToken>())
            .Returns("blob-123.enc");

        var sut = new FileUploadService(
            _userRepo, _folderRepo, _fileRepo, _storageFactory,
            new UploadFileRequestValidator(),
            Microsoft.Extensions.Options.Options.Create(new LocalStorageOptions()));

        await using var stream = new MemoryStream(new byte[1040]);
        var result = await sut.UploadAsync(user.Id, CreateValidUploadDto(), stream, 1040);

        Assert.Equal(1024, result.PlainSizeBytes);
        Assert.Equal(1040, result.EncryptedSizeBytes);
        await _fileRepo.Received(1).AddAsync(Arg.Is<VaultFile>(f => f.ExternalStorageId == "blob-123.enc"), Arg.Any<CancellationToken>());
        await _fileRepo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UploadAsync_ThrowsBusinessRule_WhenVaultNotInitialized()
    {
        var user = new User { Id = Guid.NewGuid(), StorageProvider = StorageProviderType.DemoLocal };
        _userRepo.GetByIdAsync(user.Id, true, Arg.Any<CancellationToken>()).Returns(user);

        var sut = new FileUploadService(
            _userRepo, _folderRepo, _fileRepo, _storageFactory,
            new UploadFileRequestValidator(),
            Microsoft.Extensions.Options.Options.Create(new LocalStorageOptions()));

        await using var stream = new MemoryStream(new byte[64]);
        await Assert.ThrowsAsync<BusinessRuleException>(() => sut.UploadAsync(user.Id, CreateValidUploadDto(), stream, 64));
    }

    [Fact]
    public async Task UploadAsync_RejectsFilesExceedingMaxSize()
    {
        var sut = new FileUploadService(
            _userRepo, _folderRepo, _fileRepo, _storageFactory,
            new UploadFileRequestValidator(),
            Microsoft.Extensions.Options.Options.Create(new LocalStorageOptions { MaxFileSizeBytes = 1024 }));

        await using var stream = new MemoryStream(new byte[2048]);
        await Assert.ThrowsAsync<BusinessRuleException>(() => sut.UploadAsync(Guid.NewGuid(), CreateValidUploadDto(), stream, 2048));
    }

    [Fact]
    public async Task DeleteAsync_RemovesExternalBlobAndDatabaseRecord()
    {
        var user = new User { Id = Guid.NewGuid(), StorageProvider = StorageProviderType.DemoLocal };
        var file = new VaultFile { Id = Guid.NewGuid(), UserId = user.Id, ExternalStorageId = "abc.enc" };

        _fileRepo.GetByIdAsync(user.Id, file.Id, Arg.Any<CancellationToken>()).Returns(file);
        _userRepo.GetByIdAsync(user.Id, true, Arg.Any<CancellationToken>()).Returns(user);

        var sut = new FileDownloadService(_userRepo, _fileRepo, _storageFactory);
        await sut.DeleteAsync(user.Id, file.Id);

        await _storageProvider.Received(1).DeleteAsync(user, "abc.enc", Arg.Any<CancellationToken>());
        _fileRepo.Received(1).Remove(file);
        await _fileRepo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
