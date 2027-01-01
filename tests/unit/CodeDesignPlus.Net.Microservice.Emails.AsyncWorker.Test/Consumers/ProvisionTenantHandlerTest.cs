using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CodeDesignPlus.Net.Core.Abstractions.Contracts;
using CodeDesignPlus.Net.Microservice.Emails.AsyncWorker.Consumers;
using CodeDesignPlus.Net.Microservice.Emails.AsyncWorker.DomainEvents;
using CodeDesignPlus.Net.Microservice.Emails.Domain;
using CodeDesignPlus.Net.Microservice.Emails.Domain.Repositories;
using CodeDesignPlus.Net.Microservice.Emails.Domain.ValueObjects;

namespace CodeDesignPlus.Net.Microservice.Emails.AsyncWorker.Test.Consumers;

/// <summary>
/// A new tenant gets a copy of each system template that still shows the images of the original.
/// </summary>
public class ProvisionTenantHandlerTest
{
    private static readonly FileAttachment Logo = new(Guid.NewGuid(), "logo.png", FileAttachment.PlatformTarget);

    [Fact]
    public async Task HandleAsync_TemplateWithAnImage_TheCopyEmbedsTheFileOfThePlatform()
    {
        // Act
        var copy = await ProvisionAsync();

        // Assert
        var file = Assert.Single(copy.Attachments);
        Assert.Equal((true, true), (file.BelongsToPlatform(), copy.Embeds(file)));
    }

    [Fact]
    public async Task HandleAsync_TheCopyIsDeleted_TheFileOfThePlatformIsNotReleased()
    {
        // Arrange
        var copy = await ProvisionAsync();

        // Act
        copy.Delete(Guid.NewGuid());

        // Assert
        Assert.Empty(copy.GetAndClearEvents().OfType<FilesReleasedDomainEvent>());
    }

    private static async Task<TemplateAggregate> ProvisionAsync()
    {
        var template = TemplateAggregate.Create(Guid.NewGuid(), "Notice", "Aviso", $"<img src=\"cid:{Logo.Id}\">", [], [Logo], "no-reply@example.com", "Example", true, null, Guid.NewGuid());

        TemplateAggregate? copy = null;
        var templates = new Mock<ITemplateRepository>();
        templates.Setup(x => x.GetSystemTemplatesAsync(It.IsAny<CancellationToken>())).ReturnsAsync([template]);
        templates.Setup(x => x.CreateAsync(It.IsAny<TemplateAggregate>(), It.IsAny<CancellationToken>())).Callback((TemplateAggregate x, CancellationToken _) => copy = x).Returns(Task.CompletedTask);

        await new ProvisionTenantHandler(templates.Object, Mock.Of<ILogger<ProvisionTenantHandler>>())
            .HandleAsync(new TenantCreatedDomainEvent(Guid.NewGuid(), "Example", new TenantLicense(), new TenantLocation(), true), CancellationToken.None);

        return copy!;
    }
}
