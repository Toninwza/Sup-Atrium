using System.ComponentModel.DataAnnotations;

namespace SupalaiPavilions.Api.Models;

public class TicketChat
{
    public int Id { get; set; }

    public int RequestId { get; set; }
    public ProvisionRequest Request { get; set; } = null!;

    [Required]
    public string Message { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Sender { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
