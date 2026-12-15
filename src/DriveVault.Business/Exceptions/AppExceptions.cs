namespace DriveVault.Business.Exceptions;

public abstract class AppException(string message, int statusCode, string errorCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string ErrorCode { get; } = errorCode;
}

public class NotFoundException(string message) : AppException(message, 404, "not_found");

public class BusinessRuleException(string message) : AppException(message, 400, "business_rule_violation");

public class ConflictException(string message) : AppException(message, 409, "conflict");

public class UnauthorizedVaultException(string message) : AppException(message, 401, "unauthorized");

public class ExternalStorageException(string message) : AppException(message, 502, "external_storage_error");
