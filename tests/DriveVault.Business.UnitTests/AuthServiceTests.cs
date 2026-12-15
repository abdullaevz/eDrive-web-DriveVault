using DriveVault.Business.Abstract;
using DriveVault.Business.Concrete;
using DriveVault.Business.DTOs.Auth;
using DriveVault.Business.Exceptions;
using DriveVault.Business.Options;
using DriveVault.Business.Validation;
using DriveVault.DataAccess.Abstract;
using DriveVault.Entities.Concrete;
using DriveVault.Entities.Enums;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace DriveVault.Business.UnitTests;

public class AuthServiceTests
{
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();
    private readonly IFileRepository _fileRepo = Substitute.For<IFileRepository>();
    private readonly IGoogleOAuthClient _googleClient = Substitute.For<IGoogleOAuthClient>();
    private readonly ITokenProtector _tokenProtector = Substitute.For<ITokenProtector>();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _sut = new AuthService(
            _userRepo,
            _fileRepo,
            _googleClient,
            _tokenProtector,
            new SetupVaultValidator(),
            new ChangeVaultPasswordValidator(),
            Microsoft.Extensions.Options.Options.Create(new GoogleAuthOptions()),
            Microsoft.Extensions.Options.Options.Create(new LocalStorageOptions()));
    }

    [Fact]
    public async Task LoginDemoAsync_CreatesNewDemoUser_WhenEmailDoesNotExist()
    {
        _userRepo.GetByEmailAsync("demo@drivevault.local", false, Arg.Any<CancellationToken>())
            .Returns((User?)null);

        var profile = await _sut.LoginDemoAsync(null);

        Assert.Equal("demo@drivevault.local", profile.Email);
        Assert.Equal(nameof(StorageProviderType.DemoLocal), profile.StorageProvider);
        Assert.False(profile.HasVault);
        await _userRepo.Received(1).AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
        await _userRepo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetupVaultAsync_StoresEncryptedVaultKeyMetadata_AndMarksVaultInitialized()
    {
        var user = new User { Id = Guid.NewGuid(), Email = "a@b.com", DisplayName = "Test" };
        _userRepo.GetByIdAsync(user.Id, false, Arg.Any<CancellationToken>()).Returns(user);

        var dto = new SetupVaultDto(
            KdfSalt: Convert.ToBase64String(new byte[16]),
            KdfIterations: 600_000,
            EncryptedVaultKey: Convert.ToBase64String(new byte[48]),
            VaultKeyNonce: Convert.ToBase64String(new byte[12]),
            RecoveryEncryptedVaultKey: Convert.ToBase64String(new byte[48]),
            RecoveryKeyNonce: Convert.ToBase64String(new byte[12]));

        var profile = await _sut.SetupVaultAsync(user.Id, dto);

        Assert.True(profile.HasVault);
        Assert.Equal(dto.KdfSalt, profile.KdfSalt);
        Assert.Equal(dto.EncryptedVaultKey, profile.EncryptedVaultKey);
        await _userRepo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetupVaultAsync_ThrowsConflict_WhenVaultAlreadyInitialized()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "a@b.com",
            KdfSalt = Convert.ToBase64String(new byte[16]),
            EncryptedVaultKey = Convert.ToBase64String(new byte[48])
        };
        _userRepo.GetByIdAsync(user.Id, false, Arg.Any<CancellationToken>()).Returns(user);

        var dto = new SetupVaultDto(
            Convert.ToBase64String(new byte[16]),
            600_000,
            Convert.ToBase64String(new byte[48]),
            Convert.ToBase64String(new byte[12]),
            Convert.ToBase64String(new byte[48]),
            Convert.ToBase64String(new byte[12]));

        await Assert.ThrowsAsync<ConflictException>(() => _sut.SetupVaultAsync(user.Id, dto));
    }

    [Fact]
    public async Task ChangeVaultPasswordAsync_UpdatesSaltAndWrappedKey_WithoutTouchingFiles()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "a@b.com",
            KdfSalt = Convert.ToBase64String(new byte[16]),
            EncryptedVaultKey = Convert.ToBase64String(new byte[48]),
            VaultKeyNonce = Convert.ToBase64String(new byte[12])
        };
        _userRepo.GetByIdAsync(user.Id, false, Arg.Any<CancellationToken>()).Returns(user);

        var newSalt = Convert.ToBase64String(Enumerable.Repeat((byte)7, 16).ToArray());
        var newWrapped = Convert.ToBase64String(Enumerable.Repeat((byte)9, 48).ToArray());
        var newNonce = Convert.ToBase64String(Enumerable.Repeat((byte)3, 12).ToArray());

        await _sut.ChangeVaultPasswordAsync(user.Id, new ChangeVaultPasswordDto(newSalt, 600_000, newWrapped, newNonce));

        Assert.Equal(newSalt, user.KdfSalt);
        Assert.Equal(newWrapped, user.EncryptedVaultKey);
        Assert.Equal(newNonce, user.VaultKeyNonce);
        await _userRepo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
