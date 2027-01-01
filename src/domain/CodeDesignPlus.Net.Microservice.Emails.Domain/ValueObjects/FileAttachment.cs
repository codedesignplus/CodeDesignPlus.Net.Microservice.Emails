namespace CodeDesignPlus.Net.Microservice.Emails.Domain.ValueObjects;

/// <summary>
/// A file of the file storage that a template or an email carries.
/// </summary>
public sealed partial class FileAttachment
{
    /// <summary>
    /// The folder the files of the system templates are uploaded to. The file storage keeps it in the space of the platform,
    /// not in the one of a tenant.
    /// </summary>
    public const string PlatformTarget = "system-email-templates";

    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string Target { get; private set; } = null!;

    public FileAttachment(Guid id, string name, string target)
    {
        DomainGuard.GuidIsEmpty(id, Errors.FileAttachmentIdIsInvalid);
        DomainGuard.IsNullOrEmpty(name, Errors.FileAttachmentNameIsInvalid);
        DomainGuard.IsNullOrEmpty(target, Errors.FileAttachmentTargetIsInvalid);

        Id = id;
        Name = name;
        Target = target;
    }

    /// <summary>
    /// Whether the file belongs to the platform: it is the one of a system template, also when a tenant copy references it.
    /// </summary>
    /// <returns><see langword="true"/> when the file is in <see cref="PlatformTarget"/>.</returns>
    public bool BelongsToPlatform() => string.Equals(Target, PlatformTarget, StringComparison.Ordinal);
}
