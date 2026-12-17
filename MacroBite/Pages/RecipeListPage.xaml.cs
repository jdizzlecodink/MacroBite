namespace MacroBite.Pages
{
    public partial class RecipeListPage : ContentPage
    {
        public RecipeListPage(RecipeListPageModel model)
        {
            BindingContext = model;
            InitializeComponent();
        }
    }
}
