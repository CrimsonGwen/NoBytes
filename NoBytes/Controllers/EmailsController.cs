using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using MailKit.Net.Smtp;
using Restaurant.Services;

namespace Restaurant.Controllers;

[Authorize(Roles = "Eigenaar")]
[AutoValidateAntiforgeryToken]
public class EmailsController : Controller
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<CustomUser> _userManager;
    private readonly IEmailService _emailService;
    private readonly ILogger<EmailsController> _logger;

    public EmailsController(IUnitOfWork unitOfWork, UserManager<CustomUser> userManager,
        IEmailService emailService, ILogger<EmailsController> logger)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
        _emailService = emailService;
        _logger = logger;
    }

    private string OwnerId => _userManager.GetUserId(User)!;
    private static bool IsEditable(EmailCampaign c) => c.Status is "Concept" or "Preview";
    private static List<T> ReadList<T>(string json) => JsonSerializer.Deserialize<List<T>>(json) ?? new();
    private async Task<EmailCampaign?> OwnCampaign(Guid id)
    {
        var c = await _unitOfWork.EmailCampaignRepository.GetByIdAsync(id);
        return c?.OwnerId == OwnerId ? c : null;
    }

    private async Task<List<EmailRecipient>> GetRecipients()
    {
        var users = await _userManager.GetUsersInRoleAsync("Klant");
        return users.Where(u => u.Actief && _emailService.IsEmailGeldig(u.Email))
            .Select(u => new EmailRecipient(u.Id, $"{u.Voornaam} {u.Achternaam}".Trim(),
                u.Email!, u.Voornaam ?? "", u.Achternaam ?? ""))
            .OrderBy(u => u.Naam).ThenBy(u => u.Email).ToList();
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var templates = (await _unitOfWork.MailRepository.GetAllAsync()).OrderBy(m => m.Naam).ToList();
        var campaigns = (await _unitOfWork.EmailCampaignRepository.Find(c => c.OwnerId == OwnerId))
            .OrderByDescending(c => c.GewijzigdOp).ToList();
        return View(new EmailOverviewViewModel(templates, campaigns));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid? id, int? templateId)
    {
        var vm = new EmailEditorViewModel();
        if (id.HasValue)
        {
            var c = await OwnCampaign(id.Value);
            if (c == null) return NotFound();
            if (!IsEditable(c)) return RedirectToAction(nameof(Report), new { id });
            vm = ToEditor(c);
        }
        else if (templateId.HasValue)
        {
            var template = await _unitOfWork.MailRepository.GetByIdAsync(templateId.Value);
            if (template == null) return NotFound();
            vm.TemplateId = template.Id;
            vm.Naam = template.Naam;
            vm.Onderwerp = template.Onderwerp;
            vm.Body = template.Body;
        }
        vm.Ontvangers = await GetRecipients();
        return View(vm);
    }

    private static EmailEditorViewModel ToEditor(EmailCampaign c) => new()
    {
        Id = c.Id, Version = c.Version, TemplateId = c.TemplateId,
        Naam = c.Naam, Onderwerp = c.Onderwerp, Body = c.Body,
        OntvangerIds = ReadList<string>(c.OntvangersJson)
    };

    [HttpPost]
    public async Task<IActionResult> Edit(EmailEditorViewModel vm, string command)
    {
        if (command is not ("draft" or "template" or "preview")) return BadRequest();
        vm.Ontvangers = await GetRecipients();
        vm.OntvangerIds ??= new();
        vm.OntvangerIds = vm.OntvangerIds.Distinct().ToList();
        if (vm.OntvangerIds.Any(id => !vm.Ontvangers.Any(r => r.Id == id)))
            ModelState.AddModelError(nameof(vm.OntvangerIds), "Een ontvanger is niet meer beschikbaar. Controleer je selectie.");
        if (command != "draft")
        {
            if (string.IsNullOrWhiteSpace(vm.Naam)) ModelState.AddModelError(nameof(vm.Naam), "Geef een templatenaam op.");
            if (string.IsNullOrWhiteSpace(vm.Onderwerp)) ModelState.AddModelError(nameof(vm.Onderwerp), "Geef een onderwerp op.");
            if (string.IsNullOrWhiteSpace(vm.Body)) ModelState.AddModelError(nameof(vm.Body), "Geef de inhoud op.");
        }
        if (command == "preview")
        {
            if (vm.OntvangerIds.Count == 0)
                ModelState.AddModelError(nameof(vm.OntvangerIds), "Selecteer minstens één ontvanger.");
            if (ContainsUnsupportedTokens(vm.Onderwerp) || ContainsUnsupportedTokens(vm.Body))
                ModelState.AddModelError(nameof(vm.Body), "Verwijder reservatiegebonden placeholders: er is geen specifieke reservatie bij deze verzending.");
        }
        if (command != "draft" && !string.IsNullOrWhiteSpace(vm.Naam))
        {
            var templates = await _unitOfWork.MailRepository.GetAllAsync();
            if (templates.Any(t => t.Id != vm.TemplateId && string.Equals(t.Naam, vm.Naam.Trim(), StringComparison.OrdinalIgnoreCase)))
                ModelState.AddModelError(nameof(vm.Naam), "Deze templatenaam bestaat al. Kies een andere naam.");
            if (vm.TemplateId.HasValue && templates.Any(t => t.Id == vm.TemplateId && !string.Equals(t.Naam, vm.Naam.Trim(), StringComparison.Ordinal)))
                ModelState.AddModelError(nameof(vm.Naam), "De naam van een bestaande template blijft behouden zodat automatische e-mails blijven werken.");
        }
        if (!ModelState.IsValid) return View(vm);

        EmailCampaign c;
        if (vm.Id.HasValue)
        {
            var existing = await OwnCampaign(vm.Id.Value);
            if (existing == null) return NotFound();
            if (!IsEditable(existing) || existing.Version != vm.Version)
                return Conflict("Het concept is intussen gewijzigd. Open het opnieuw via Emails.");
            c = existing;
            if (c.TemplateId != vm.TemplateId) return BadRequest();
        }
        else
        {
            c = new EmailCampaign { OwnerId = OwnerId, TemplateId = vm.TemplateId };
            if (vm.TemplateId.HasValue && await _unitOfWork.MailRepository.GetByIdAsync(vm.TemplateId.Value) == null)
                return NotFound();
            await _unitOfWork.EmailCampaignRepository.AddAsync(c);
        }
        c.Naam = vm.Naam?.Trim() ?? "";
        c.Onderwerp = vm.Onderwerp?.Trim() ?? "";
        c.Body = vm.Body ?? "";
        c.OntvangersJson = JsonSerializer.Serialize(vm.OntvangerIds);
        c.Status = command == "preview" ? "Preview" : "Concept";
        c.RapportJson = command == "preview"
            ? JsonSerializer.Serialize(vm.Ontvangers.Where(r => vm.OntvangerIds.Contains(r.Id)).ToList())
            : "[]";
        Touch(c);
        try
        {
            if (command == "template")
            {
                await using var tx = await _unitOfWork.BeginTransactionAsync();
                await SaveTemplate(c);
                await _unitOfWork.SaveChangesAsync();
                await tx.CommitAsync();
            }
            else await _unitOfWork.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException) { return Conflict("Het concept is intussen gewijzigd. Open het opnieuw."); }
        if (command == "preview") return RedirectToAction(nameof(Preview), new { id = c.Id });
        TempData["SuccessMessage"] = command == "template" ? "Template opgeslagen voor hergebruik." : "Concept opgeslagen.";
        return RedirectToAction(nameof(Edit), new { id = c.Id });
    }

    private static void Touch(EmailCampaign c)
    {
        c.Version = Guid.NewGuid();
        c.GewijzigdOp = DateTime.UtcNow;
    }

    private async Task SaveTemplate(EmailCampaign c)
    {
        Mail? template = c.TemplateId.HasValue ? await _unitOfWork.MailRepository.GetByIdAsync(c.TemplateId.Value) : null;
        if (template == null)
        {
            template = new Mail { Naam = c.Naam, Onderwerp = c.Onderwerp, Body = c.Body };
            await _unitOfWork.MailRepository.AddAsync(template);
            // The database generates Mail.Id; keep both saves in the caller's transaction.
            await _unitOfWork.SaveChangesAsync();
            c.TemplateId = template.Id;
        }
        else
        {
            template.Naam = c.Naam;
            template.Onderwerp = c.Onderwerp;
            template.Body = c.Body;
        }
    }

    private static readonly Regex UnsupportedTokens = new(@"\[(DATUM|TIJD|AANTAL|TAFEL|RESERVATIEID|TIJDSLOT|AANTALPERSONEN)\]|\{(DATUM|TIJD|AANTAL|TAFEL|RESERVATIEID|TIJDSLOT|AANTALPERSONEN)\}", RegexOptions.IgnoreCase);
    private static bool ContainsUnsupportedTokens(string? value) => UnsupportedTokens.IsMatch(value ?? "");
    private static string Render(string value, EmailRecipient recipient, bool html)
    {
        // Plain text seeds use literal escaped newlines; HTML templates remain HTML.
        if (html && !Regex.IsMatch(value, @"<[a-zA-Z/][^>]*>"))
            value = WebUtility.HtmlEncode(value.Replace("\\n", "\n")).Replace("\r\n", "\n").Replace("\n", "<br>\n");
        string Encode(string s) => html ? WebUtility.HtmlEncode(s) : s;
        return Regex.Replace(value, @"\[(VOORNAAM|ACHTERNAAM|NAAM|RESTAURANTNAAM)\]|\{(VOORNAAM|ACHTERNAAM|NAAM|RESTAURANTNAAM)\}", m =>
        {
            var token = (m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value).ToUpperInvariant();
            return Encode(token switch { "VOORNAAM" => recipient.Voornaam, "ACHTERNAAM" => recipient.Achternaam, _ => "NoBytes Restaurant" });
        }, RegexOptions.IgnoreCase);
    }

    private static bool SameRecipients(EmailCampaign c, List<EmailRecipient> current) =>
        current.Count > 0 && ReadList<EmailRecipient>(c.RapportJson).SequenceEqual(current);

    [HttpGet]
    public async Task<IActionResult> Preview(Guid id)
    {
        var c = await OwnCampaign(id);
        if (c == null) return NotFound();
        if (c.Status != "Preview") return RedirectToAction(IsEditable(c) ? nameof(Edit) : nameof(Report), new { id });
        var ids = ReadList<string>(c.OntvangersJson);
        var recipients = (await GetRecipients()).Where(r => ids.Contains(r.Id)).ToList();
        if (recipients.Count != ids.Count || !SameRecipients(c, recipients))
        {
            TempData["ErrorMessage"] = "De ontvangers zijn gewijzigd. Controleer de selectie opnieuw.";
            return RedirectToAction(nameof(Edit), new { id });
        }
        var sample = recipients[0];
        return View(new EmailPreviewViewModel(c, recipients, Render(c.Onderwerp, sample, false), Render(c.Body, sample, true)));
    }

    [HttpPost]
    public async Task<IActionResult> Test(Guid id, Guid version, string? testEmail)
    {
        var c = await OwnCampaign(id);
        if (c == null) return NotFound();
        if (c.Status != "Preview" || c.Version != version) return Conflict("Open de preview opnieuw.");
        if (!_emailService.IsEmailGeldig(testEmail))
        {
            TempData["ErrorMessage"] = "Geef een geldig testadres op.";
            return RedirectToAction(nameof(Preview), new { id });
        }
        var ids = ReadList<string>(c.OntvangersJson);
        var recipients = (await GetRecipients()).Where(r => ids.Contains(r.Id)).ToList();
        if (!SameRecipients(c, recipients))
        {
            TempData["ErrorMessage"] = "De ontvangers zijn gewijzigd. Bekijk de selectie opnieuw.";
            return RedirectToAction(nameof(Edit), new { id });
        }
        var sample = recipients[0];
        try
        {
            await _emailService.VerstuurEmailAsync(testEmail!, Render(c.Onderwerp, sample, false), Render(c.Body, sample, true));
            TempData["SuccessMessage"] = "Testmail geaccepteerd door de mailserver.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Testmail voor campagne {Id} mislukt", id);
            TempData["ErrorMessage"] = "Testmail niet bevestigd door de e-mailservice. Je concept is bewaard.";
        }
        return RedirectToAction(nameof(Preview), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Send(Guid id, Guid version, bool confirmed)
    {
        var c = await OwnCampaign(id);
        if (c == null) return NotFound();
        if (c.Status != "Preview" || c.Version != version) return Conflict("Deze verzending is al gestart of de preview is gewijzigd.");
        if (!confirmed)
        {
            TempData["ErrorMessage"] = "Bevestig de verzending en controleer of je de ontvangers mag mailen.";
            return RedirectToAction(nameof(Preview), new { id });
        }
        var ids = ReadList<string>(c.OntvangersJson);
        var recipients = (await GetRecipients()).Where(r => ids.Contains(r.Id)).ToList();
        if (recipients.Count != ids.Count || !SameRecipients(c, recipients))
        {
            TempData["ErrorMessage"] = "Geen geldige ontvangers of gewijzigde selectie. Controleer je selectie.";
            return RedirectToAction(nameof(Edit), new { id });
        }
        var templates = await _unitOfWork.MailRepository.GetAllAsync();
        if (templates.Any(t => t.Id != c.TemplateId && string.Equals(t.Naam, c.Naam, StringComparison.OrdinalIgnoreCase)) ||
            (c.TemplateId.HasValue && !templates.Any(t => t.Id == c.TemplateId && string.Equals(t.Naam, c.Naam, StringComparison.Ordinal))))
        {
            TempData["ErrorMessage"] = "De template is intussen gewijzigd of de naam is in gebruik. Controleer het concept.";
            return RedirectToAction(nameof(Edit), new { id });
        }
        var results = recipients.Select(r => new EmailResult(r.Id, r.Naam, r.Email, "Niet geprobeerd", null)).ToList();
        // Claim and persist the campaign before SMTP. ConcurrencyCheck prevents double submits.
        try
        {
            await using var tx = await _unitOfWork.BeginTransactionAsync();
            c.Status = "Verzenden";
            c.RapportJson = JsonSerializer.Serialize(results);
            Touch(c);
            await _unitOfWork.SaveChangesAsync();
            await SaveTemplate(c);
            await _unitOfWork.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateConcurrencyException) { return Conflict("De verzending is al gestart of gewijzigd."); }

        bool serviceUnavailable = false;
        for (int i = 0; i < recipients.Count; i++)
        {
            var r = recipients[i];
            if (serviceUnavailable)
            {
                results[i] = results[i] with { Detail = "Overgeslagen omdat de e-mailservice niet beschikbaar was." };
                continue;
            }
            // Persist in-flight status before sending. If the process stops, delivery is uncertain.
            results[i] = results[i] with { Status = "Onbevestigd", Detail = "Verzending gestart; resultaat nog niet bevestigd." };
            c.RapportJson = JsonSerializer.Serialize(results);
            await _unitOfWork.SaveChangesAsync();
            try
            {
                await _emailService.VerstuurEmailAsync(r.Email, Render(c.Onderwerp, r, false), Render(c.Body, r, true));
                results[i] = results[i] with { Status = "Verstuurd", Detail = "Geaccepteerd door de mailserver." };
            }
            catch (EmailServiceUnavailableException ex)
            {
                _logger.LogError(ex, "E-mailservice niet beschikbaar voor campagne {Id}", id);
                results[i] = results[i] with { Status = "Mislukt", Detail = "Verbinding of authenticatie mislukt; de mail werd niet verstuurd." };
                serviceUnavailable = true;
            }
            catch (SmtpCommandException ex) when (ex.ErrorCode is SmtpErrorCode.RecipientNotAccepted or SmtpErrorCode.MessageNotAccepted)
            {
                _logger.LogWarning(ex, "SMTP weigerde ontvanger/bericht in campagne {Id}", id);
                results[i] = results[i] with { Status = "Mislukt", Detail = "De mailserver heeft de ontvanger of het bericht geweigerd." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "E-mailservice niet beschikbaar voor campagne {Id}", id);
                results[i] = results[i] with { Status = "Onbevestigd", Detail = "Verzending niet bevestigd; controleer voor je opnieuw verstuurt." };
                serviceUnavailable = true;
            }
            c.RapportJson = JsonSerializer.Serialize(results);
            await _unitOfWork.SaveChangesAsync();
        }
        int sent = results.Count(r => r.Status == "Verstuurd");
        c.Status = sent == results.Count ? "Voltooid" : sent == 0 ? "Mislukt" : "Deels mislukt";
        c.RapportJson = JsonSerializer.Serialize(results);
        Touch(c);
        await _unitOfWork.SaveChangesAsync();
        TempData[sent == results.Count ? "SuccessMessage" : "ErrorMessage"] = sent == results.Count
            ? "Alle e-mails zijn geaccepteerd door de mailserver."
            : serviceUnavailable ? "E-mailservice niet beschikbaar of verzending niet bevestigd. Het concept en rapport zijn bewaard."
            : "Niet alle e-mails zijn verstuurd. Bekijk het rapport.";
        return RedirectToAction(nameof(Report), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Report(Guid id)
    {
        var c = await OwnCampaign(id);
        if (c == null) return NotFound();
        if (IsEditable(c)) return RedirectToAction(nameof(Edit), new { id });
        return View(new EmailReportViewModel(c, ReadList<EmailResult>(c.RapportJson)));
    }

    [HttpPost]
    public async Task<IActionResult> Retry(Guid id)
    {
        var c = await OwnCampaign(id);
        if (c == null) return NotFound();
        if (c.Status is not ("Mislukt" or "Deels mislukt")) return BadRequest();
        var ids = ReadList<EmailResult>(c.RapportJson).Where(r => r.Status is "Mislukt" or "Niet geprobeerd").Select(r => r.Id).ToList();
        var recipients = await GetRecipients();
        var copy = new EmailCampaign
        {
            OwnerId = OwnerId, TemplateId = c.TemplateId, Naam = c.Naam, Onderwerp = c.Onderwerp,
            Body = c.Body, OntvangersJson = JsonSerializer.Serialize(ids.Where(id => recipients.Any(r => r.Id == id)).ToList())
        };
        await _unitOfWork.EmailCampaignRepository.AddAsync(copy);
        await _unitOfWork.SaveChangesAsync();
        TempData["SuccessMessage"] = "Nieuw concept voor niet-verstuurde mails. Onbevestigde mails worden niet automatisch geselecteerd.";
        return RedirectToAction(nameof(Edit), new { id = copy.Id });
    }
}
