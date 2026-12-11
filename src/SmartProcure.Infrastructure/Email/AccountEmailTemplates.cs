using System.Net;
using SmartProcure.Application.Abstractions;

namespace SmartProcure.Infrastructure.Email;

/// <summary>
/// English and Arabic account emails. Arabic is laid out right-to-left. Plain inline styles only, so the mail
/// looks the same in Outlook, Gmail and phone clients; every email also has a plain-text part.
/// </summary>
public sealed class AccountEmailTemplates : IAccountEmailTemplates
{
    private sealed record Text(string Subject, string Heading, string Body, string Button, string Expiry, string Ignore, string Fallback);

    private static readonly Dictionary<(AccountEmail, string), Text> Texts = new()
    {
        [(AccountEmail.ConfirmEmail, "en")] = new(
            "Confirm your email for SmartProcure",
            "Confirm your email",
            "Thanks for signing up. Confirm your email address to start using your organization.",
            "Confirm email",
            "The link works for 48 hours.",
            "If you did not sign up, you can ignore this email.",
            "If the button does not work, open this link:"),
        [(AccountEmail.ConfirmEmail, "ar")] = new(
            "أكّد بريدك الإلكتروني في SmartProcure",
            "تأكيد البريد الإلكتروني",
            "شكرًا لتسجيلك. أكّد عنوان بريدك الإلكتروني لتبدأ استخدام منشأتك.",
            "تأكيد البريد",
            "الرابط صالح لمدة 48 ساعة.",
            "إذا لم تقم بالتسجيل، يمكنك تجاهل هذه الرسالة.",
            "إذا لم يعمل الزر، افتح هذا الرابط:"),
        [(AccountEmail.ResetPassword, "en")] = new(
            "Reset your SmartProcure password",
            "Reset your password",
            "We received a request to reset the password for this email address.",
            "Choose a new password",
            "The link works for 1 hour and only once. Resetting signs you out on every device.",
            "If you did not ask for this, ignore this email: your password stays the same.",
            "If the button does not work, open this link:"),
        [(AccountEmail.ResetPassword, "ar")] = new(
            "إعادة تعيين كلمة المرور في SmartProcure",
            "إعادة تعيين كلمة المرور",
            "تلقّينا طلبًا لإعادة تعيين كلمة المرور لهذا البريد الإلكتروني.",
            "اختيار كلمة مرور جديدة",
            "الرابط صالح لمدة ساعة واحدة ولمرة واحدة. ستُسجَّل خارج حسابك على جميع الأجهزة.",
            "إذا لم تطلب ذلك، تجاهل هذه الرسالة وستبقى كلمة المرور كما هي.",
            "إذا لم يعمل الزر، افتح هذا الرابط:"),
        [(AccountEmail.AccountExists, "en")] = new(
            "You already have a SmartProcure account",
            "You already have an account",
            "Someone just tried to sign up with this email address. You already have an account, so nothing was created.",
            "Sign in",
            "Forgot your password? Use \"Forgot password\" on the sign-in page.",
            "If this was not you, you can ignore this email: your account is unchanged.",
            "If the button does not work, open this link:"),
        [(AccountEmail.AccountExists, "ar")] = new(
            "لديك حساب في SmartProcure بالفعل",
            "لديك حساب بالفعل",
            "حاول شخص ما التسجيل باستخدام هذا البريد الإلكتروني. لديك حساب بالفعل، لذلك لم يُنشأ حساب جديد.",
            "تسجيل الدخول",
            "نسيت كلمة المرور؟ استخدم \"نسيت كلمة المرور\" في صفحة تسجيل الدخول.",
            "إذا لم يكن ذلك أنت، يمكنك تجاهل هذه الرسالة: حسابك لم يتغير.",
            "إذا لم يعمل الزر، افتح هذا الرابط:"),
        [(AccountEmail.Invite, "en")] = new(
            "{org} invited you to SmartProcure",
            "Join {org} on SmartProcure",
            "{org} invited you to join their team on SmartProcure, where they manage purchasing and stock.",
            "Accept invitation",
            "The link works for 7 days.",
            "If you were not expecting this, you can ignore this email.",
            "If the button does not work, open this link:"),
        [(AccountEmail.Invite, "ar")] = new(
            "دعتك {org} إلى SmartProcure",
            "انضم إلى {org} في SmartProcure",
            "دعتك {org} للانضمام إلى فريقها في SmartProcure لإدارة المشتريات والمخزون.",
            "قبول الدعوة",
            "الرابط صالح لمدة 7 أيام.",
            "إذا لم تكن تتوقع هذه الدعوة، يمكنك تجاهل هذه الرسالة.",
            "إذا لم يعمل الزر، افتح هذا الرابط:"),
    };

    public EmailMessage Render(AccountEmail kind, string language, string to, string link, string? organization = null)
    {
        var lang = language.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? "ar" : "en";
        var raw = Texts[(kind, lang)];
        var org = organization ?? "";
        var t = raw with
        {
            Subject = raw.Subject.Replace("{org}", org),
            Heading = raw.Heading.Replace("{org}", org),
            Body = raw.Body.Replace("{org}", org),
        };
        var dir = lang == "ar" ? "rtl" : "ltr";
        var align = lang == "ar" ? "right" : "left";
        var href = WebUtility.HtmlEncode(link);

        var html = $"""
            <!DOCTYPE html>
            <html lang="{lang}" dir="{dir}">
            <body style="margin:0;padding:24px;background:#f5f5f4;font-family:Segoe UI,Tahoma,Arial,sans-serif;color:#1c1917;">
              <table role="presentation" width="100%" style="max-width:520px;margin:0 auto;background:#ffffff;border-radius:8px;" dir="{dir}">
                <tr><td style="padding:32px;text-align:{align};">
                  <p style="margin:0 0 24px;font-size:18px;font-weight:600;">SmartProcure</p>
                  <h1 style="margin:0 0 16px;font-size:20px;">{WebUtility.HtmlEncode(t.Heading)}</h1>
                  <p style="margin:0 0 24px;font-size:15px;line-height:1.6;">{WebUtility.HtmlEncode(t.Body)}</p>
                  <p style="margin:0 0 24px;"><a href="{href}" style="display:inline-block;padding:12px 20px;background:#1d4ed8;color:#ffffff;text-decoration:none;border-radius:6px;font-weight:600;">{WebUtility.HtmlEncode(t.Button)}</a></p>
                  <p style="margin:0 0 8px;font-size:13px;color:#57534e;">{WebUtility.HtmlEncode(t.Expiry)}</p>
                  <p style="margin:0 0 24px;font-size:13px;color:#57534e;">{WebUtility.HtmlEncode(t.Ignore)}</p>
                  <p style="margin:0;font-size:12px;color:#78716c;">{WebUtility.HtmlEncode(t.Fallback)}<br><span dir="ltr" style="word-break:break-all;">{href}</span></p>
                </td></tr>
              </table>
            </body>
            </html>
            """;
        var text = $"{t.Heading}\n\n{t.Body}\n\n{link}\n\n{t.Expiry}\n{t.Ignore}\n";
        return new EmailMessage(to, t.Subject, html, text);
    }
}
