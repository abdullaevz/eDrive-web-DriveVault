using DriveVault.Business.Abstract;
using DriveVault.Entities.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace DriveVault.Business.Concrete.Storage;

public class StorageProviderFactory(IServiceProvider serviceProvider) : IStorageProviderFactory
{
    public IStorageProvider Resolve(StorageProviderType providerType) =>
        serviceProvider.GetRequiredKeyedService<IStorageProvider>(providerType);
}
