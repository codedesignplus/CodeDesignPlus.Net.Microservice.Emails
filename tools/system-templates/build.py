"""Genera las plantillas del sistema (Seeds/system-templates.json) con un solo diseño.

    python tools/system-templates/build.py

El marco (cabecera, pie, botón, avisos y tablas) está una sola vez aquí; cada plantilla pone solo su contenido. Las
variables declaradas salen del propio texto, así que no se pueden olvidar. Lo prueba SystemTemplatesSeedTest.

Un cliente de correo no es un navegador: se maqueta con tablas y estilos en línea, sin degradados ni flex. Los comprobantes
son PDF: llevan el logo dentro para no depender de la red al generarse.
"""
import base64
import json
import re
from pathlib import Path

HERE = Path(__file__).parent
SEED = next((HERE.parents[1] / "src" / "domain").glob("*.Infrastructure")) / "Seeds" / "system-templates.json"

SITE = "https://www.kappali.com"
COMPANY = "https://www.excellenceforge.com"
FONT = "font-family: 'Segoe UI', Arial, sans-serif;"
NAVY, ORANGE, TEXT, MUTED, LINE, SOFT = "#021d44", "#ff532f", "#374151", "#5b6472", "#e3e8f0", "#f6f8fb"
TONES = {"info": ("#eef3fb", "#021d44"), "success": ("#e9f8f1", "#0b7a53"), "warning": ("#fff6e5", "#b45309"), "danger": ("#fdeeec", "#b42318")}


# ─── Piezas ──────────────────────────────────────────────────────────────────────────────────────────────────────

def table(content, style="", width="100%"):
    return f'<table role="presentation" width="{width}" cellpadding="0" cellspacing="0" border="0" style="{style}">{content}</table>'


def p(text, style=""):
    return f'<p style="{FONT} font-size: 15px; line-height: 1.6; color: {TEXT}; margin: 0 0 16px; {style}">{text}</p>'


def small(text):
    return p(text, f"font-size: 13px; color: {MUTED};")


def button(text, link):
    cell = f'<td bgcolor="{ORANGE}" style="background-color: {ORANGE}; border-radius: 8px;"><a href="{link}" target="_blank" style="{FONT} display: inline-block; padding: 14px 32px; font-size: 15px; font-weight: 700; color: #ffffff; text-decoration: none;">{text}</a></td>'
    return table(f'<tr><td align="center" style="padding: 8px 0 24px;"><table role="presentation" align="center" cellpadding="0" cellspacing="0" border="0"><tr>{cell}</tr></table></td></tr>')


def callout(text, tone="info"):
    background, color = TONES[tone]
    return table(f'<tr><td bgcolor="{background}" style="{FONT} background-color: {background}; border-left: 4px solid {color}; border-radius: 6px; padding: 14px 16px; font-size: 14px; line-height: 1.6; color: {TEXT};">{text}</td></tr>', "margin: 0 0 20px;")


def secret(value):
    """Una contraseña o un código: grande y fácil de copiar."""
    return table(f'<tr><td align="center" bgcolor="{SOFT}" style="background-color: {SOFT}; border: 1px solid {LINE}; border-radius: 8px; padding: 20px; font-family: Consolas, \'Courier New\', monospace; font-size: 26px; font-weight: 700; letter-spacing: 2px; color: {NAVY};">{value}</td></tr>', "margin: 0 0 20px;")


def row(label, value, display=None, note=None, strong=False):
    """Una fila de detalle. `display` es la variable con la que quien envía la muestra (table-row) o la oculta (none)."""
    shown = f"display: {{{{{display}}}}}; " if display else ""
    size = "font-size: 16px; font-weight: 700;" if strong else "font-size: 14px;"
    line = f"border-bottom: 1px solid {LINE};" if not strong else f"background-color: {SOFT};"
    extra = f'<div style="font-size: 12px; font-weight: 400; line-height: 1.5; color: {MUTED}; margin-top: 4px;">{note}</div>' if note else ""
    return (f'<tr style="{shown}">'
            f'<td style="{FONT} {line} padding: 12px 16px; {size} line-height: 1.5; color: {NAVY if strong else MUTED};">{label}{extra}</td>'
            f'<td style="{FONT} {line} padding: 12px 16px; {size} line-height: 1.5; text-align: right; color: {NAVY}; WRAP">{value}</td></tr>')


