namespace DriveVault.Entities.Concrete;

public class ConnectedStorage
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    // Encrypted using ASP.NET Core Data Protection (never stored in plain text)
    public string ProtectedRefreshToken { get; set; } = string.Empty;
    public string? RootDriveFolderId { get; set; }
    public DateTimeOffset ConnectedAt { get; set; } = DateTimeOffset.UtcNow;

    public User User { get; set; } = null!;
}
