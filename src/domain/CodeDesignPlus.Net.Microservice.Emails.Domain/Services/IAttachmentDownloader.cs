using CodeDesignPlus.Net.Microservice.Emails.Domain.Models;
using CodeDesignPlus.Net.Microservice.Emails.Domain.ValueObjects;

namespace CodeDesignPlus.Net.Microservice.Emails.Domain.Services;

/// <summary>
/// Reads from the file storage the files an email carries.
/// </summary>
public interface IAttachmentDownloader
{
    /// <summary>
    /// Downloads the files of a template. The ones its body shows as <c>cid:{id}</c> come back as inline images.
    /// </summary>
    /// <param name="template">The template whose files are read.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The files that could be read; the others are logged and left out.</returns>
    Task<List<Attachment>> DownloadAsync(TemplateAggregate template, CancellationToken cancellationToken);

    /// <summary>
    /// Downloads the files a tenant adds to one email.
    /// </summary>
    /// <param name="files">The files to read.</param>
    /// <param name="tenant">The tenant that owns them.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The files that could be read; the others are logged and left out.</returns>
    Task<List<Attachment>> DownloadAsync(List<FileAttachment> files, Guid tenant, CancellationToken cancellationToken);
}
