namespace Restaurant.Models;

public class EmailCampaign
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [MaxLength(450)] public string OwnerId { get; set; } = "";
    public int? TemplateId { get; set; }
    [MaxLength(150)] public string Naam { get; set; } = "";
    [MaxLength(250)] public string Onderwerp { get; set; } = "";
    public string Body { get; set; } = "";
    public string OntvangersJson { get; set; } = "[]";
    public string RapportJson { get; set; } = "[]";
    [MaxLength(30)] public string Status { get; set; } = "Concept";
    public DateTime GewijzigdOp { get; set; } = DateTime.UtcNow;
    [ConcurrencyCheck] public Guid Version { get; set; } = Guid.NewGuid();
}
