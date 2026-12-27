using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Ohrm.Domain;
using Ohrm.Domain.Entities;
using MailRow = Ohrm.Domain.Entities.Mail;

namespace Ohrm.Core.Mailing;

/// <summary>A person an e-mail is sent to (AbstractRecipient): the address and the name used in the greeting.</summary>
public sealed record MailRecipient(string EmailAddress, string Name);

/// <summary>MailProcessor: finds the recipients of one e-mail and the values its templates need. Processors are looked up by the last part of the class name stored in ohrm_email_processor.</summary>
public interface IMailProcessor
{
    Task<IReadOnlyList<MailRecipient>> GetRecipientsAsync(string emailName, string recipientRole, string performerRole, object eventData, CancellationToken ct);

    Task<IReadOnlyDictionary<string, object?>> GetReplacementsAsync(
        string emailName, MailRecipient recipient, string recipientRole, string performerRole, object eventData, CancellationToken ct);
}

/// <summary>The mail processors known to the application, by the short class name (e.g. LeaveAllocateEmailProcessor).</summary>
public sealed class MailProcessorRegistry
{
    private readonly Dictionary<string, IMailProcessor> _processors;

    public MailProcessorRegistry(IEnumerable<IMailProcessor> processors)
    {
        _processors = processors.ToDictionary(p => p.GetType().Name, StringComparer.Ordinal);
    }

    /// <summary>The stored class name is a PHP name like <c>OrangeHRM\Leave\Mail\Processor\LeaveAllocateEmailProcessor</c>; only the last segment matters.</summary>
    public IMailProcessor? Find(string? className)
    {
        if (string.IsNullOrEmpty(className))
        {
            return null;
        }
        var shortName = className.Split('\\', '.').Last();
        return _processors.TryGetValue(shortName, out var p) ? p : null;
    }
}

/// <summary>Where the template files live: the paths in ohrm_email_template are relative to this folder (the plugins folder in the original).</summary>
public sealed record MailTemplateOptions(string RootPath);

/// <summary>Wakes the background sender after e-mails were queued (the original sends after the response, see MailerSubscriber).</summary>
public interface IMailSignal
{
    void Notify();
}

public sealed class MailSignal : IMailSignal
{
    private readonly SemaphoreSlim _semaphore = new(0, 1);

    public void Notify()
    {
        if (_semaphore.CurrentCount == 0)
        {
            try
            {
                _semaphore.Release();
            }
            catch (SemaphoreFullException)
            {
            }
        }
    }

    public Task<bool> WaitAsync(TimeSpan timeout, CancellationToken ct) => _semaphore.WaitAsync(timeout, ct);
}

/// <summary>What the SMTP/sendmail layer needs to send one message.</summary>
public sealed record OutgoingMail(
    IReadOnlyList<string> To, IReadOnlyList<string> Cc, IReadOnlyList<string> Bcc, string Subject, string Body, string ContentType, string From, string FromName);

public interface IMailSender
{
    /// <summary>Sends the message with the configured transport; throws when the transport fails.</summary>
    Task SendAsync(EmailConfiguration configuration, string? sendmailPath, OutgoingMail mail, CancellationToken ct);
}

/// <summary>Pure rules of the mail service.</summary>
public static class MailRules
{
    public const string FallbackTemplateLocale = "en_US";
    public const string StatusPending = "pending";
    public const string StatusStarted = "started";
    public const string StatusSent = "sent";
    public const string StatusFailed = "failed";
    public const string ContentTypeHtml = "text/html";
    public static readonly string[] MailTypes = { "sendmail", "smtp", "smtps" };

