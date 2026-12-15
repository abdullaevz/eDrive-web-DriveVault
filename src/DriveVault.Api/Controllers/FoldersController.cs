using DriveVault.Api.Extensions;
using DriveVault.Business.Abstract;
using DriveVault.Business.DTOs.Folders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DriveVault.Api.Controllers;

[ApiController]
[Route("api/folders")]
[Authorize]
public class FoldersController(IFolderService folderService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FolderDto>>> GetAll(CancellationToken ct)
    {
        var folders = await folderService.GetAllAsync(User.GetUserId(), ct);
        return Ok(folders);
    }

    [HttpPost]
    public async Task<ActionResult<FolderDto>> Create([FromBody] CreateFolderDto dto, CancellationToken ct)
    {
        var created = await folderService.CreateAsync(User.GetUserId(), dto, ct);
        return CreatedAtAction(nameof(GetAll), new { id = created.Id }, created);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await folderService.DeleteAsync(User.GetUserId(), id, ct);
        return NoContent();
    }
}
