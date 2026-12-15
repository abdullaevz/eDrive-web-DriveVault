using DriveVault.Business.Abstract;
using DriveVault.Business.DTOs.Folders;
using DriveVault.Business.Exceptions;
using DriveVault.DataAccess.Abstract;
using DriveVault.Entities.Concrete;
using FluentValidation;

namespace DriveVault.Business.Concrete;

public class FolderService(
    IFolderRepository folderRepository,
    IFileRepository fileRepository,
    IUserRepository userRepository,
    IStorageProviderFactory storageFactory,
    IValidator<CreateFolderDto> createFolderValidator) : IFolderService
{
    public async Task<IReadOnlyList<FolderDto>> GetAllAsync(Guid userId, CancellationToken ct = default)
    {
        var folders = await folderRepository.GetAllByUserAsync(userId, ct);
        return folders
            .Select(f => new FolderDto(f.Id, f.ParentFolderId, f.EncryptedName, f.NameNonce, f.CreatedAt))
            .ToList();
    }

    public async Task<FolderDto> CreateAsync(Guid userId, CreateFolderDto dto, CancellationToken ct = default)
    {
        await createFolderValidator.ValidateAndThrowAsync(dto, ct);

        if (dto.ParentFolderId.HasValue)
        {
            var parentExists = await folderRepository.ExistsAsync(userId, dto.ParentFolderId.Value, ct);
            if (!parentExists)
                throw new NotFoundException("Parent folder not found.");
        }

        var folder = new VaultFolder
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ParentFolderId = dto.ParentFolderId,
            EncryptedName = dto.EncryptedName,
            NameNonce = dto.NameNonce,
            CreatedAt = DateTimeOffset.UtcNow
        };

        await folderRepository.AddAsync(folder, ct);
        await folderRepository.SaveChangesAsync(ct);

        return new FolderDto(folder.Id, folder.ParentFolderId, folder.EncryptedName, folder.NameNonce, folder.CreatedAt);
    }

    public async Task DeleteAsync(Guid userId, Guid folderId, CancellationToken ct = default)
    {
        var folder = await folderRepository.GetByIdAsync(userId, folderId, ct)
            ?? throw new NotFoundException("Folder not found.");

        var user = await userRepository.GetByIdAsync(userId, includeStorage: true, ct)
            ?? throw new NotFoundException("User not found.");

        // Collect the folder and all nested descendant folders so their external encrypted blobs are deleted too
        var allFolders = await folderRepository.GetAllByUserAsync(userId, ct);
        var subtreeIds = CollectSubtreeIds(folderId, allFolders);

        var filesToDelete = await fileRepository.GetByFolderIdsAsync(userId, subtreeIds, ct);
        if (filesToDelete.Count > 0)
        {
            var provider = storageFactory.Resolve(user.StorageProvider);
            foreach (var file in filesToDelete)
            {
                await provider.DeleteAsync(user, file.ExternalStorageId, ct);
            }
        }

        folderRepository.Remove(folder);
        await folderRepository.SaveChangesAsync(ct);
    }

    private static HashSet<Guid> CollectSubtreeIds(Guid rootId, IReadOnlyList<VaultFolder> allFolders)
    {
        var childrenLookup = allFolders
            .Where(f => f.ParentFolderId.HasValue)
            .GroupBy(f => f.ParentFolderId!.Value)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToList());

        var result = new HashSet<Guid> { rootId };
        var queue = new Queue<Guid>();
        queue.Enqueue(rootId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (!childrenLookup.TryGetValue(current, out var children)) continue;

            foreach (var childId in children)
            {
                if (result.Add(childId))
                    queue.Enqueue(childId);
            }
        }

        return result;
    }
}