def amount(label, value, **options):
    return row(label, value, **options).replace("WRAP", "white-space: nowrap;")


def text_row(label, value, **options):
    return row(label, value, **options).replace("WRAP", "font-weight: 600;")


def details(*rows):
    return table("".join(rows), f"margin: 0 0 24px; border: 1px solid {LINE}; border-collapse: collapse;")


# ─── Marcos ──────────────────────────────────────────────────────────────────────────────────────────────────────

def email(title, preview, *content, sender=""):
    """`preview` es la línea que la bandeja de entrada muestra junto al asunto."""
    hidden = f'<div style="display: none; max-height: 0; overflow: hidden; opacity: 0; font-size: 1px; line-height: 1px; color: #f3f5f9;">{preview}</div>' if preview else ""
    header = f'<tr><td align="center" bgcolor="{NAVY}" style="background-color: {NAVY}; border-bottom: 4px solid {ORANGE}; border-radius: 12px 12px 0 0; padding: 24px 32px;"><a href="{SITE}" target="_blank" style="text-decoration: none;"><img src="{SITE}/images/email/kappali-horizontal-dark.png" alt="Kappali" width="150" border="0" style="{FONT} display: block; width: 150px; height: auto; border: 0; color: #ffffff; font-size: 20px; font-weight: 700;"></a></td></tr>'
    body = f'<tr><td style="padding: 32px 32px 16px;"><h1 style="{FONT} font-size: 24px; line-height: 1.3; font-weight: 700; color: {NAVY}; margin: 0 0 20px;">{title}</h1>{"".join(content)}</td></tr>'
    note = f'{FONT} font-size: 12px; line-height: 1.6; color: {MUTED};'
    footer = (f'<tr><td align="center" bgcolor="{SOFT}" style="background-color: {SOFT}; border-top: 1px solid {LINE}; border-radius: 0 0 12px 12px; padding: 20px 32px;">{sender}'
              f'<p style="{note} margin: 0 0 12px;">Este es un correo automático de notificaciones. Por favor, no lo respondas: las respuestas a esta dirección no se leen.</p>'
              f'<p style="margin: 0 0 8px;"><a href="{COMPANY}" target="_blank" style="text-decoration: none;"><img src="{SITE}/images/email/excellence-forge-horizontal.png" alt="ExcellenceForge" width="110" border="0" style="{note} width: 110px; height: auto; border: 0;"></a></p>'
              f'<p style="{note} margin: 0;">Kappali es un producto de ExcellenceForge.<br>© {{{{current_year}}}} ExcellenceForge. Todos los derechos reservados.</p></td></tr>')
    card = table(header + body + footer, f"max-width: 600px; background-color: #ffffff; border: 1px solid {LINE}; border-radius: 12px;", "600").replace('width="600"', 'width="600" align="center" bgcolor="#ffffff"').replace("max-width: 600px;", "width: 100%; max-width: 600px;")
    return hidden + table(f'<tr><td align="center" style="padding: 24px 12px;">{card}</td></tr>', "background-color: #f3f5f9;").replace('border="0"', 'border="0" bgcolor="#f3f5f9"', 1)


