namespace HealthcareMarketing.Shared;

public sealed record ServiceItem(
    string Slug,
    string Title,
    string ShortDescription,
    string Description,
    string Icon,
    string Accent,
    string Duration,
    string[] Features,
    string[] Deliverables);

public sealed record PackageItem(
    string Id,
    string Name,
    string Tagline,
    int AmountPaise,
    string PriceLabel,
    string BillingText,
    string Badge,
    bool Popular,
    string[] Features);

public sealed record CaseStudy(
    string Client,
    string Specialty,
    string Location,
    string Headline,
    string Summary,
    string Accent,
    string Monogram,
    string MetricOneValue,
    string MetricOneLabel,
    string MetricTwoValue,
    string MetricTwoLabel,
    string[] Services);

public sealed record Testimonial(
    string Name,
    string Role,
    string Quote,
    string Initials,
    string Accent);

public sealed record BlogPost(
    string Slug,
    string Title,
    string Category,
    string Excerpt,
    string Author,
    string Published,
    string ReadTime,
    string Accent,
    string[] Body);

public sealed record SiteStat(string Value, string Label, string Detail);
