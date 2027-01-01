using Newtonsoft.Json.Linq;
using CodeDesignPlus.Net.Microservice.Emails.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Seeds;
using Xunit;

namespace CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Test;

/// <summary>
/// La semilla de plantillas del sistema trae una plantilla genérica de avisos: el asunto y el contenido los pone quien
/// envía, así que cualquier micro puede mandar un aviso por correo sin que este tenga una plantilla suya.
/// </summary>
public class SystemTemplatesSeedTest
{
    [Fact]
    public void Seed_NoticeTemplate_TakesSubjectAndContentFromTheSender()
    {
        // Arrange
        var resource = typeof(SystemTemplateSeedService).Assembly.GetManifestResourceNames().Single(x => x.EndsWith("system-templates.json", StringComparison.Ordinal));
        using var stream = typeof(SystemTemplateSeedService).Assembly.GetManifestResourceStream(resource)!;

        // Act
        using var reader = new StreamReader(stream);
        var notice = JArray.Parse(reader.ReadToEnd()).Single(x => x["name"]!.Value<string>() == "Notice");

        // Assert
        Assert.Equal(("{{subject}}", true), (notice["subject"]!.Value<string>(), notice["body"]!.Value<string>()!.Contains("{{content}}", StringComparison.Ordinal)));
    }

    /// <summary>
    /// El recibo de una renovación o un cambio de licencia muestra el precio, el crédito aplicado y el total pagado
    /// (pendings/738); ms-licenses lo pide por su nombre, que tiene que ser un tipo de plantilla para poder renderizarse.
    /// </summary>
    [Fact]
    public void Seed_SubscriptionReceipt_ShowsPriceCreditAppliedAndAmountPaid()
    {
        // Arrange
        var templates = Templates();

        // Act
        var receipt = templates.Single(x => x["name"]!.Value<string>() == "SubscriptionReceipt");
        var body = receipt["body"]!.Value<string>()!;

        // Assert
        Assert.True(Enum.TryParse<TypeTemplate>("SubscriptionReceipt", out _) && new[] { "{{price}}", "{{credit_applied}}", "{{amount_paid}}" }.All(x => body.Contains(x, StringComparison.Ordinal)));
    }

    /// <summary>
    /// Cada variable que usa el recibo de suscripción está declarada en él: la pantalla de plantillas las ofrece desde ahí.
    /// </summary>
    [Fact]
    public void Seed_SubscriptionReceiptPlaceholders_AreDeclared()
    {
        // Arrange
        var receipt = Templates().Single(x => x["name"]!.Value<string>() == "SubscriptionReceipt");
        var declared = receipt["variables"]!.Children().Select(x => x.Value<string>()).ToHashSet();

        // Act
        var undeclared = System.Text.RegularExpressions.Regex.Matches(receipt["body"]!.Value<string>()!, @"\{\{(\w+)\}\}")
            .Select(match => match.Groups[1].Value)
            .Where(name => !declared.Contains(name))
            .ToList();

        // Assert
        Assert.Empty(undeclared);
    }

    /// <summary>
    /// El correo y los recibos de una licencia no dicen «IVA (19%)» fijo: la fila del impuesto la manda ms-licenses según
    /// el tratamiento del precio (gravado, excluido o exento, pendings/662), y está declarada en la plantilla.
    /// </summary>
    [Theory]
    [InlineData("PurchaseConfirmation")]
    [InlineData("PurchaseReceipt")]
    [InlineData("SubscriptionReceipt")]
    public void Seed_LicenseReceipts_TakeTheTaxRowFromTheSender(string name)
    {
        // Arrange
        var template = Templates().Single(x => x["name"]!.Value<string>() == name);

        // Act
        var body = template["body"]!.Value<string>()!;
        var declared = template["variables"]!.Children().Any(x => x.Value<string>() == "tax_label");

        // Assert
        Assert.Equal((true, false, true), (body.Contains("{{tax_label}}", StringComparison.Ordinal), body.Contains(">IVA", StringComparison.Ordinal), declared));
    }

