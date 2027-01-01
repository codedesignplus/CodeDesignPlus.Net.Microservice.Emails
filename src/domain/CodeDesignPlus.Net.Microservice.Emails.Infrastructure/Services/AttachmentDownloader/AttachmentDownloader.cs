using CodeDesignPlus.Net.File.Storage.Abstractions;
using CodeDesignPlus.Net.Microservice.Emails.Domain.Models;
using CodeDesignPlus.Net.Microservice.Emails.Domain.Services;
using CodeDesignPlus.Net.Microservice.Emails.Domain.ValueObjects;
using CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Options;

namespace CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Services.AttachmentDownloader;

/// <summary>
/// Reads the files of an email from the container of their owner: the tenant or, for the files of the system templates, the
/// platform.
/// </summary>
/// <param name="fileStorage">The file storage.</param>
/// <param name="options">Where the files of the platform are.</param>
/// <param name="logger">The logger.</param>
public class AttachmentDownloader(IFileStorage fileStorage, IOptions<FileScopeOptions> options, ILogger<AttachmentDownloader> logger) : IAttachmentDownloader
{
    /// <inheritdoc />
    public async Task<List<Attachment>> DownloadAsync(TemplateAggregate template, CancellationToken cancellationToken)
    {
        var result = new List<Attachment>();

        foreach (var file in template.Attachments)
        {
            // La copia de una copropiedad conserva los archivos de la plantilla global, que siguen en el contenedor de la
            // plataforma. Solo esa carpeta se lee de ahí: con cualquier otra, una copropiedad leería archivos ajenos.
            var container = file.BelongsToPlatform() ? options.Value.PlatformContainer : template.Tenant;

            var content = container is null ? null : await ReadAsync(file, container.Value, cancellationToken);

            if (content is null)
            {
                logger.LogWarning("Attachment {FileId} of template {TemplateId} was not found in {Target}", file.Id, template.Id, file.Target);
                continue;
            }

            result.Add(template.Embeds(file)
                ? Attachment.CreateInline(file.Name, content.Value.ContentType, content.Value.Bytes, file.Id)
                : Attachment.Create(file.Name, content.Value.ContentType, content.Value.Bytes));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<List<Attachment>> DownloadAsync(List<FileAttachment> files, Guid tenant, CancellationToken cancellationToken)
    {
        var result = new List<Attachment>();

        foreach (var file in files)
        {
            var content = await ReadAsync(file, tenant, cancellationToken);

            if (content is null)
            {
                logger.LogWarning("Attachment {FileId} of tenant {Tenant} was not found in {Target}", file.Id, tenant, file.Target);
                continue;
            }

            result.Add(Attachment.Create(file.Name, content.Value.ContentType, content.Value.Bytes));
        }

        return result;
    }

    private async Task<(string ContentType, byte[] Bytes)?> ReadAsync(FileAttachment file, Guid container, CancellationToken cancellationToken)
    {
        // El nombre lo escribe el cliente y forma parte de la ruta: con un separador podría salirse de la carpeta.
        if (file.Name.AsSpan().ContainsAny('/', '\\'))
        {
            return null;
        }

        try
        {
            // ms-filestorage guarda cada archivo en {target}/{id}/{nombre} (pendings/167); los adjuntos subidos antes
            // siguen en {target}/{nombre}.
            var response = await fileStorage.DownloadAsync(file.Name, $"{file.Target}/{file.Id}", container, cancellationToken);

            if (response is not { Success: true, Stream: not null })
            {
                response = await fileStorage.DownloadAsync(file.Name, file.Target, container, cancellationToken);
            }

            if (response is not { Success: true, Stream: not null })
            {
                return null;
            }

            using var content = new MemoryStream();
            await response.Stream.CopyToAsync(content, cancellationToken);

            return (response.File.ContentType, content.ToArray());
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to download attachment {Name} from {Target}", file.Name, file.Target);

            return null;
        }
    }
}
