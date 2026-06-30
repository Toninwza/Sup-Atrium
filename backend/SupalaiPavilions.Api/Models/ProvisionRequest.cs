using System.ComponentModel.DataAnnotations;

namespace SupalaiPavilions.Api.Models;

public enum InfraType
{
    Cloud,
    OnPrem
}

public enum ProvisionStatus
{
    Pending,
    Approved,
    Rejected,
    Provisioning,
    Complete,
    Failed
}

public class ProvisionRequest
{
    public int Id { get; set; }

    [Required, MaxLength(30)]
    public string RequestCode { get; set; } = string.Empty; // e.g. REQ-9421-SUP

    [Required, MaxLength(100)]
    public string Hostname { get; set; } = string.Empty;

    public InfraType InfraType { get; set; }

    [MaxLength(50)]
    public string InstanceSize { get; set; } = string.Empty;

    public ProvisionStatus Status { get; set; } = ProvisionStatus.Pending;

    // Cloud-specific
    [MaxLength(50)]
    public string? CloudProvider { get; set; }

    [MaxLength(50)]
    public string? Region { get; set; }

    // OnPrem-specific
    [MaxLength(100)]
    public string? TargetHost { get; set; }

    // Software flags
    public bool InstallDocker { get; set; }
    public bool InstallNginx { get; set; }
    public bool InstallJenkins { get; set; }

    // Relations
    public int SubmittedById { get; set; }
    public User SubmittedBy { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<TicketChat> TicketChats { get; set; } = new List<TicketChat>();
}
