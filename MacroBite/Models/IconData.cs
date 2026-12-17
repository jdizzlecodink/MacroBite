using CommunityToolkit.Mvvm.ComponentModel;

namespace MacroBite.Models
{
    public partial class IconData : ObservableObject
    {
        public string? Icon { get; set; }
        public string? Description { get; set; }

        [ObservableProperty]
        private bool _isSelected;
    }
}
