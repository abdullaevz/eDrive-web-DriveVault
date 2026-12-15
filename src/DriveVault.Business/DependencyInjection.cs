using DriveVault.Business.Abstract;
using DriveVault.Business.Concrete;
using DriveVault.Business.Concrete.Security;
using DriveVault.Business.Concrete.Storage;
using DriveVault.Business.Options;
using DriveVault.Business.Validation;
using DriveVault.Entities.Enums;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DriveVault.Business;

public static class DependencyInjection
{
    public static IServiceCollection AddBusiness(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<GoogleAuthOptions>()
            .Bind(configuration.GetSection(GoogleAuthOptions.SectionName));

        services.AddOptions<LocalStorageOptions>()
            .Bind(configuration.GetSection(LocalStorageOptions.SectionName));

        services.AddValidatorsFromAssemblyContaining<SetupVaultValidator>();

        // Security & OAuth HTTP clients
        services.AddSingleton<ITokenProtector, DataProtectionTokenProtector>();
        services.AddHttpClient<IGoogleOAuthClient, GoogleOAuthClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        // Storage providers registered with .NET 9 Keyed DI
        services.AddHttpClient<GoogleDriveStorageProvider>(client =>
        {
            client.Timeout = TimeSpan.FromMinutes(5);
        });
        services.AddKeyedScoped<IStorageProvider, LocalDiskStorageProvider>(StorageProviderType.DemoLocal);
        services.AddKeyedScoped<IStorageProvider>(StorageProviderType.GoogleDrive,
            (sp, _) => sp.GetRequiredService<GoogleDriveStorageProvider>());
        services.AddScoped<IStorageProviderFactory, StorageProviderFactory>();

        // Application services (SRP: upload & download separated)
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IFolderService, FolderService>();
        services.AddScoped<IFileUploadService, FileUploadService>();
        services.AddScoped<IFileDownloadService, FileDownloadService>();

        return services;
    }
}