def receipt(title, modules, *rows):
    logo = base64.b64encode((HERE / "kappali-horizontal-dark.png").read_bytes()).decode()
    label = f"{FONT} font-size: 12px; font-weight: 600; color: {MUTED}; margin: 0 0 6px;"
    line = f"{FONT} font-size: 13px; line-height: 1.6; color: {TEXT}; margin: 0;"
    header = (f'<tr><td bgcolor="{NAVY}" style="background-color: {NAVY}; border-bottom: 4px solid {ORANGE}; padding: 24px 28px;">' + table(
        f'<tr><td style="vertical-align: middle;"><img src="data:image/png;base64,{logo}" alt="Kappali" width="140" style="display: block; width: 140px; height: auto;"></td>'
        f'<td style="{FONT} text-align: right; vertical-align: middle; color: #ffffff; font-size: 18px; font-weight: 700;">{title}</td></tr>') + '</td></tr>')
    parties = table(
        f'<tr><td width="50%" style="vertical-align: top; padding: 0 16px 24px 0;"><p style="{label}">Facturado a</p><p style="{line} font-weight: 700; color: {NAVY};">{{{{organization_name}}}}</p><p style="{line}">{{{{organization_document}}}}<br>{{{{organization_email}}}}<br>{{{{organization_phone}}}}</p></td>'
        f'<td width="50%" style="vertical-align: top; padding: 0 0 24px 16px;"><p style="{label}">Comprador</p><p style="{line}">{{{{buyer_name}}}}<br>{{{{buyer_email}}}}</p><p style="{label} margin-top: 12px;">Fecha</p><p style="{line}">{{{{purchase_date}}}}</p></td></tr>')
    order = f'<p style="{line} font-size: 12px; color: {MUTED}; margin: 0 0 20px;">Orden {{{{order_id}}}}</p>'
    head = (f'<tr style="background-color: {SOFT};"><th style="{FONT} padding: 10px 16px; font-size: 12px; text-align: left; color: {MUTED}; border-bottom: 1px solid {LINE};">Concepto</th>'
            f'<th style="{FONT} padding: 10px 16px; font-size: 12px; text-align: right; color: {MUTED}; border-bottom: 1px solid {LINE}; white-space: nowrap;">Valor</th></tr>')
    footer = f'<tr><td align="center" style="border-top: 1px solid {LINE}; padding: 16px 28px;"><p style="{line} font-size: 12px; color: {MUTED};">Kappali es un producto de ExcellenceForge.<br>© {{{{current_year}}}} ExcellenceForge. Todos los derechos reservados.</p></td></tr>'
    return table(header + f'<tr><td style="padding: 28px;">{order}{parties}{details(head, *rows)}{modules}</td></tr>' + footer, f"border: 1px solid {LINE}; border-collapse: collapse;")


def block(title, *lines):
    return table(f'<tr><td bgcolor="{SOFT}" style="{FONT} background-color: {SOFT}; border-radius: 6px; padding: 14px 16px; font-size: 13px; line-height: 1.6; color: {TEXT};"><strong style="color: {NAVY};">{title}</strong><br>{"<br>".join(lines)}</td></tr>')


# ─── Contenido ───────────────────────────────────────────────────────────────────────────────────────────────────

HELLO = p("Hola, <strong>{{display_name}}</strong>:")
TEAM = p("Hola, equipo de <strong>{{organization_name}}</strong>:")
INVOICE = p("{{electronic_invoice_note}}")
ENTER = button("Entrar a Kappali", SITE)
PACKAGES = dict(display="packages_row_display")
CREDIT = dict(display="credit_row_display")

