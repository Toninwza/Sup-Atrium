using System.ComponentModel.DataAnnotations;
using SupalaiPavilions.Api.Models;

namespace SupalaiPavilions.Api.DTOs;

public class CreateProvisionDto
{
    [Required, MaxLength(100)]
    public string Hostname { get; set; } = string.Empty;

    [Required]
    public string InfraType { get; set; } = string.Empty; // "Cloud" | "OnPrem"

    [MaxLength(50)]
    public string InstanceSize { get; set; } = string.Empty;

    // Cloud-specific (required when InfraType == Cloud)
    public string? CloudProvider { get; set; }
    public string? Region { get; set; }

    // OnPrem-specific (required when InfraType == OnPrem)
    public string? TargetHost { get; set; }

    public bool InstallDocker { get; set; }
    public bool InstallNginx { get; set; }
    public bool InstallJenkins { get; set; }
}

public class ProvisionRequestDto
{
    public int id { get; set; }
    public string requestCode { get; set; } = string.Empty;
    public string hostname { get; set; } = string.Empty;
    public string infraType { get; set; } = string.Empty;
    public string instanceSize { get; set; } = string.Empty;
    public string status { get; set; } = string.Empty;
    public string? cloudProvider { get; set; }
    public string? region { get; set; }
    public string? targetHost { get; set; }
    public bool installDocker { get; set; }
    public bool installNginx { get; set; }
    public bool installJenkins { get; set; }
    public string submittedBy { get; set; } = string.Empty;
    public DateTime createdAt { get; set; }
    public DateTime updatedAt { get; set; }
    public List<TicketChatDto> ticketChats { get; set; } = new();
}

public class TicketChatDto
{
    public int id { get; set; }
    public string message { get; set; } = string.Empty;
    public string sender { get; set; } = string.Empty;
    public DateTime createdAt { get; set; }
}

public class ApproveProvisionDto
{
    [Required]
    public string RequestCode { get; set; } = string.Empty;

    public string? Note { get; set; }
}

public class RejectProvisionDto
{
    [Required]
    public string RequestCode { get; set; } = string.Empty;

    public string? Reason { get; set; }
}