    /// <summary>
    /// Los importes de los correos y recibos de licencias llegan escritos con su símbolo («$ 773.500,00»): la plantilla no
    /// les pega el código de la moneda detrás, que daba «773,500.00 COP» (pendings/738).
    /// </summary>
    [Theory]
    [InlineData("PurchaseConfirmation")]
    [InlineData("PurchaseReceipt")]
    [InlineData("SubscriptionRenewed")]
    [InlineData("SubscriptionReceipt")]
    [InlineData("SubscriptionChanged")]
    public void Seed_LicenseReceipts_DoNotAppendTheCurrencyCodeToTheAmounts(string name)
    {
        // Arrange
        var template = Templates().Single(x => x["name"]!.Value<string>() == name);

        // Act
        var body = template["body"]!.Value<string>()!;

        // Assert
        Assert.DoesNotContain("{{currency}}", body, StringComparison.Ordinal);
    }

    /// <summary>
    /// Sin crédito la fila «Crédito aplicado» no se ve: ms-licenses manda <c>none</c> y la plantilla, que solo reemplaza
    /// variables, la oculta con ese valor (pendings/738).
    /// </summary>
    [Fact]
    public void Seed_SubscriptionReceipt_TheCreditRowCanBeHidden()
    {
        // Arrange
        var body = Templates().Single(x => x["name"]!.Value<string>() == "SubscriptionReceipt")["body"]!.Value<string>()!;

        // Act
        var row = body[body.LastIndexOf("<tr", body.IndexOf("Crédito aplicado", StringComparison.Ordinal), StringComparison.Ordinal)..body.IndexOf("Crédito aplicado", StringComparison.Ordinal)];

        // Assert
        Assert.Contains("display: {{credit_row_display}};", row, StringComparison.Ordinal);
    }

    /// <summary>
    /// El recibo y el correo de una renovación dicen qué periodo se pagó (pendings/738), y la variable está declarada.
    /// </summary>
    [Theory]
    [InlineData("SubscriptionRenewed")]
    [InlineData("SubscriptionReceipt")]
    [InlineData("SubscriptionChanged")]
    public void Seed_SubscriptionTemplates_SayThePaidPeriod(string name)
    {
        // Arrange
        var template = Templates().Single(x => x["name"]!.Value<string>() == name);

        // Act
        var body = template["body"]!.Value<string>()!;
        var declared = template["variables"]!.Children().Any(x => x.Value<string>() == "period");

        // Assert
        Assert.Equal((true, true), (body.Contains("{{period}}", StringComparison.Ordinal), declared));
    }

    /// <summary>
    /// El correo de un cambio de licencia es suyo (pendings/738): es un tipo de plantilla, dice el precio, el crédito
    /// aplicado y lo pagado, y declara todas sus variables.
    /// </summary>
    [Fact]
    public void Seed_SubscriptionChanged_ShowsPriceCreditAppliedAndAmountPaid()
    {
        // Arrange
        var template = Templates().Single(x => x["name"]!.Value<string>() == "SubscriptionChanged");
        var body = template["body"]!.Value<string>()!;
        var declared = template["variables"]!.Children().Select(x => x.Value<string>()).ToHashSet();

        // Act
        var undeclared = System.Text.RegularExpressions.Regex.Matches(body, @"\{\{(\w+)\}\}").Select(match => match.Groups[1].Value).Where(name => !declared.Contains(name)).ToList();

        // Assert
        Assert.Equal((true, true, 0), (Enum.TryParse<TypeTemplate>("SubscriptionChanged", out _), new[] { "{{price}}", "{{credit_applied}}", "{{amount_paid}}" }.All(x => body.Contains(x, StringComparison.Ordinal)), undeclared.Count));
    }

    /// <summary>
    /// El correo del cambio lleva el comprobante adjunto: no promete otro correo, como hacía la confirmación de compra que
    /// usaba antes (pendings/738).
    /// </summary>
    [Fact]
    public void Seed_SubscriptionChanged_DoesNotPromiseASeparateEmail()
    {
        // Arrange
        var body = Templates().Single(x => x["name"]!.Value<string>() == "SubscriptionChanged")["body"]!.Value<string>()!;

        // Act
        var promises = body.Contains("correo separado", StringComparison.OrdinalIgnoreCase) || body.Contains("correo aparte", StringComparison.OrdinalIgnoreCase);

        // Assert
        Assert.False(promises);
    }

