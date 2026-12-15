using DriveVault.Business.Abstract;
using Microsoft.AspNetCore.DataProtection;

namespace DriveVault.Business.Concrete.Security;

public class DataProtectionTokenProtector(IDataProtectionProvider provider) : ITokenProtector
{
    private readonly IDataProtector _protector = provider.CreateProtector("DriveVault.GoogleOAuth.RefreshToken.v1");

    public string Protect(string plainText) => _protector.Protect(plainText);

    public string Unprotect(string protectedText) => _protector.Unprotect(protectedText);
}
