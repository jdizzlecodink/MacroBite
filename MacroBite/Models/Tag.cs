using System.Text.Json.Serialization;
using CommunityToolkit.Maui.Core.Extensions;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MacroBite.Models
{
    public partial class Tag : ObservableObject
    {
        public int ID { get; set; }

        [ObservableProperty]
        private string _title = string.Empty;

        [ObservableProperty]
        private string _color = "#2563EB";

        partial void OnColorChanged(string value)
        {
            OnPropertyChanged(nameof(ColorBrush));
            OnPropertyChanged(nameof(DisplayColor));
            OnPropertyChanged(nameof(DisplayDarkColor));
            OnPropertyChanged(nameof(DisplayLightColor));
        }

        [JsonIgnore]
        public Brush ColorBrush => new SolidColorBrush(DisplayColor);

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
                    return Microsoft.Maui.Graphics.Color.FromArgb("#2563EB");
                }
            }
        }

        [JsonIgnore]
        public Color DisplayDarkColor => DisplayColor.WithBlackKey(0.8);

        [JsonIgnore]
        public Color DisplayLightColor => DisplayColor.WithBlackKey(0.2);

        [JsonIgnore]
        public bool IsSelected { get; set; }
    }
}
