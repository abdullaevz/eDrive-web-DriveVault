using DriveVault.Business.Abstract;
using DriveVault.Business.Concrete;
using DriveVault.Business.Concrete.Storage;
using DriveVault.Business.Exceptions;
using DriveVault.Business.Options;
using DriveVault.Business.Validation;
using DriveVault.DataAccess.Abstract;
using DriveVault.Entities.Concrete;
using DriveVault.Entities.Enums;
using NSubstitute;

namespace DriveVault.Business.UnitTests;

public class FolderAndStorageTests
{
    [Fact]
    public async Task DeleteFolderAsync_DeletesExternalBlobsForNestedSubtreeFiles()
    {
        var userId = Guid.NewGuid();
        var rootFolderId = Guid.NewGuid();
        var childFolderId = Guid.NewGuid();

        var rootFolder = new VaultFolder { Id = rootFolderId, UserId = userId };
        var childFolder = new VaultFolder { Id = childFolderId, UserId = userId, ParentFolderId = rootFolderId };
        var user = new User { Id = userId, StorageProvider = StorageProviderType.DemoLocal };

        var folderRepo = Substitute.For<IFolderRepository>();
        var fileRepo = Substitute.For<IFileRepository>();
        var userRepo = Substitute.For<IUserRepository>();
        var storageFactory = Substitute.For<IStorageProviderFactory>();
        var storageProvider = Substitute.For<IStorageProvider>();

        folderRepo.GetByIdAsync(userId, rootFolderId, Arg.Any<CancellationToken>()).Returns(rootFolder);
        folderRepo.GetAllByUserAsync(userId, Arg.Any<CancellationToken>()).Returns(new[] { rootFolder, childFolder });
        userRepo.GetByIdAsync(userId, true, Arg.Any<CancellationToken>()).Returns(user);
        storageFactory.Resolve(StorageProviderType.DemoLocal).Returns(storageProvider);

        var nestedFile = new VaultFile { Id = Guid.NewGuid(), UserId = userId, FolderId = childFolderId, ExternalStorageId = "nested.enc" };
        fileRepo.GetByFolderIdsAsync(userId, Arg.Is<IEnumerable<Guid>>(ids => ids.Contains(rootFolderId) && ids.Contains(childFolderId)), Arg.Any<CancellationToken>())
            .Returns(new[] { nestedFile });

        var sut = new FolderService(folderRepo, fileRepo, userRepo, storageFactory, new CreateFolderValidator());
        await sut.DeleteAsync(userId, rootFolderId);

        await storageProvider.Received(1).DeleteAsync(user, "nested.enc", Arg.Any<CancellationToken>());
        folderRepo.Received(1).Remove(rootFolder);
        await folderRepo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LocalDiskStorageProvider_RoundTripsEncryptedBlob_AndRejectsPathTraversal()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"drivevault-test-{Guid.NewGuid():N}");
        try
        {
            var provider = new LocalDiskStorageProvider(
                Microsoft.Extensions.Options.Options.Create(new LocalStorageOptions { RootPath = tempDir }));

            var user = new User { Id = Guid.NewGuid() };
            var payload = new byte[] { 10, 20, 30, 40, 50 };
            var fileId = Guid.NewGuid();

            await using var uploadStream = new MemoryStream(payload);
            var externalId = await provider.UploadEncryptedAsync(user, fileId, uploadStream, payload.Length);

            await using (var downloaded = await provider.DownloadEncryptedAsync(user, externalId))
            {
                using var ms = new MemoryStream();
                await downloaded.CopyToAsync(ms);
                Assert.Equal(payload, ms.ToArray());
            }

            await Assert.ThrowsAsync<BusinessRuleException>(() => provider.DownloadEncryptedAsync(user, "../secret.txt"));

            await provider.DeleteAsync(user, externalId);
            await Assert.ThrowsAsync<NotFoundException>(() => provider.DownloadEncryptedAsync(user, externalId));
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }
}
