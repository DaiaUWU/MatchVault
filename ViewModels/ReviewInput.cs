using System.ComponentModel.DataAnnotations;

namespace MatchVault.ViewModels;

public sealed class ReviewInput
{
    public int MatchId { get; set; }
    [Range(1, 10)]
    public int Score { get; set; } = 8;
    [Required, StringLength(1000, MinimumLength = 3)]
    public string Comment { get; set; } = string.Empty;
}
