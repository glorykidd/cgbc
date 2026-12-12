namespace cgbc.Web.Models;

public class GriefShareNote
{
    public int Id { get; set; }
    public int GriefShareInterestId { get; set; }
    public GriefShareInterest? GriefShareInterest { get; set; }
    public string Message { get; set; } = "";
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
