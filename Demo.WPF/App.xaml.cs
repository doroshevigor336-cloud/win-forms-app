using System.Globalization;
using System.Threading;
using System.Windows;
using Microsoft.Extensions.Configuration;
using Demo.WPF.ViewModels;
using Demo.WPF.Views;

namespace Demo.WPF
{
    public partial class App : Application
    {
        public IConfiguration Configuration { get; private set; } = null!;
        
        public static event EventHandler? LanguageChanged;

        public static void ChangeLanguage(string cultureName)
        {
            var culture = new CultureInfo(cultureName);
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
            
            // Updates viewmodel
            if (Current.MainWindow?.DataContext is MainViewModel viewModel)
            {
                viewModel.ResetToFirstPageAndReload();
            }
            
            LanguageChanged?.Invoke(null, EventArgs.Empty);
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            Configuration = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            var mainWindow = new MainWindow
            {
                DataContext = new MainViewModel(Configuration)
            };
            mainWindow.Show();
        }
    }
}