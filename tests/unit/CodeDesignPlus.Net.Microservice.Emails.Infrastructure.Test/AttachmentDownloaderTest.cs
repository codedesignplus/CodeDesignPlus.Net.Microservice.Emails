using System.Text;
using CodeDesignPlus.Net.File.Storage.Abstractions;
using CodeDesignPlus.Net.File.Storage.Abstractions.Providers;
using CodeDesignPlus.Net.Microservice.Emails.Domain.Models;
using CodeDesignPlus.Net.Microservice.Emails.Domain.ValueObjects;
using CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Options;
using CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Services.AttachmentDownloader;
using Xunit;
using StorageModels = CodeDesignPlus.Net.File.Storage.Abstractions.Models;

namespace CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Test;

/// <summary>
/// The files of an email are read from the container of their owner, and the ones the body shows come back as inline images.
/// </summary>
public class AttachmentDownloaderTest
{
    private const string TenantTarget = "email-templates";

    private static readonly Guid Tenant = Guid.Parse("274bb0a1-0000-0000-0000-000000000001");
    private static readonly Guid Platform = Guid.Parse("00000000-f11e-0000-0000-000000000001");
    private static readonly byte[] Content = [1, 2, 3];

    private readonly Mock<IFileStorage> storage = new();

    [Fact]
    public async Task DownloadAsync_FileShownInTheBody_IsInlineWithItsContentId()
    {
        // Arrange
        var image = new FileAttachment(Guid.NewGuid(), "logo.png", TenantTarget);
        Stored(image, Tenant);

        // Act
        var attachment = Assert.Single(await DownloadAsync(Template(Tenant, $"<img src=\"cid:{image.Id}\">", image)));

        // Assert
        Assert.Equal((true, image.Id.ToString("D"), "image/png"), (attachment.IsInline, attachment.ContentId, attachment.ContentType));
    }

    [Fact]
    public async Task DownloadAsync_FileNotShownInTheBody_IsARegularAttachment()
    {
        // Arrange
        var terms = new FileAttachment(Guid.NewGuid(), "terms.pdf", TenantTarget);
        Stored(terms, Tenant);

        // Act
        var attachment = Assert.Single(await DownloadAsync(Template(Tenant, "<p>Hola</p>", terms)));

        // Assert
        Assert.Equal((false, null), (attachment.IsInline, attachment.ContentId));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DownloadAsync_FileOfASystemTemplate_IsReadFromThePlatform(bool isTenantCopy)
    {
        // Arrange
        var image = new FileAttachment(Guid.NewGuid(), "logo.png", FileAttachment.PlatformTarget);
        Stored(image, Platform);

        // Act
        var attachments = await DownloadAsync(Template(isTenantCopy ? Tenant : null, $"<img src=\"cid:{image.Id}\">", image));

        // Assert
        Assert.Equal(Content, Assert.Single(attachments).Content);
    }

    /// <summary>
    /// The client writes the folder of the attachment: with any other folder of the platform, a tenant would read files that
    /// are not its own.
    /// </summary>
    [Theory]
    [InlineData("platform-electronic-documents")]
    [InlineData("system-email-templates/../platform-electronic-documents")]
    [InlineData("SYSTEM-EMAIL-TEMPLATES")]
    public async Task DownloadAsync_AnotherFolderOfThePlatform_IsNotReadFromThePlatform(string target)
    {
        // Arrange
        var file = new FileAttachment(Guid.NewGuid(), "invoice.pdf", target);
        Stored(file, Platform);

        // Act
        var attachments = await DownloadAsync(Template(Tenant, "<p>Hola</p>", file));

        // Assert
        Assert.Empty(attachments);
        storage.Verify(x => x.DownloadAsync(It.IsAny<string>(), It.IsAny<string>(), Platform, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("../../platform-electronic-documents/invoice.pdf")]
    [InlineData("..\\..\\platform-electronic-documents\\invoice.pdf")]
    public async Task DownloadAsync_NameThatLeavesTheFolder_IsNotRead(string name)
    {
        // Arrange
        var file = new FileAttachment(Guid.NewGuid(), name, FileAttachment.PlatformTarget);

        // Act
        var attachments = await DownloadAsync(Template(Tenant, "<p>Hola</p>", file));

        // Assert
        Assert.Empty(attachments);
        storage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DownloadAsync_FileStoredBeforeTheFolderPerFile_IsFound()
    {
        // Arrange
        var terms = new FileAttachment(Guid.NewGuid(), "terms.pdf", TenantTarget);
        storage.Setup(x => x.DownloadAsync(terms.Name, TenantTarget, Tenant, It.IsAny<CancellationToken>())).ReturnsAsync(() => Found(terms.Name));

        // Act
        var attachments = await DownloadAsync(Template(Tenant, "<p>Hola</p>", terms));

        // Assert
        Assert.Single(attachments);
    }

    [Fact]
    public async Task DownloadAsync_OneFileFails_TheOthersAreReturned()
    {
        // Arrange
        var broken = new FileAttachment(Guid.NewGuid(), "broken.pdf", TenantTarget);
        var terms = new FileAttachment(Guid.NewGuid(), "terms.pdf", TenantTarget);
        storage.Setup(x => x.DownloadAsync(broken.Name, It.IsAny<string>(), Tenant, It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("The storage is down."));
        Stored(terms, Tenant);

        // Act
        var attachments = await DownloadAsync(Template(Tenant, "<p>Hola</p>", broken, terms));

        // Assert
        Assert.Equal(terms.Name, Assert.Single(attachments).Name);
    }

    [Fact]
    public async Task DownloadAsync_FilesOfOneEmail_AreReadFromTheTenant()
    {
        // Arrange
        var statement = new FileAttachment(Guid.NewGuid(), "statement.pdf", "statements");
        Stored(statement, Tenant);

        // Act
        var attachments = await Downloader().DownloadAsync([statement], Tenant, CancellationToken.None);

        // Assert
        Assert.False(Assert.Single(attachments).IsInline);
    }

    private AttachmentDownloader Downloader() => new(storage.Object, Microsoft.Extensions.Options.Options.Create(new FileScopeOptions { PlatformContainer = Platform }), Mock.Of<ILogger<AttachmentDownloader>>());

    private Task<List<Attachment>> DownloadAsync(TemplateAggregate template) => Downloader().DownloadAsync(template, CancellationToken.None);

    private void Stored(FileAttachment file, Guid container) => storage.Setup(x => x.DownloadAsync(file.Name, $"{file.Target}/{file.Id}", container, It.IsAny<CancellationToken>())).ReturnsAsync(() => Found(file.Name));

    private static StorageModels.Response Found(string name) => new(new StorageModels.File(name), TypeProviders.AzureBlobProvider) { Success = true, Stream = new MemoryStream(Content) };

    private static TemplateAggregate Template(Guid? tenant, string html, params FileAttachment[] files) => TemplateAggregate.Create(Guid.NewGuid(), "Notice", "Aviso", Convert.ToBase64String(Encoding.UTF8.GetBytes(html)), [], [.. files], "no-reply@example.com", "Example", true, tenant, Guid.NewGuid());
}