TEMPLATES = {
    "PasswordTemp": ("Tu contraseña temporal de Kappali", email(
        "Tu cuenta está lista", "Entra con esta contraseña temporal y cámbiala por una tuya.", HELLO,
        p("Creamos tu cuenta en Kappali. Entra con tu correo y esta contraseña temporal:"), secret("{{password}}"),
        button("Iniciar sesión", SITE),
        callout("Cambia la contraseña en cuanto entres y no la compartas con nadie."))),
    "Welcome": ("Te damos la bienvenida a {{organization_name}}", email(
        "Te damos la bienvenida", "Ya puedes entrar a {{organization_name}} en Kappali.", HELLO,
        p("Tu cuenta en <strong>{{organization_name}}</strong> está lista. Entra para completar tu perfil y conocer lo que puedes hacer."), ENTER)),
    "PasswordReset": ("Restablece tu contraseña", email(
        "Restablece tu contraseña", "El enlace vence en {{expiration_time}}.", HELLO,
        p("Recibimos una solicitud para cambiar la contraseña de tu cuenta. Crea una nueva desde aquí:"), button("Crear una contraseña nueva", "{{reset_link}}"),
        callout("El enlace vence en <strong>{{expiration_time}}</strong>. Si no pediste este cambio, ignora este correo: tu contraseña sigue igual.", "warning"))),
    "AccountVerification": ("Verifica tu cuenta", email(
        "Verifica tu correo", "Falta un paso para activar tu cuenta.", HELLO,
        p("Gracias por registrarte. Confirma que este correo es tuyo para activar tu cuenta:"), button("Verificar mi cuenta", "{{verification_link}}"),
        small("Si no creaste esta cuenta, ignora este correo."))),
    "TwoFactorCode": ("Tu código de verificación", email(
        "Tu código de verificación", "Vence en {{expiration_minutes}} minutos.", HELLO, p("Escribe este código para continuar:"), secret("{{code}}"),
        callout("Vence en <strong>{{expiration_minutes}} minutos</strong>. No lo compartas con nadie.", "warning"))),
    "PurchaseConfirmation": ("Confirmación de compra - {{license_name}}", email(
        "Recibimos tu pago", "Plan {{license_name}} para {{organization_name}}.", p("Hola, <strong>{{buyer_name}}</strong>:"),
        p("Tu compra para <strong>{{organization_name}}</strong> quedó confirmada. Este es el detalle:"),
        details(
            text_row("Plan", "{{license_name}} ({{billing_type}})"), text_row("Fecha de compra", "{{purchase_date}}"),
            amount("Subtotal", "{{subtotal}}"), amount("{{tax_label}}", "{{tax}}"),
            amount("Paquetes complementarios (IVA incluido)", "{{packages_total}}", note="{{packages_list}}", **PACKAGES),
            amount("Total", "{{total}}", strong=True)),
        p("El comprobante de pago va adjunto a este correo."), INVOICE)),
    "PurchaseReceipt": ("Comprobante de compra - {{license_name}}", receipt(
        "Comprobante de compra", block("Módulos incluidos", "{{modules_list}}"),
        amount("{{license_name}} - {{billing_type}}", "{{subtotal}}"), amount("{{tax_label}}", "{{tax}}"),
        amount("Paquetes complementarios (IVA incluido)", "{{packages_total}}", note="{{packages_list}}", **PACKAGES),
        amount("Total", "{{total}}", strong=True))),
    "PaymentFailed": ("No pudimos procesar tu pago - {{license_name}}", email(
        "No pudimos procesar tu pago", "Puedes intentarlo de nuevo con otro medio de pago.", p("Hola, <strong>{{buyer_name}}</strong>:"),
        p("El pago del plan <strong>{{license_name}}</strong> no se completó."), callout("<strong>Motivo:</strong> {{error_message}}", "danger"),
        p("Inténtalo de nuevo con otro medio de pago o consulta con tu banco."), button("Intentar de nuevo", "{{retry_url}}"))),
    "SubscriptionExpiring": ("Tu licencia vence el {{expiration_date}}", email(
        "Tu licencia está por vencer", "Renuévala antes del {{expiration_date}}.", TEAM,
        callout("Tu plan <strong>{{license_name}}</strong> vence el <strong>{{expiration_date}}</strong>.", "warning"),
        p("Renuévala antes de esa fecha para seguir usando Kappali sin interrupciones."), button("Renovar la licencia", "{{renewal_url}}"))),
    "SubscriptionRenewed": ("Licencia renovada - {{license_name}}", email(
        "Renovamos tu licencia", "Plan {{license_name}}: {{period}}.", TEAM, p("Tu plan <strong>{{license_name}}</strong> quedó renovado y el servicio continúa sin interrupciones."),
        details(
            text_row("Plan", "{{license_name}}"), text_row("Paquetes", "{{packages_list}}", **PACKAGES), text_row("Periodo", "{{period}}"),
            text_row("Próxima facturación", "{{next_billing_date}}"), amount("Total cobrado", "{{total}}", strong=True)),
        INVOICE)),
    "SubscriptionReceipt": ("Comprobante de {{order_type}} - {{license_name}}", receipt(
        "Comprobante de pago<br><span style=\"font-size: 13px; font-weight: 400;\">{{order_type}}</span>", block("Módulos incluidos", "{{modules_list}}"),
        amount("{{license_name}} - {{billing_type}}", "{{subtotal}}", display="license_row_display", note="Periodo: {{period}}"),
        amount("{{tax_label}}", "{{tax}}", display="license_row_display"),
        amount("Paquetes complementarios (IVA incluido)", "{{packages_total}}", note="{{packages_list}}", **PACKAGES),
        amount("Precio", "{{price}}"),
        amount("Crédito aplicado", "-{{credit_applied}}", note="Lo no usado de lo que se reemplaza y saldo a favor", **CREDIT),
        amount("Total pagado", "{{amount_paid}}", strong=True))),
    "SubscriptionChanged": ("Cambio de licencia - {{license_name}}", email(
        "Cambiaste de licencia", "Tu copropiedad ya tiene el plan {{license_name}}.", TEAM,
        p("Tu copropiedad ya tiene el plan <strong>{{license_name}}</strong>. Lo que no usaste de tu licencia anterior se descontó del precio."),
        details(
            text_row("Plan", "{{license_name}}"), text_row("Paquetes", "{{packages_list}}", **PACKAGES), text_row("Periodo", "{{period}}"),
            text_row("Próxima facturación", "{{next_billing_date}}"), amount("Precio", "{{price}}"),
            amount("Crédito aplicado", "-{{credit_applied}}", note="Lo no usado de la licencia anterior y saldo a favor", **CREDIT),
            amount("Total pagado", "{{amount_paid}}", strong=True)),
        p("El comprobante del cambio va adjunto a este correo."), INVOICE)),
    "SubscriptionPackagePurchased": ("Paquete agregado - {{license_name}}", email(
        "Agregaste un paquete", "Tu copropiedad ya tiene {{license_name}}.", TEAM,
        p("Tu copropiedad ya tiene <strong>{{license_name}}</strong>. Si ampliaste un paquete que ya tenías, lo que no usaste de él se descontó del precio."),
        details(
            text_row("Paquete", "{{license_name}}"), text_row("Vigencia", "{{period}}"), amount("Precio", "{{price}}"),
            amount("Crédito aplicado", "-{{credit_applied}}", note="Lo no usado del paquete anterior y saldo a favor", **CREDIT),
            amount("Total pagado", "{{amount_paid}}", strong=True)),
        p("El comprobante va adjunto a este correo."), INVOICE)),
    "PackageReceipt": ("Comprobante de paquete complementario - {{package_name}}", receipt(
        "Comprobante de paquete<br>complementario", block("Vigencia del paquete", "{{package_period}}", "{{package_term}}"),
        amount("{{package_name}}", "{{package_subtotal}}", note="{{package_concept}}"),
        amount("{{package_tax_label}}", "{{package_tax}}", display="package_tax_row_display"),
        amount("Total del paquete", "{{package_total}}"),
        amount("Crédito aplicado", "-{{credit_applied}}", note="Lo no usado del paquete que se amplía y saldo a favor", **CREDIT),
        amount("Total pagado", "{{amount_paid}}", strong=True))),
    "SubscriptionInvoiceIssued": ("Factura electrónica {{invoice_number}} - {{license_name}}", email(
        "Tu factura electrónica", "Factura {{invoice_number}} de tu plan {{license_name}}.", TEAM,
        p("Ya está lista la factura electrónica de venta <strong>{{invoice_number}}</strong> de tu plan <strong>{{license_name}}</strong>. El comprobante de pago te llegó en un correo anterior."), INVOICE)),
    "InvitationToOrganization": ("Ya haces parte de {{organization_name}} en Kappali", email(
        "Te damos la bienvenida", "Ya puedes entrar a {{organization_name}} en Kappali.", HELLO,
        p("Te agregaron a <strong>{{organization_name}}</strong> en Kappali. Entra con tu correo y la contraseña de tu cuenta."), ENTER,
        small("Si es tu primera vez, la contraseña temporal te llega en un correo aparte. Si no esperabas este correo, puedes ignorarlo."))),
    "TenantReady": ("Tu copropiedad está lista - {{organization_name}}", email(
        "Tu copropiedad está lista", "Entra y completa los datos de {{organization_name}}.", HELLO,
        p("Ya creamos <strong>{{organization_name}}</strong> en Kappali y tienes el rol de administrador."),
        p("Entra con la misma cuenta con la que hiciste la compra, elige tu copropiedad y completa primero los datos de la organización: con ellos se emiten los documentos que reciben los residentes."), ENTER,
        small("El comprobante de tu compra te llega en un correo aparte."))),
    "RoleChanged": ("Cambió tu rol en {{organization_name}}", email(
        "Cambió tu rol", "Ahora eres {{new_role}} en {{organization_name}}.", HELLO, p("Este es tu rol actual en la copropiedad:"),
        details(text_row("Copropiedad", "{{organization_name}}"), text_row("Rol nuevo", "{{new_role}}")), ENTER,
        small("Si tienes preguntas sobre lo que puedes hacer con este rol, habla con la administración."))),
    "AccountDeactivated": ("Desactivamos tu cuenta en {{organization_name}}", email(
        "Desactivamos tu cuenta", "Ya no tienes acceso a {{organization_name}}.", HELLO,
        p("Tu cuenta en <strong>{{organization_name}}</strong> quedó desactivada y ya no puedes entrar."), callout("<strong>Motivo:</strong> {{reason}}", "warning"),
        p("Si crees que es un error, escríbenos:"), button("Escribir a soporte", "mailto:{{support_email}}"))),
    "DataExportReady": ("Tus datos están listos para descargar", email(
        "Tus datos están listos", "Descárgalos antes del {{expiration_date}}.", HELLO, p("Terminamos de preparar el archivo que pediste."), button("Descargar el archivo", "{{download_url}}"),
        callout("El enlace vence el <strong>{{expiration_date}}</strong>.", "warning"))),
    "Notice": ("{{subject}}", email(
        "{{title}}", "", f'<div style="{FONT} font-size: 15px; line-height: 1.6; color: {TEXT};">{{{{content}}}}</div>',
        sender=f'<p style="{FONT} font-size: 13px; line-height: 1.6; font-weight: 700; color: {NAVY}; margin: 0 0 8px;">{{{{organization_name}}}}</p>')),
}


def main():
    seed = json.loads(SEED.read_text(encoding="utf-8"))
    names = [x["name"] for x in seed]
    assert sorted(names) == sorted(TEMPLATES), set(names) ^ set(TEMPLATES)

    for item in seed:
        subject, body = TEMPLATES[item["name"]]
        item["subject"], item["body"], item["alias"] = subject, body, "Kappali"
        item["variables"] = list(dict.fromkeys(re.findall(r"\{\{(\w+)\}\}", subject + body)))
        if "sensitiveVariables" in item:
            assert set(item["sensitiveVariables"]) <= set(item["variables"])

    SEED.write_text(json.dumps(seed, ensure_ascii=False, indent=2) + "\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
