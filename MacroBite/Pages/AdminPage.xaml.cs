namespace MacroBite.Pages
{
    public partial class AdminPage : ContentPage
    {
        public AdminPage(AdminPageModel model)
        {
            InitializeComponent();
            BindingContext = model;
        }
    }
}
