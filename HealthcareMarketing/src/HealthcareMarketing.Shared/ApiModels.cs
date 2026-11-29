using System.ComponentModel.DataAnnotations;

namespace HealthcareMarketing.Shared;

public sealed class CreateLeadRequest
{
    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Phone, MaxLength(30)]
    public string? Phone { get; set; }

    [MaxLength(120)]
    public string? Practice { get; set; }

    [MaxLength(120)]
    public string? Service { get; set; }

    [MaxLength(2000)]
    public string? Message { get; set; }
}

public sealed record LeadResult(int Id, string Name, string Email, DateTime SubmittedAt);

public sealed record LeadRecord(
    int Id,
    string Name,
    string Email,
    string? Phone,
    string? Practice,
    string? Service,
    string? Message,
    string Status,
    DateTime SubmittedAt);

public sealed record ContentSnapshot(
    IReadOnlyList<ServiceItem> Services,
    IReadOnlyList<PackageItem> Packages,
    IReadOnlyList<CaseStudy> CaseStudies,
    IReadOnlyList<Testimonial> Testimonials,
    IReadOnlyList<BlogPost> Posts,
    IReadOnlyList<SiteStat> Stats,
    IReadOnlyList<string> Clients);
