using MacroBite.Models;

namespace MacroBite.Pages.Modals
{
    public partial class StepModalPage : ContentPage
    {
        private readonly TaskCompletionSource<ItemModalResult> _tcs = new();

        private StepModalPage(int stepNumber, RecipeItem? existingItem, bool allowDelete)
        {
            InitializeComponent();
            int safeNumber = Math.Max(1, stepNumber);
            StepBadgeLabel.Text = $"Step {safeNumber}";

            if (existingItem is not null)
            {
                HeaderTitleLabel.Text = $"Edit Step {safeNumber}";
                ConfirmButton.Text = "Update Step";
                DeleteButton.IsVisible = allowDelete;
                InstructionEditor.Text = existingItem.Title;
            }
        }

        public static async Task<ItemModalResult> ShowAsync(int stepNumber, RecipeItem? existingItem = null, bool allowDelete = false)
        {
            var modal = new StepModalPage(stepNumber, existingItem, allowDelete);
            await Shell.Current.Navigation.PushModalAsync(modal, animated: true);
            return await modal._tcs.Task;
        }

        private void OnTextChanged(object? sender, TextChangedEventArgs e)
        {
            ErrorLabel.IsVisible = false;
        }

        private void OnTimeChipClicked(object? sender, EventArgs e)
        {
            if (sender is not Button btn)
                return;

            var duration = btn.Text.Replace("+ ", "").Trim();
            var current = (InstructionEditor.Text ?? string.Empty).TrimEnd();
            InstructionEditor.Text = string.IsNullOrEmpty(current)
                ? $"Cook for {duration}"
                : $"{current} ({duration})";
        }

        private async void OnConfirmClicked(object? sender, EventArgs e)
        {
            var text = (InstructionEditor.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                ErrorLabel.Text = "Please enter the cooking instruction.";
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
