namespace Restaurant.ViewModels
{
    public class OwnerParameterFormViewModel
    {
        public int? Id { get; set; }

        [Required(ErrorMessage = "Parameternaam is verplicht.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Parameternaam moet tussen 2 en 100 tekens lang zijn.")]
        [RegularExpression(@"^[A-Za-z][A-Za-z0-9_]*$", ErrorMessage = "Gebruik alleen letters, cijfers en underscores (beginnend met een letter).")]
        [Display(Name = "Naam")]
        public string Naam { get; set; } = string.Empty;

        [Required(ErrorMessage = "Waarde is verplicht.")]
        [StringLength(500, ErrorMessage = "Waarde mag maximaal 500 tekens bevatten.")]
        [Display(Name = "Waarde")]
        public string Waarde { get; set; } = string.Empty;

        public string Beschrijving { get; set; } = string.Empty;
        public string VerwachtFormaat { get; set; } = string.Empty;
        public bool IsKernParameter { get; set; }

        [Display(Name = "Ik bevestig deze wijziging")]
        public bool Bevestigd { get; set; }
    }
}
