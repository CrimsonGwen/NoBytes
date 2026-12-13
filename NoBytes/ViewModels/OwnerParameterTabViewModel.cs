namespace Restaurant.ViewModels
{
    public class OwnerParameterTabViewModel
    {
        public IEnumerable<OwnerParameterItemViewModel> Parameters { get; set; } = Enumerable.Empty<OwnerParameterItemViewModel>();
        public OwnerParameterFormViewModel Form { get; set; } = new();
        public bool IsEditing { get; set; }
    }
}