    private static readonly Regex Address = new(
        @"^[A-Za-z0-9.!#$%&'*+/=?^_`{|}~-]+@[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?)+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>validateEmailAddress: not empty, a valid address, no leading "-" and no line breaks.</summary>
    public static bool IsValidAddress(string? address)
    {
        var a = (address ?? string.Empty).Trim();
        return a.Length > 0 && Address.IsMatch(a) && !a.StartsWith('-') && !a.Contains('\r') && !a.Contains('\n');
    }

    /// <summary>getEmailTemplateBestMatch: among the candidates the one with the highest weight (same performer role 1, same recipient role 2); the first wins a tie.</summary>
    public static T? BestMatch<T>(IReadOnlyList<T> candidates, string recipientRole, string performerRole, Func<T, string?> recipientOf, Func<T, string?> performerOf)
        where T : class
    {
        if (candidates.Count == 0)
        {
            return null;
        }
        if (candidates.Count == 1)
        {
            return candidates[0];
        }
        T? best = null;
        var max = -1;
        foreach (var t in candidates)
        {
            var weight = (performerOf(t) == performerRole ? 1 : 0) + (recipientOf(t) == recipientRole ? 2 : 0);
            if (weight > max)
            {
                max = weight;
                best = t;
            }
        }
        return best;
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// The e-mail service of OrangeHRM 5.9.1 (EmailService, EmailQueueService, EmailDao): notifications are queued in ohrm_mail_queue and sent
// afterwards. Nothing happens unless the e-mail configuration has a type (sendmail, smtp or smtps). A template is chosen by e-mail name, locale
// (the default language, then en_US), recipient role and performer role; recipients come from the processors of the e-mail and the same address
// is mailed once. Subject and body are rendered from the template files with <see cref="TemplateRenderer"/>.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class MailService
{
    private readonly OhrmDbContext _db;
    private readonly MailProcessorRegistry _processors;
    private readonly MailTemplateOptions _templates;
    private readonly IMailSignal _signal;
    private readonly ILogger<MailService> _logger;
    private readonly TimeProvider _clock;

    public MailService(
        OhrmDbContext db, MailProcessorRegistry processors, MailTemplateOptions templates, IMailSignal signal, ILogger<MailService> logger, TimeProvider? clock = null)
    {
        _db = db;
        _processors = processors;
        _templates = templates;
        _signal = signal;
        _logger = logger;
        _clock = clock ?? TimeProvider.System;
    }

    public async Task<EmailConfiguration?> GetConfigurationAsync(CancellationToken ct = default)
    {
        return await _db.EmailConfigurations.AsNoTracking().OrderBy(c => c.Id).FirstOrDefaultAsync(ct);
    }

    /// <summary>loadConfiguration: the configuration is "set" when its mail type is sendmail, smtp or smtps.</summary>
    public async Task<bool> IsConfigSetAsync(CancellationToken ct = default)
    {
        var c = await GetConfigurationAsync(ct);
        return c?.MailType != null && MailRules.MailTypes.Contains(c.MailType);
    }

    /// <summary>readFile: a template path is relative to the templates folder and may not leave it.</summary>
    public string ReadTemplate(string path)
    {
        if (path.Contains('\0'))
        {
            throw new InvalidOperationException("File is not readable: " + path);
        }
        var root = Path.GetFullPath(_templates.RootPath);
        var relative = path.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        if (relative.Length == 0)
        {
            throw new InvalidOperationException("File is not readable: " + path);
        }
        var full = Path.GetFullPath(Path.Combine(root, relative));
        if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal) || !File.Exists(full))
        {
            throw new InvalidOperationException("File is not readable: " + path);
        }
        return File.ReadAllText(full);
    }

    private async Task<string> DefaultLocaleAsync(CancellationToken ct)
    {
        var row = await _db.Configs.AsNoTracking().FirstOrDefaultAsync(c => c.Name == "admin.localization.default_language", ct);
        return string.IsNullOrEmpty(row?.Value) ? MailRules.FallbackTemplateLocale : row.Value;
    }

    private async Task<EmailTemplate?> BestTemplateAsync(string emailName, string recipientRole, string performerRole, CancellationToken ct)
    {
        var locales = new List<string> { await DefaultLocaleAsync(ct) };
        if (locales[0] != MailRules.FallbackTemplateLocale)
        {
            locales.Add(MailRules.FallbackTemplateLocale);
        }
        List<EmailTemplate> templates = new();
        foreach (var locale in locales)
        {
            var q = _db.EmailTemplates.AsNoTracking().Where(t => t.Email.Name == emailName && t.Locale == locale);
            q = string.IsNullOrEmpty(recipientRole)
                ? q.Where(t => t.RecipientRole == null)
                : q.Where(t => t.RecipientRole == null || t.RecipientRole == recipientRole);
            q = string.IsNullOrEmpty(performerRole)
                ? q.Where(t => t.PerformerRole == null)
                : q.Where(t => t.PerformerRole == null || t.PerformerRole == performerRole);
            templates = await q.OrderBy(t => t.Id).ToListAsync(ct);
            if (templates.Count > 0)
            {
                break;
            }
        }
        return MailRules.BestMatch(templates, recipientRole, performerRole, t => t.RecipientRole, t => t.PerformerRole);
    }

    /// <summary>queueEmailNotifications: queues one e-mail per recipient for every role (does nothing when the configuration is not set).</summary>
    public async Task QueueEmailNotificationsAsync(string emailName, IReadOnlyList<string> recipientRoles, string performerRole, object eventData, CancellationToken ct = default)
    {
        if (!await IsConfigSetAsync(ct))
        {
            return;
        }
        _signal.Notify();
        foreach (var role in recipientRoles)
        {
            await QueueEmailNotificationAsync(emailName, role, performerRole, eventData, ct);
        }
    }

    public async Task QueueEmailNotificationAsync(string emailName, string recipientRole, string performerRole, object eventData, CancellationToken ct = default)
    {
        var email = await _db.Emails.AsNoTracking().FirstOrDefaultAsync(e => e.Name == emailName, ct);
        if (email == null)
        {
            _logger.LogError("No email found for: {Email}, and role: {Role}", emailName, recipientRole);
            return;
        }
        var template = await BestTemplateAsync(emailName, recipientRole, performerRole, ct);
        if (template == null)
        {
            _logger.LogError("No email template found for: {Email}, role: {Role}", emailName, recipientRole);
            return;
        }
        var subject = ReadTemplate(template.Subject ?? string.Empty);
        var body = ReadTemplate(template.Body ?? string.Empty);
        var processorRows = await _db.EmailProcessors.AsNoTracking().Where(p => p.EmailId == email.Id).OrderBy(p => p.Id).ToListAsync(ct);
        var sent = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in processorRows)
        {
            var processor = _processors.Find(row.ClassName) ?? throw new InvalidOperationException($"`{row.ClassName}` class not found");
            foreach (var recipient in await processor.GetRecipientsAsync(emailName, recipientRole, performerRole, eventData, ct))
            {
                if (!sent.Add(recipient.EmailAddress))
                {
                    continue;
                }
                var replacements = await processor.GetReplacementsAsync(emailName, recipient, recipientRole, performerRole, eventData, ct);
                var mail = new MailRow
                {
                    Subject = TemplateRenderer.Render(subject, replacements),
                    Body = TemplateRenderer.Render(body, replacements),
                    ToList = PhpSerializer.SerializeStrings(new[] { recipient.EmailAddress }),
                    CcList = PhpSerializer.SerializeStrings(Array.Empty<string>()),
                    BccList = PhpSerializer.SerializeStrings(Array.Empty<string>()),
                    ContentType = MailRules.ContentTypeHtml,
                    Status = MailRules.StatusPending,
                    CreatedAt = _clock.GetUtcNow().UtcDateTime,
                };
                _db.Mails.Add(mail);
                await _db.SaveChangesAsync(ct);
            }
        }
    }

