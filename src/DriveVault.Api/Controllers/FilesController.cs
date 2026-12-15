using DriveVault.Api.Extensions;
using DriveVault.Business.Abstract;
using DriveVault.Business.DTOs.Files;
using DriveVault.Business.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DriveVault.Api.Controllers;

[ApiController]
[Route("api/files")]
[Authorize]
public class FilesController(
    IFileUploadService fileUploadService,
    IFileDownloadService fileDownloadService) : ControllerBase
{
    public sealed class UploadFileForm
    {
        public IFormFile EncryptedFile { get; set; } = null!;
        public Guid? FolderId { get; set; }
        public string EncryptedName { get; set; } = string.Empty;
        public string NameNonce { get; set; } = string.Empty;
        public string EncryptedMimeType { get; set; } = string.Empty;
        public string MimeNonce { get; set; } = string.Empty;
        public string EncryptedFileKey { get; set; } = string.Empty;
        public string FileKeyNonce { get; set; } = string.Empty;
        public string ContentNonce { get; set; } = string.Empty;
        public long PlainSizeBytes { get; set; }
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FileItemDto>>> GetByFolder([FromQuery] Guid? folderId, CancellationToken ct)
    {
        var files = await fileDownloadService.GetByFolderAsync(User.GetUserId(), folderId, ct);
        return Ok(files);
    }

    [HttpPost("upload")]
    [RequestSizeLimit(105L * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 105L * 1024 * 1024)]
    public async Task<ActionResult<FileItemDto>> Upload([FromForm] UploadFileForm form, CancellationToken ct)
    {
        if (form.EncryptedFile is null || form.EncryptedFile.Length == 0)
            throw new BusinessRuleException("Encrypted file payload is required.");

        var metadata = new UploadFileRequestDto(
            form.FolderId,
            form.EncryptedName,
            form.NameNonce,
            form.EncryptedMimeType,
            form.MimeNonce,
            form.EncryptedFileKey,
            form.FileKeyNonce,
            form.ContentNonce,
            form.PlainSizeBytes);

        await using var stream = form.EncryptedFile.OpenReadStream();
        var result = await fileUploadService.UploadAsync(
            User.GetUserId(),
            metadata,
            stream,
            form.EncryptedFile.Length,
            ct);

        return CreatedAtAction(nameof(Download), new { id = result.Id }, result);
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var result = await fileDownloadService.DownloadAsync(User.GetUserId(), id, ct);

        Response.Headers["X-Content-Nonce"] = result.ContentNonce;
        Response.Headers["X-Encrypted-File-Key"] = result.EncryptedFileKey;
        Response.Headers["X-File-Key-Nonce"] = result.FileKeyNonce;

        return File(result.ContentStream, "application/octet-stream", enableRangeProcessing: false);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await fileDownloadService.DeleteAsync(User.GetUserId(), id, ct);
        return NoContent();
    }
}
