using MacroBite.Models;

namespace MacroBite.Pages
{
    public partial class ShoppingListPage : ContentPage
    {
        private readonly ShoppingListPageModel _model;

        public ShoppingListPage(ShoppingListPageModel model)
        {
            InitializeComponent();
            _model = model;
            BindingContext = model;
        }

        private void OnItemCheckedChanged(object? sender, CheckedChangedEventArgs e)
        {
            if (sender is CheckBox cb && cb.BindingContext is ShoppingListItem item)
            {
                _model.ToggleItemCheckedCommand.Execute(item);
            }
        }
    }
}
