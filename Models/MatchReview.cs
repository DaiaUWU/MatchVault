using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace MatchVault.Models;

public class MatchReview
{
    public int Id { get; set; }
    public int MatchId { get; set; }
    public Match Match { get; set; } = null!;
    [Required, StringLength(450)]
    public string UserId { get; set; } = string.Empty;
    public IdentityUser User { get; set; } = null!;
    [Range(1, 10)]
    public int Score { get; set; }
    [Required, StringLength(1000, MinimumLength = 3)]
    public string Comment { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}
