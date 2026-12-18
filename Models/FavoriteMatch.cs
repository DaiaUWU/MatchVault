using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace MatchVault.Models;

public class FavoriteMatch
{
    [StringLength(450)]
    public string UserId { get; set; } = string.Empty;
    public IdentityUser User { get; set; } = null!;
    public int MatchId { get; set; }
    public Match Match { get; set; } = null!;
    public DateTime AddedAt { get; set; }
}
