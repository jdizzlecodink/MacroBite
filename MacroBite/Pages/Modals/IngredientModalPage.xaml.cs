using MacroBite.Models;

namespace MacroBite.Pages.Modals
{
    public enum ItemModalAction
    {
        Cancelled,
        Confirmed,
        Deleted
    }

    public record ItemModalResult(ItemModalAction Action, string Text);

    public partial class IngredientModalPage : ContentPage
    {
        private static readonly string[] Units = ["g", "oz", "cup", "tbsp", "tsp", "ml", "scoop", "pcs", "none"];

        private readonly TaskCompletionSource<ItemModalResult> _tcs = new();
        private string _selectedUnit = "g";

        private IngredientModalPage(RecipeItem? existingItem, bool allowDelete)
        {
            InitializeComponent();

            if (existingItem is not null)
            {
                HeaderTitleLabel.Text = "Edit Ingredient";
                ConfirmButton.Text = "Update Ingredient";
                DeleteButton.IsVisible = allowDelete;
                ParseExistingIngredient(existingItem.Title);
            }

            BuildUnitChips();
            UpdatePreview();
        }

        public static async Task<ItemModalResult> ShowAsync(RecipeItem? existingItem = null, bool allowDelete = false)
        {
            var modal = new IngredientModalPage(existingItem, allowDelete);
            await Shell.Current.Navigation.PushModalAsync(modal, animated: true);
            return await modal._tcs.Task;
        }

        private void ParseExistingIngredient(string title)
        {
            var trimmed = title.Trim();
            var parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length >= 3 && Units.Any(u => u.Equals(parts[1], StringComparison.OrdinalIgnoreCase)))
            {
                AmountEntry.Text = parts[0];
                _selectedUnit = Units.First(u => u.Equals(parts[1], StringComparison.OrdinalIgnoreCase));
                IngredientEntry.Text = string.Join(" ", parts.Skip(2));
            }
            else if (parts.Length >= 2 && (char.IsDigit(parts[0][0]) || parts[0].Contains('/')))
            {
                AmountEntry.Text = parts[0];
                _selectedUnit = "none";
                IngredientEntry.Text = string.Join(" ", parts.Skip(1));
            }
            else
            {
                AmountEntry.Text = string.Empty;
                _selectedUnit = "none";
                IngredientEntry.Text = trimmed;
            }
        }

        private void BuildUnitChips()
        {
            UnitsContainer.Children.Clear();
            foreach (var unit in Units)
            {
                bool selected = unit.Equals(_selectedUnit, StringComparison.OrdinalIgnoreCase);
                var chip = new Border
                {
                    HeightRequest = 32,
                    Margin = new Thickness(0, 0, 6, 6),
                    Padding = new Thickness(12, 0),
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 },
                    StrokeThickness = selected ? 0 : 1,
                    Stroke = Color.FromArgb("#3E5248"),
                    Background = new SolidColorBrush(selected ? Color.FromArgb("#1B7A43") : Color.FromArgb("#222D28")),
                    Content = new Label
                    {
                        Text = unit,
                        FontSize = 12,
                        FontFamily = "OpenSansSemibold",
                        TextColor = selected ? Colors.White : Color.FromArgb("#B0C2B7"),
                        VerticalOptions = LayoutOptions.Center,
                        VerticalTextAlignment = TextAlignment.Center
                    }
                };

                var tap = new TapGestureRecognizer();
                tap.Tapped += (_, _) =>
                {
                    _selectedUnit = unit;
                    BuildUnitChips();
                    UpdatePreview();
                };
                chip.GestureRecognizers.Add(tap);
                UnitsContainer.Children.Add(chip);
            }
        }

        private string ComposeIngredientText()
        {
            var amount = (AmountEntry.Text ?? string.Empty).Trim();
            var name = (IngredientEntry.Text ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;

            if (string.IsNullOrWhiteSpace(amount))
                return name;

            return _selectedUnit == "none"
                ? $"{amount} {name}"
                : $"{amount} {_selectedUnit} {name}";
        }

        private void UpdatePreview()
        {
            var composed = ComposeIngredientText();
            PreviewLabel.Text = string.IsNullOrWhiteSpace(composed)
                ? "Enter an ingredient above..."
                : composed;
        }

        private void OnFieldsChanged(object? sender, TextChangedEventArgs e)
        {
            ErrorLabel.IsVisible = false;
            UpdatePreview();
        }

        private async void OnConfirmClicked(object? sender, EventArgs e)
        {
            var text = ComposeIngredientText();
            if (string.IsNullOrWhiteSpace(text))
            {
                ErrorLabel.Text = "Please enter an ingredient name.";
                ErrorLabel.IsVisible = true;
                return;
            }

            await Shell.Current.Navigation.PopModalAsync(animated: true);
            _tcs.TrySetResult(new ItemModalResult(ItemModalAction.Confirmed, text));
        }

        private async void OnDeleteClicked(object? sender, EventArgs e)
        {
            await Shell.Current.Navigation.PopModalAsync(animated: true);
            _tcs.TrySetResult(new ItemModalResult(ItemModalAction.Deleted, string.Empty));
        }

        private async void OnCloseClicked(object? sender, EventArgs e)
        {
            await Shell.Current.Navigation.PopModalAsync(animated: true);
            _tcs.TrySetResult(new ItemModalResult(ItemModalAction.Cancelled, string.Empty));
        }

        protected override bool OnBackButtonPressed()
        {
            _tcs.TrySetResult(new ItemModalResult(ItemModalAction.Cancelled, string.Empty));
            return base.OnBackButtonPressed();
        }
    }
}
