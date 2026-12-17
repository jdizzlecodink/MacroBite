namespace MacroBite.Pages
{
    public partial class RecipeDetailPage : ContentPage
    {
        public RecipeDetailPage(RecipeDetailPageModel model)
        {
            InitializeComponent();
            BindingContext = model;
        }
    }
}
