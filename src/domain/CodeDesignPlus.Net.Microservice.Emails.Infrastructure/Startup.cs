using CodeDesignPlus.Net.AI.Extensions;
using CodeDesignPlus.Net.File.Storage.Extensions;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure.Services.GraphClient;
using CodeDesignPlus.Net.Microservice.Emails.Domain.Services;
using CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Options;
using CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Seeds;
using CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Services.EmailSender;
using CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Services.AttachmentDownloader;
using CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Services.PdfGenerator;

namespace CodeDesignPlus.Net.Microservice.Emails.Infrastructure
{
    public class Startup : IStartup
    {
        public void Initialize(IServiceCollection services, IConfiguration configuration)
        {
            var section = configuration.GetRequiredSection(EmailOptions.Section);

            services.AddOptions<EmailOptions>()
                .Bind(section)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddOptions<PdfGeneratorOptions>()
                .Bind(configuration.GetSection(PdfGeneratorOptions.Section))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddOptions<FileScopeOptions>()
                .Bind(configuration.GetSection(FileScopeOptions.Section))
                .Validate(x => x.PlatformContainer != Guid.Empty, "FileScope:PlatformContainer is required: the storage refuses an empty container.")
                .ValidateOnStart();

            services.AddScoped<IGraphClient, GraphClient>();
            services.AddScoped<IEmailSender, EmailSender>();
            services.AddScoped<IAttachmentDownloader, AttachmentDownloader>();

            // SINGLETON A PROPOSITO, y es la mitad del arreglo. Como Scoped, cada peticion
            // arrancaba su propio Chromium y el pod moria por OOM. El navegador se comparte; lo
            // que se crea por peticion es la pestaña.
            services.AddSingleton<IPdfGenerator, PdfGenerator>();
            services.AddFileStorage(configuration);
            services.AddAI(configuration);
            services.AddHostedService<SystemTemplateSeedService>();
        }
    }
}
