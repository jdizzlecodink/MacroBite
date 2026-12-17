namespace MacroBite.Pages.Modals
{
    public partial class ColorPickerModalPage : ContentPage
    {
        private static readonly string[] Swatches =
        [
            "#1B7A43", "#22C55E", "#10B981", "#0D9488", "#06B6D4",
            "#2563EB", "#3B82F6", "#6366F1", "#7C3AED", "#9333EA",
            "#DB2777", "#E11D48", "#EF4444", "#EA580C", "#F97316",
            "#D97706", "#EAB308", "#84CC16", "#64748B", "#A855F7"
        ];

        private readonly TaskCompletionSource<string?> _tcs = new();
        private bool _updatingControls;
        private string _selectedHex = "#1B7A43";

        private ColorPickerModalPage(string initialHex, string itemLabel)
        {
            InitializeComponent();
            ModalTitleLabel.Text = string.IsNullOrWhiteSpace(itemLabel) ? "Choose Color" : $"Color for {itemLabel}";
            PreviewNameLabel.Text = string.IsNullOrWhiteSpace(itemLabel) ? "Selected Color" : itemLabel;

            BuildSwatches();
            SetColorFromHex(initialHex, updateHexEntry: true);
        }

        public static async Task<string?> ShowAsync(string initialHex, string itemLabel)
        {
            var page = new ColorPickerModalPage(initialHex, itemLabel);
            await Shell.Current.Navigation.PushModalAsync(page, animated: true);
            return await page._tcs.Task;
        }

        private void BuildSwatches()
        {
            SwatchesContainer.Children.Clear();
            foreach (var hex in Swatches)
            {
                var swatchColor = Color.FromArgb(hex);
                var border = new Border
                {
                    HeightRequest = 34,
                    WidthRequest = 34,
                    Margin = new Thickness(0, 0, 8, 8),
                    Padding = 0,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                    StrokeThickness = 2,
                    Stroke = Colors.Transparent,
                    Background = new SolidColorBrush(swatchColor)
                };

                var tap = new TapGestureRecognizer();
                tap.Tapped += (_, _) => SetColorFromHex(hex, updateHexEntry: true);
                border.GestureRecognizers.Add(tap);
                SwatchesContainer.Children.Add(border);
            }
        }

        private void SetColorFromHex(string hex, bool updateHexEntry)
        {
            if (string.IsNullOrWhiteSpace(hex))
                hex = "#1B7A43";

            if (!hex.StartsWith('#'))
                hex = "#" + hex;

            Color parsed;
            try
            {
                parsed = Color.FromArgb(hex);
            }
            catch
            {
                return;
            }

            _selectedHex = $"#{(int)Math.Round(parsed.Red * 255):X2}{(int)Math.Round(parsed.Green * 255):X2}{(int)Math.Round(parsed.Blue * 255):X2}";

            _updatingControls = true;
            try
            {
                int r = (int)Math.Round(parsed.Red * 255);
                int g = (int)Math.Round(parsed.Green * 255);
                int b = (int)Math.Round(parsed.Blue * 255);

                RedSlider.Value = r;
                GreenSlider.Value = g;
                BlueSlider.Value = b;
                RedValueLabel.Text = r.ToString();
                GreenValueLabel.Text = g.ToString();
                BlueValueLabel.Text = b.ToString();

                PreviewBorder.Background = new SolidColorBrush(parsed);
                PreviewHexLabel.Text = _selectedHex;

                if (updateHexEntry)
                    HexEntry.Text = _selectedHex;
            }
            finally
            {
                _updatingControls = false;
            }
        }

        private void OnRgbSliderChanged(object? sender, ValueChangedEventArgs e)
        {
            if (_updatingControls)
                return;

            int r = (int)Math.Round(RedSlider.Value);
            int g = (int)Math.Round(GreenSlider.Value);
            int b = (int)Math.Round(BlueSlider.Value);
            SetColorFromHex($"#{r:X2}{g:X2}{b:X2}", updateHexEntry: true);
        }

        private void OnHexEntryChanged(object? sender, TextChangedEventArgs e)
        {
            if (_updatingControls)
                return;

            var text = (e.NewTextValue ?? string.Empty).Trim();
            if (text.Length == 7 && text.StartsWith('#'))
            {
                SetColorFromHex(text, updateHexEntry: false);
            }
        }

        private async void OnApplyClicked(object? sender, EventArgs e)
        {
            await Shell.Current.Navigation.PopModalAsync(animated: true);
            _tcs.TrySetResult(_selectedHex);
        }

        private async void OnCancelClicked(object? sender, EventArgs e)
        {
            await Shell.Current.Navigation.PopModalAsync(animated: true);
            _tcs.TrySetResult(null);
        }

        protected override bool OnBackButtonPressed()
        {
            _tcs.TrySetResult(null);
            return base.OnBackButtonPressed();
        }
    }
}
