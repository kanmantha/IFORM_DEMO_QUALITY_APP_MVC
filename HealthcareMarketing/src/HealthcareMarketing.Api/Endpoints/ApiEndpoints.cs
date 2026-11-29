using System.Security.Cryptography;
using System.Text;
using HealthcareMarketing.Api.Data;
using HealthcareMarketing.Shared;
using Microsoft.EntityFrameworkCore;

namespace HealthcareMarketing.Api.Endpoints;

public static class ApiEndpoints
{
    public static RouteGroupBuilder MapHealthcareApi(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").WithTags("MediVantage");

        group.MapGet("/content", () => Results.Ok(ContentCatalog.Snapshot()))
            .WithSummary("All public website content");

        group.MapGet("/services", () => Results.Ok(ContentCatalog.Services));
        group.MapGet("/packages", () => Results.Ok(ContentCatalog.Packages));
        group.MapGet("/case-studies", () => Results.Ok(ContentCatalog.CaseStudies));
        group.MapGet("/testimonials", () => Results.Ok(ContentCatalog.Testimonials));
        group.MapGet("/posts", () => Results.Ok(ContentCatalog.Posts));

        group.MapPost("/leads", async (
            CreateLeadRequest request,
            AppDbContext db,
            CancellationToken cancellationToken) =>
        {
            var errors = ValidateLead(request);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var lead = new Lead
            {
                Name = request.Name.Trim(),
                Email = request.Email.Trim().ToLowerInvariant(),
                Phone = request.Phone?.Trim(),
                Practice = request.Practice?.Trim(),
                Service = request.Service?.Trim(),
                Message = request.Message?.Trim()
            };

            db.Leads.Add(lead);
            await db.SaveChangesAsync(cancellationToken);

            return Results.Created($"/api/leads/{lead.Id}",
                new LeadResult(lead.Id, lead.Name, lead.Email, lead.SubmittedAt));
        }).WithSummary("Submit a consultation enquiry");

        group.MapGet("/leads", async (
            HttpContext context,
            AppDbContext db,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            if (!IsAdmin(context, configuration))
            {
                return Results.Unauthorized();
            }

            var leads = await db.Leads
                .OrderByDescending(x => x.SubmittedAt)
                .Select(x => new LeadRecord(
                    x.Id, x.Name, x.Email, x.Phone, x.Practice, x.Service,
                    x.Message, x.Status, x.SubmittedAt))
                .ToListAsync(cancellationToken);

            return Results.Ok(leads);
        }).WithSummary("List enquiries (admin key required)");

        return group;
    }

    private static Dictionary<string, string[]> ValidateLead(CreateLeadRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            errors["name"] = ["Please enter your name."];
        }

        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
        {
            errors["email"] = ["Please enter a valid email address."];
        }

        if (!string.IsNullOrWhiteSpace(request.Message) && request.Message.Length > 2000)
        {
            errors["message"] = ["Please keep your message under 2000 characters."];
        }

        return errors;
    }

    private static bool IsAdmin(HttpContext context, IConfiguration configuration)
    {
        var expected = configuration["Admin:ApiKey"];
        if (string.IsNullOrWhiteSpace(expected))
        {
            return false;
        }

        var provided = context.Request.Headers["X-Admin-Key"].ToString();
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var providedBytes = Encoding.UTF8.GetBytes(provided);

        return providedBytes.Length == expectedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }
}
