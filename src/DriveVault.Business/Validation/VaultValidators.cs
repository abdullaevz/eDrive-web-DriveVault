using DriveVault.Business.DTOs.Auth;
using DriveVault.Business.DTOs.Files;
using DriveVault.Business.DTOs.Folders;
using FluentValidation;

namespace DriveVault.Business.Validation;

public class SetupVaultValidator : AbstractValidator<SetupVaultDto>
{
    public SetupVaultValidator()
    {
        RuleFor(x => x.KdfSalt).NotEmpty().MaximumLength(128).Must(BeValidBase64).WithMessage("KdfSalt must be valid Base64.");
        RuleFor(x => x.KdfIterations).InclusiveBetween(100_000, 2_000_000);
        RuleFor(x => x.EncryptedVaultKey).NotEmpty().MaximumLength(512).Must(BeValidBase64).WithMessage("EncryptedVaultKey must be valid Base64.");
        RuleFor(x => x.VaultKeyNonce).NotEmpty().MaximumLength(64).Must(BeValidNonce).WithMessage("VaultKeyNonce must be 12-byte Base64.");
        RuleFor(x => x.RecoveryEncryptedVaultKey).NotEmpty().MaximumLength(512).Must(BeValidBase64).WithMessage("RecoveryEncryptedVaultKey must be valid Base64.");
        RuleFor(x => x.RecoveryKeyNonce).NotEmpty().MaximumLength(64).Must(BeValidNonce).WithMessage("RecoveryKeyNonce must be 12-byte Base64.");
    }

    internal static bool BeValidBase64(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        Span<byte> buffer = stackalloc byte[value.Length];
        return Convert.TryFromBase64String(value, buffer, out var bytesWritten) && bytesWritten > 0;
    }

    internal static bool BeValidNonce(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        Span<byte> buffer = stackalloc byte[32];
        return Convert.TryFromBase64String(value, buffer, out var bytesWritten) && bytesWritten == 12;
    }
}

public class ChangeVaultPasswordValidator : AbstractValidator<ChangeVaultPasswordDto>
{
    public ChangeVaultPasswordValidator()
    {
        RuleFor(x => x.KdfSalt).NotEmpty().MaximumLength(128).Must(SetupVaultValidator.BeValidBase64);
        RuleFor(x => x.KdfIterations).InclusiveBetween(100_000, 2_000_000);
        RuleFor(x => x.EncryptedVaultKey).NotEmpty().MaximumLength(512).Must(SetupVaultValidator.BeValidBase64);
        RuleFor(x => x.VaultKeyNonce).NotEmpty().MaximumLength(64).Must(SetupVaultValidator.BeValidNonce);
    }
}

public class CreateFolderValidator : AbstractValidator<CreateFolderDto>
{
    public CreateFolderValidator()
    {
        RuleFor(x => x.EncryptedName).NotEmpty().MaximumLength(1024).Must(SetupVaultValidator.BeValidBase64);
        RuleFor(x => x.NameNonce).NotEmpty().MaximumLength(64).Must(SetupVaultValidator.BeValidNonce);
    }
}

public class UploadFileRequestValidator : AbstractValidator<UploadFileRequestDto>
{
    public UploadFileRequestValidator()
    {
        RuleFor(x => x.EncryptedName).NotEmpty().MaximumLength(2048).Must(SetupVaultValidator.BeValidBase64);
        RuleFor(x => x.NameNonce).NotEmpty().MaximumLength(64).Must(SetupVaultValidator.BeValidNonce);
        RuleFor(x => x.EncryptedMimeType).NotEmpty().MaximumLength(512).Must(SetupVaultValidator.BeValidBase64);
        RuleFor(x => x.MimeNonce).NotEmpty().MaximumLength(64).Must(SetupVaultValidator.BeValidNonce);
        RuleFor(x => x.EncryptedFileKey).NotEmpty().MaximumLength(512).Must(SetupVaultValidator.BeValidBase64);
        RuleFor(x => x.FileKeyNonce).NotEmpty().MaximumLength(64).Must(SetupVaultValidator.BeValidNonce);
        RuleFor(x => x.ContentNonce).NotEmpty().MaximumLength(64).Must(SetupVaultValidator.BeValidNonce);
        RuleFor(x => x.PlainSizeBytes).GreaterThanOrEqualTo(0);
    }
}
