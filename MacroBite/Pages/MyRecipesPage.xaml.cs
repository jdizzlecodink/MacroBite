namespace MacroBite.Pages
{
    public partial class MyRecipesPage : ContentPage
    {
        public MyRecipesPage(MyRecipesPageModel model)
        {
            InitializeComponent();
            BindingContext = model;
        }
    }
}
