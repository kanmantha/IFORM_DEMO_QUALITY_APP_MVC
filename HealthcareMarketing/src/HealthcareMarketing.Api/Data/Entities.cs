namespace HealthcareMarketing.Api.Data;

public sealed class Lead
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Practice { get; set; }
    public string? Service { get; set; }
    public string? Message { get; set; }
    public string Status { get; set; } = "New";
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
}
