using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupalaiPavilions.Api.Data;
using SupalaiPavilions.Api.DTOs;
using SupalaiPavilions.Api.Models;
using SupalaiPavilions.Api.Services;

namespace SupalaiPavilions.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class ProvisionController(AppDbContext db, SemaphoreClient semaphore) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, [FromQuery] string? infraType)
    {
        var query = db.ProvisionRequests
            .Include(r => r.SubmittedBy)
            .Include(r => r.TicketChats)
            .AsQueryable();

        // InfraOps see all; GeneralUser sees only their own
        if (!User.IsInRole("InfraOps"))
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            query = query.Where(r => r.SubmittedById == userId);
        }

        if (!string.IsNullOrEmpty(status) && Enum.TryParse<ProvisionStatus>(status, true, out var s))
            query = query.Where(r => r.Status == s);

        if (!string.IsNullOrEmpty(infraType) && Enum.TryParse<InfraType>(infraType, true, out var t))
            query = query.Where(r => r.InfraType == t);

        var requests = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
        return Ok(requests.Select(MapToDto));
    }

    [HttpGet("{requestCode}")]
    public async Task<IActionResult> GetByCode(string requestCode)
    {
        var request = await db.ProvisionRequests
            .Include(r => r.SubmittedBy)
            .Include(r => r.TicketChats.OrderBy(c => c.CreatedAt))
            .FirstOrDefaultAsync(r => r.RequestCode == requestCode);

        if (request is null) return NotFound();

        if (!User.IsInRole("InfraOps"))
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (request.SubmittedById != userId) return Forbid();
        }

        return Ok(MapToDto(request));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProvisionDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        // Validate infra-specific fields
        if (!Enum.TryParse<InfraType>(dto.InfraType, true, out var infraType))
            return BadRequest(new { message = "Invalid infraType. Must be 'Cloud' or 'OnPrem'." });

        if (infraType == InfraType.Cloud && string.IsNullOrEmpty(dto.CloudProvider))
            return BadRequest(new { message = "cloudProvider is required for Cloud infrastructure." });

        if (infraType == InfraType.OnPrem && string.IsNullOrEmpty(dto.TargetHost))
            return BadRequest(new { message = "targetHost is required for OnPrem infrastructure." });

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var requestCode = GenerateRequestCode();

        var request = new ProvisionRequest
        {
            RequestCode = requestCode,
            Hostname = dto.Hostname,
            InfraType = infraType,
            InstanceSize = dto.InstanceSize,
            CloudProvider = dto.CloudProvider,
            Region = dto.Region,
            TargetHost = dto.TargetHost,
            InstallDocker = dto.InstallDocker,
            InstallNginx = dto.InstallNginx,
            InstallJenkins = dto.InstallJenkins,
            SubmittedById = userId,
            Status = ProvisionStatus.Pending
        };

        db.ProvisionRequests.Add(request);
        await db.SaveChangesAsync();

        // Auto system message
        db.TicketChats.Add(new TicketChat
        {
            RequestId = request.Id,
            Message = $"Request {requestCode} submitted successfully. Awaiting InfraOps review.",
            Sender = "System"
        });
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetByCode), new { requestCode }, MapToDto(request));
    }

    [HttpPost("approve")]
    [Authorize(Roles = "InfraOps")]
    public async Task<IActionResult> Approve([FromBody] ApproveProvisionDto dto)
    {
        var request = await db.ProvisionRequests
            .Include(r => r.SubmittedBy)
            .FirstOrDefaultAsync(r => r.RequestCode == dto.RequestCode);

        if (request is null) return NotFound();
        if (request.Status != ProvisionStatus.Pending)
            return Conflict(new { message = $"Request is already {request.Status}." });

        request.Status = ProvisionStatus.Provisioning;
        request.UpdatedAt = DateTime.UtcNow;

        var approvedBy = User.FindFirstValue(ClaimTypes.Name);
        db.TicketChats.Add(new TicketChat
        {
            RequestId = request.Id,
            Message = dto.Note ?? $"Approved by {approvedBy}. Provisioning started.",
            Sender = approvedBy ?? "InfraOps"
        });

        await db.SaveChangesAsync();

        // Fire-and-forget Semaphore trigger
        _ = semaphore.TriggerProvisioningAsync(request);

        return Ok(MapToDto(request));
    }

    [HttpPost("reject")]
    [Authorize(Roles = "InfraOps")]
    public async Task<IActionResult> Reject([FromBody] RejectProvisionDto dto)
    {
        var request = await db.ProvisionRequests
            .FirstOrDefaultAsync(r => r.RequestCode == dto.RequestCode);

        if (request is null) return NotFound();
        if (request.Status != ProvisionStatus.Pending)
            return Conflict(new { message = $"Request is already {request.Status}." });

        request.Status = ProvisionStatus.Rejected;
        request.UpdatedAt = DateTime.UtcNow;

        var rejectedBy = User.FindFirstValue(ClaimTypes.Name);
        db.TicketChats.Add(new TicketChat
        {
            RequestId = request.Id,
            Message = dto.Reason ?? $"Rejected by {rejectedBy}.",
            Sender = rejectedBy ?? "InfraOps"
        });

        await db.SaveChangesAsync();
        return Ok(MapToDto(request));
    }

    [HttpPost("{requestCode}/chat")]
    public async Task<IActionResult> AddChat(string requestCode, [FromBody] TicketChatDto dto)
    {
        var request = await db.ProvisionRequests.FirstOrDefaultAsync(r => r.RequestCode == requestCode);
        if (request is null) return NotFound();

        var chat = new TicketChat
        {
            RequestId = request.Id,
            Message = dto.message,
            Sender = User.FindFirstValue(ClaimTypes.Name) ?? dto.sender
        };

        db.TicketChats.Add(chat);
        await db.SaveChangesAsync();

        return Ok(new TicketChatDto
        {
            id = chat.Id,
            message = chat.Message,
            sender = chat.Sender,
            createdAt = chat.CreatedAt
        });
    }

    private static string GenerateRequestCode()
    {
        var num = Random.Shared.Next(1000, 9999);
        var suffix = new[] { "SUP", "INF", "NET", "SEC" }[Random.Shared.Next(4)];
        return $"REQ-{num}-{suffix}";
    }

    private static ProvisionRequestDto MapToDto(ProvisionRequest r) => new()
    {
        id = r.Id,
        requestCode = r.RequestCode,
        hostname = r.Hostname,
        infraType = r.InfraType.ToString(),
        instanceSize = r.InstanceSize,
        status = r.Status.ToString(),
        cloudProvider = r.CloudProvider,
        region = r.Region,
        targetHost = r.TargetHost,
        installDocker = r.InstallDocker,
        installNginx = r.InstallNginx,
        installJenkins = r.InstallJenkins,
        submittedBy = r.SubmittedBy?.Username ?? "",
        createdAt = r.CreatedAt,
        updatedAt = r.UpdatedAt,
        ticketChats = r.TicketChats.Select(c => new TicketChatDto
        {
            id = c.Id,
            message = c.Message,
            sender = c.Sender,
            createdAt = c.CreatedAt
        }).ToList()
    };
}
