namespace CodeDesignPlus.Net.Microservice.Emails.Application.Emails.DataTransferObjects;

/// <summary>
/// An email sent on behalf of the tenant, as the history keeps it. The values of the sensitive variables of its template
/// are masked.
/// </summary>
/// <remarks>
/// Every property has a public <c>set</c>: the cache stores the detail with Newtonsoft, which only assigns public
/// setters; with private ones the detail came back empty from the second read on.
/// </remarks>
public class EmailsDto : IDtoBase
{
    /// <summary>
    /// The identifier of the email.
    /// </summary>
    /// <example>5f0c8a2e-6b1d-4c3e-9a7f-1e2d3c4b5a69</example>
    public required Guid Id { get; set; }

    /// <summary>
    /// The addresses the email was sent to.
    /// </summary>
    /// <example>["laura.gomez@gmail.com"]</example>
    public List<string> To { get; set; } = [];

    /// <summary>
    /// The addresses that received a copy.
    /// </summary>
    /// <example>["administracion@lasacacias.com.co"]</example>
    public List<string> Cc { get; set; } = [];

    /// <summary>
    /// The addresses that received a hidden copy.
    /// </summary>
    /// <example>[]</example>
    public List<string> Bcc { get; set; } = [];

    /// <summary>
    /// The subject the email was sent with.
    /// </summary>
    /// <example>Tu cuota de administración de diciembre vence el 10 de diciembre</example>
    public string Subject { get; set; } = null!;

    /// <summary>
    /// The body the email was sent with, encoded in Base64.
    /// </summary>
    /// <example>PHA+SG9sYSBMYXVyYSBHw7NtZXosIHR1IGN1b3RhIGRlIGRpY2llbWJyZSB2ZW5jZSBlbCAxMCBkZSBkaWNpZW1icmUuPC9wPg==</example>
    public string Body { get; set; } = null!;

    /// <summary>
    /// The address the email was sent from.
    /// </summary>
    /// <example>notify@excellenceforge.com</example>
    public string From { get; set; } = null!;

    /// <summary>
    /// The names of the attached files. Their content is not returned.
    /// </summary>
    /// <example>["Estado de cuenta T1-101.pdf"]</example>
    public List<string> Attachments { get; set; } = [];

    /// <summary>
    /// Whether the body is HTML.
    /// </summary>
    /// <example>true</example>
    public bool IsHtml { get; set; }

    /// <summary>
    /// The values of the variables of the template. Those of the sensitive variables are masked.
    /// </summary>
    /// <example>{"display_name":"Laura Gómez","month":"diciembre","due_date":"10 de diciembre"}</example>
    public Dictionary<string, string> Values { get; set; } = [];

    /// <summary>
    /// The code the email provider answered: <c>202</c> when it accepted the email, or its error code.
    /// </summary>
    /// <example>202</example>
    public string? Code { get; set; } = null!;

    /// <summary>
    /// Why the provider rejected the email. <c>null</c> when it accepted it.
    /// </summary>
    public string? Error { get; set; } = null!;

    /// <summary>
    /// Whether the provider accepted the email.
    /// </summary>
    /// <example>true</example>
    public bool Succeeded { get; set; }

    /// <summary>
    /// When the email was sent.
    /// </summary>
    /// <example>2026-12-01T14:30:00Z</example>
    public Instant CreatedAt { get; set; }

    /// <summary>
    /// The tenant the email was sent for.
    /// </summary>
    /// <example>17daab5e-b090-48bd-969a-a7618eb2a726</example>
    public Guid? Tenant { get; set; } = null!;
}