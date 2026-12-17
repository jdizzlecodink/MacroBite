using System.Windows.Input;
using MacroBite.Models;

namespace MacroBite.Pages.Controls
{
    public partial class RecipeItemView
    {
        public RecipeItemView()
        {
            InitializeComponent();
        }

        public static readonly BindableProperty ItemCompletedCommandProperty = BindableProperty.Create(
            nameof(ItemCompletedCommand),
            typeof(ICommand),
            typeof(RecipeItemView),
            null);

        public ICommand ItemCompletedCommand
        {
            get => (ICommand)GetValue(ItemCompletedCommandProperty);
            set => SetValue(ItemCompletedCommandProperty, value);
        }

        private void CheckBox_CheckedChanged(object sender, CheckedChangedEventArgs e)
        {
            var checkbox = (CheckBox)sender;

            if (checkbox.BindingContext is not RecipeItem item)
                return;

            if (item.IsCompleted == e.Value)
                return;

            item.IsCompleted = e.Value;
            ItemCompletedCommand?.Execute(item);
        }
    }
}