    // ---- sending -------------------------------------------------------------------------------------------------------

    /// <summary>sendAllPendingMails: each pending mail is marked started, sent (sent), put back to pending when the configuration or an address is not usable, or put back to pending when the transport throws (the original never reaches the failed status).</summary>
    public async Task SendAllPendingAsync(IMailSender sender, string? sendmailPath, CancellationToken ct = default)
    {
        var ids = await _db.Mails.AsNoTracking().Where(m => m.Status == MailRules.StatusPending).OrderBy(m => m.Id).Select(m => m.Id).ToListAsync(ct);
        foreach (var id in ids)
        {
            await SendSingleAsync(id, sender, sendmailPath, ct);
        }
    }

    public async Task SendSingleAsync(int mailId, IMailSender sender, string? sendmailPath, CancellationToken ct = default)
    {
        var mail = await _db.Mails.FirstOrDefaultAsync(m => m.Id == mailId && m.Status == MailRules.StatusPending, ct);
        if (mail == null)
        {
            return;
        }
        mail.Status = MailRules.StatusStarted;
        await _db.SaveChangesAsync(ct);

        var to = PhpSerializer.DeserializeStrings(mail.ToList);
        var cc = PhpSerializer.DeserializeStrings(mail.CcList);
        var bcc = PhpSerializer.DeserializeStrings(mail.BccList);
        var config = await GetConfigurationAsync(ct);
        string status;
        if (config == null || config.MailType == null || !MailRules.MailTypes.Contains(config.MailType))
        {
            _logger.LogInformation("Email configuration is not set.");
            status = MailRules.StatusPending;
        }
        else if (!to.Concat(cc).Concat(bcc).All(MailRules.IsValidAddress))
        {
            _logger.LogInformation("Email suppressed because recipient address validation failed");
            status = MailRules.StatusPending;
        }
        else
        {
            try
            {
                if (string.IsNullOrEmpty(mail.Subject) || to.Count == 0 || string.IsNullOrEmpty(mail.Body) || !MailRules.IsValidAddress(config.SentAs))
                {
                    throw new InvalidOperationException("The message is incomplete");
                }
                await sender.SendAsync(config, sendmailPath, new OutgoingMail(to, cc, bcc, mail.Subject!, mail.Body, mail.ContentType ?? MailRules.ContentTypeHtml, config.SentAs.Trim(), "OrangeHRM"), ct);
                status = MailRules.StatusSent;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // sendEmail of the original catches every exception and answers false, so a failed send goes back to pending and is tried again.
                _logger.LogError(e, "Sending email failed to {To}", string.Join(", ", to));
                status = MailRules.StatusPending;
            }
        }
        mail.Status = status;
        if (status == MailRules.StatusSent)
        {
            mail.SentAt = _clock.GetUtcNow().UtcDateTime;
        }
        await _db.SaveChangesAsync(ct);
    }
}