    /// <summary>
    /// La confirmación de compra lleva el comprobante adjunto (UpdateStateOrder de ms-licenses lo adjunta al mismo correo):
    /// decía «Recibirás el comprobante de pago en un correo separado» y ese correo no existe (pendings/674).
    /// </summary>
    [Fact]
    public void Seed_PurchaseConfirmation_SaysTheReceiptIsAttached()
    {
        // Arrange
        var body = Templates().Single(x => x["name"]!.Value<string>() == "PurchaseConfirmation")["body"]!.Value<string>()!;

        // Act
        var says = (body.Contains("correo separado", StringComparison.OrdinalIgnoreCase) || body.Contains("correo aparte", StringComparison.OrdinalIgnoreCase), body.Contains("El comprobante de pago va adjunto a este correo.", StringComparison.Ordinal));

        // Assert
        Assert.Equal((false, true), says);
    }

    /// <summary>
    /// En el PDF del comprobante los importes no se parten en dos líneas («-$» arriba y «290.000,00» abajo): cada celda de
    /// importe lleva <c>white-space: nowrap</c> (pendings/738).
    /// </summary>
    [Fact]
    public void Seed_SubscriptionReceipt_AmountsDoNotWrap()
    {
        // Arrange
        var body = Templates().Single(x => x["name"]!.Value<string>() == "SubscriptionReceipt")["body"]!.Value<string>()!;

        // Act
        var cells = System.Text.RegularExpressions.Regex.Matches(body, @"<td style=""[^""]*text-align: right;[^""]*"">\{\{(credit_applied|amount_paid|price|tax|subtotal)\}\}|<td style=""[^""]*text-align: right;[^""]*"">-\{\{credit_applied\}\}").Select(x => x.Value).ToList();

        // Assert
        Assert.True(cells.Count == 5 && cells.All(x => x.Contains("white-space: nowrap", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Los comprobantes y correos de licencia muestran los paquetes complementarios de la orden y declaran sus variables
    /// (pendings/739).
    /// </summary>
    [Theory]
    [InlineData("PurchaseConfirmation")]
    [InlineData("PurchaseReceipt")]
    [InlineData("SubscriptionRenewed")]
    [InlineData("SubscriptionReceipt")]
    [InlineData("SubscriptionChanged")]
    public void Seed_LicenseTemplates_ShowThePackages(string name)
    {
        // Arrange
        var template = Templates().Single(x => x["name"]!.Value<string>() == name);
        var body = template["body"]!.Value<string>()!;
        var declared = template["variables"]!.Children().Select(x => x.Value<string>()).ToHashSet();

        // Act
        var undeclared = System.Text.RegularExpressions.Regex.Matches(body, @"\{\{(\w+)\}\}").Select(match => match.Groups[1].Value).Where(x => !declared.Contains(x)).ToList();

        // Assert
        Assert.Equal((true, true, 0), (body.Contains("{{packages_list}}", StringComparison.Ordinal), body.Contains("display: {{packages_row_display}};", StringComparison.Ordinal), undeclared.Count));
    }

    /// <summary>
    /// La compra o la ampliación de un paquete tiene su correo (pendings/739): es un tipo de plantilla, dice el precio, el
    /// crédito aplicado y lo pagado, y declara sus variables.
    /// </summary>
    [Fact]
    public void Seed_SubscriptionPackagePurchased_ShowsPriceCreditAppliedAndAmountPaid()
    {
        // Arrange
        var template = Templates().Single(x => x["name"]!.Value<string>() == "SubscriptionPackagePurchased");
        var body = template["body"]!.Value<string>()!;
        var declared = template["variables"]!.Children().Select(x => x.Value<string>()).ToHashSet();

        // Act
        var undeclared = System.Text.RegularExpressions.Regex.Matches(body, @"\{\{(\w+)\}\}").Select(match => match.Groups[1].Value).Where(x => !declared.Contains(x)).ToList();

        // Assert
        Assert.Equal((17, true, 0), ((int)Enum.Parse<TypeTemplate>("SubscriptionPackagePurchased"), new[] { "{{price}}", "{{credit_applied}}", "{{amount_paid}}" }.All(x => body.Contains(x, StringComparison.Ordinal)), undeclared.Count));
    }

    /// <summary>
    /// En el comprobante de una compra de paquete no salen la licencia ni su impuesto, que no se cobran (pendings/739).
    /// </summary>
    [Fact]
    public void Seed_SubscriptionReceipt_TheLicenseRowsCanBeHidden()
    {
        // Arrange
        var body = Templates().Single(x => x["name"]!.Value<string>() == "SubscriptionReceipt")["body"]!.Value<string>()!;

        // Act
        var hidden = System.Text.RegularExpressions.Regex.Matches(body, @"display: \{\{license_row_display\}\};").Count;

        // Assert
        Assert.Equal(2, hidden);
    }

    /// <summary>
    /// The receipt of a package purchase is its own template (pendings/739): ms-licenses asks for it by name, so it must be a
    /// template type; it breaks the package down into base, tax and total, says how long it lasts and declares every
    /// variable it uses.
    /// </summary>
    [Fact]
    public void Seed_PackageReceipt_ShowsBaseTaxTotalAndTerm()
    {
        // Arrange
        var template = Templates().Single(x => x["name"]!.Value<string>() == "PackageReceipt");
        var body = template["body"]!.Value<string>()!;
        var declared = template["variables"]!.Children().Select(x => x.Value<string>()).ToHashSet();

        // Act
        var undeclared = System.Text.RegularExpressions.Regex.Matches(body, @"\{\{(\w+)\}\}").Select(match => match.Groups[1].Value).Where(x => !declared.Contains(x)).ToList();

        // Assert
        Assert.Equal((18, true, 0), ((int)Enum.Parse<TypeTemplate>("PackageReceipt"), new[] { "{{package_subtotal}}", "{{package_tax_label}}", "{{package_tax}}", "{{package_total}}", "{{package_period}}", "{{amount_paid}}" }.All(x => body.Contains(x, StringComparison.Ordinal)), undeclared.Count));
    }

    /// <summary>
    /// The package receipt does not list the modules of the license: they are not part of what was bought (pendings/739).
    /// </summary>
    [Fact]
    public void Seed_PackageReceipt_DoesNotListTheLicenseModules()
    {
        // Arrange
        var body = Templates().Single(x => x["name"]!.Value<string>() == "PackageReceipt")["body"]!.Value<string>()!;

        // Act
        var mentionsModules = body.Contains("{{modules_list}}", StringComparison.Ordinal) || body.Contains("Módulos", StringComparison.Ordinal);

        // Assert
        Assert.False(mentionsModules);
    }

    /// <summary>
    /// Un paquete sin IVA no muestra la fila del impuesto en $ 0: ms-licenses manda <c>none</c> y la plantilla, que solo
    /// reemplaza variables, la oculta con ese valor (pendings/739).
    /// </summary>
    [Fact]
    public void Seed_PackageReceipt_TheTaxRowCanBeHidden()
    {
        // Arrange
        var body = Templates().Single(x => x["name"]!.Value<string>() == "PackageReceipt")["body"]!.Value<string>()!;

        // Act
        var row = body[body.LastIndexOf("<tr", body.IndexOf("{{package_tax_label}}", StringComparison.Ordinal), StringComparison.Ordinal)..body.IndexOf("{{package_tax_label}}", StringComparison.Ordinal)];

        // Assert
        Assert.Contains("display: {{package_tax_row_display}};", row, StringComparison.Ordinal);
    }

    /// <summary>
    /// El correo de una compra dice cuándo lleva adjunta la factura electrónica: ms-licenses manda el texto en
    /// <c>electronic_invoice_note</c>, vacío si no la lleva (pendings/661, paso 4).
    /// </summary>
    [Theory]
    [InlineData("PurchaseConfirmation")]
    [InlineData("SubscriptionRenewed")]
    [InlineData("SubscriptionChanged")]
    [InlineData("SubscriptionPackagePurchased")]
    [InlineData("SubscriptionInvoiceIssued")]
    public void Seed_PurchaseEmails_SayWhenTheInvoiceGoesAttached(string name)
    {
        // Arrange
        var template = Templates().Single(x => x["name"]!.Value<string>() == name);

        // Act
        var body = template["body"]!.Value<string>()!;
        var declared = template["variables"]!.Children().Select(x => x.Value<string>()).ToList();

        // Assert
        Assert.True(body.Contains("{{electronic_invoice_note}}", StringComparison.Ordinal) && declared.Contains("electronic_invoice_note"));
    }

    /// <summary>
    /// La factura que llega después del comprobante sale en su propio correo, con su número; cada variable que usa está
    /// declarada (pendings/661, paso 4).
    /// </summary>
    [Fact]
    public void Seed_SubscriptionInvoiceIssued_PlaceholdersAreDeclared()
    {
        // Arrange
        var template = Templates().Single(x => x["name"]!.Value<string>() == "SubscriptionInvoiceIssued");
        var declared = template["variables"]!.Children().Select(x => x.Value<string>()).ToHashSet();

        // Act
        var used = System.Text.RegularExpressions.Regex.Matches(template["subject"]!.Value<string>() + template["body"]!.Value<string>(), @"\{\{(\w+)\}\}")
            .Select(match => match.Groups[1].Value)
            .ToHashSet();

        // Assert
        Assert.True(used.Contains("invoice_number") && used.SetEquals(declared!));
    }

    /// <summary>
    /// Every email tells that it is automatic and who is behind Kappali, and declares exactly the variables it uses. The
    /// receipts are PDF files, not emails: nobody can answer them.
    /// </summary>
    [Fact]
    public void Seed_Emails_ShareTheFooterAndDeclareTheirVariables()
    {
        // Arrange
        var templates = Templates();

        // Act
        var wrong = templates.Where(template =>
        {
            var name = template["name"]!.Value<string>()!;
            var body = template["body"]!.Value<string>()!;
            var used = System.Text.RegularExpressions.Regex.Matches(template["subject"]!.Value<string>() + body, @"\{\{(\w+)\}\}").Select(match => match.Groups[1].Value).ToHashSet();
            var isReceipt = name.EndsWith("Receipt", StringComparison.Ordinal);

            return !body.Contains("Kappali es un producto de ExcellenceForge.", StringComparison.Ordinal)
                || body.Contains("Por favor, no lo respondas", StringComparison.Ordinal) == isReceipt
                || !used.SetEquals(template["variables"]!.Children().Select(x => x.Value<string>()!));
        }).Select(template => template["name"]!.Value<string>()).ToList();

        // Assert
        Assert.Empty(wrong);
    }

    /// <summary>
    /// The sign-in button carries the address of Kappali: it used <c>login_app</c>, which arrived empty, so the button of the
    /// temporary password did nothing.
    /// </summary>
    [Theory]
    [InlineData("PasswordTemp")]
    [InlineData("Welcome")]
    [InlineData("InvitationToOrganization")]
    [InlineData("TenantReady")]
    public void Seed_SignInEmails_LinkToKappali(string name)
    {
        // Arrange
        var body = Templates().Single(x => x["name"]!.Value<string>() == name)["body"]!.Value<string>()!;

        // Act
        var button = body[body.IndexOf("display: inline-block", StringComparison.Ordinal)..];
        var opening = body[body.LastIndexOf("<a ", body.Length - button.Length, StringComparison.Ordinal)..];

        // Assert
        Assert.StartsWith("<a href=\"https://www.kappali.com\"", opening, StringComparison.Ordinal);
    }

    /// <summary>
    /// A receipt carries its logo inside: generating the PDF does not wait for the network.
    /// </summary>
    [Theory]
    [InlineData("PurchaseReceipt")]
    [InlineData("SubscriptionReceipt")]
    [InlineData("PackageReceipt")]
    public void Seed_Receipts_DoNotDownloadImages(string name)
    {
        // Arrange
        var body = Templates().Single(x => x["name"]!.Value<string>() == name)["body"]!.Value<string>()!;

        // Act
        var downloads = body.Contains("src=\"http", StringComparison.Ordinal);

        // Assert
        Assert.False(downloads);
    }

    private static List<JToken> Templates()
    {
        var resource = typeof(SystemTemplateSeedService).Assembly.GetManifestResourceNames().Single(x => x.EndsWith("system-templates.json", StringComparison.Ordinal));
        using var stream = typeof(SystemTemplateSeedService).Assembly.GetManifestResourceStream(resource)!;

        using var reader = new StreamReader(stream);

        return [.. JArray.Parse(reader.ReadToEnd())];
    }
}
