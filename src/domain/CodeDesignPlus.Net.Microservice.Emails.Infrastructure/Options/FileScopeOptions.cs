namespace CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Options;

/// <summary>
/// Where the file storage keeps the files of the platform. Same section and value as the file storage microservice.
/// </summary>
public class FileScopeOptions
{
    /// <summary>
    /// The configuration section name.
    /// </summary>
    public const string Section = "FileScope";

    /// <summary>
    /// Gets or sets the container of the files that belong to no tenant. The storage rejects an empty one.
    /// </summary>
    public Guid PlatformContainer { get; set; }
}
