namespace MacroBite.Pages
{
    public partial class AuthPage : ContentPage
    {
        public AuthPage(AuthPageModel model)
        {
            InitializeComponent();
            BindingContext = model;
        }
    }
}
