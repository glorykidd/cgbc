namespace cgbc.Web.Models;

public class GriefShareInterest
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Email { get; set; }
    public string? Phone { get; set; }
    /// <summary>Preferred starting month, 1 (January) through 12 (December).</summary>
    public int PreferredMonth { get; set; }
    public DateTime SubmittedAt { get; set; }
    public bool IsRead { get; set; }
    public bool IsAcknowledged { get; set; }
    public List<GriefShareNote> Notes { get; set; } = [];

    public string PreferredMonthName => GriefShareMonths.Name(PreferredMonth);
}
