using System.ComponentModel.DataAnnotations;

namespace SupalaiPavilions.Api.Models;

public enum UserRole
{
    GeneralUser,
    InfraOps
}

public class User
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.GeneralUser;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ProvisionRequest> ProvisionRequests { get; set; } = new List<ProvisionRequest>();
}
