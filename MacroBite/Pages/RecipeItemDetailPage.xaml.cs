namespace MacroBite.Pages
{
    public partial class RecipeItemDetailPage : ContentPage
    {
        public RecipeItemDetailPage(RecipeItemDetailPageModel model)
        {
            InitializeComponent();
            BindingContext = model;
        }
    }
}
