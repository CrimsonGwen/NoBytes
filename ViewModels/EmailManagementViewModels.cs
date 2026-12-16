using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Restaurant.ViewModels;

public class EmailEditorViewModel
{
    public Guid? Id { get; set; }
    public Guid? Version { get; set; }
    public int? TemplateId { get; set; }
    [StringLength(150)] public string? Naam { get; set; }
    [StringLength(250)] public string? Onderwerp { get; set; }
    [StringLength(100000)] public string? Body { get; set; }
    public List<string> OntvangerIds { get; set; } = new();
    [BindNever, ValidateNever] public List<EmailRecipient> Ontvangers { get; set; } = new();
}

public record EmailRecipient(string Id, string Naam, string Email, string Voornaam, string Achternaam);
public record EmailResult(string Id, string Naam, string Email, string Status, string? Detail);
public record EmailOverviewViewModel(List<Mail> Templates, List<EmailCampaign> Campagnes);
public record EmailPreviewViewModel(EmailCampaign Campagne, List<EmailRecipient> Ontvangers, string PreviewOnderwerp, string PreviewHtml);
public record EmailReportViewModel(EmailCampaign Campagne, List<EmailResult> Resultaten);
