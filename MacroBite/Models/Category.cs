using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MacroBite.Models
{
    public partial class Category : ObservableObject
    {
        public int ID { get; set; }

        [ObservableProperty]
        private string _title = string.Empty;

        [ObservableProperty]
        private string _color = "#1B7A43";

        partial void OnColorChanged(string value)
        {
            OnPropertyChanged(nameof(ColorBrush));
            OnPropertyChanged(nameof(DisplayColor));
        }

        [JsonIgnore]
        public Color DisplayColor
        {
            get
            {
                try
                {
                    return Microsoft.Maui.Graphics.Color.FromArgb(Color);
                }
                catch
                {
                    return Microsoft.Maui.Graphics.Color.FromArgb("#1B7A43");
                }
            }
        }

        [JsonIgnore]
        public Brush ColorBrush => new SolidColorBrush(DisplayColor);

        public override string ToString() => $"{Title}";
    }
}
