using System;
using System.IO;
using System.Windows;
using Microsoft.Extensions.Configuration;
using CsvWpfApp.ViewModels;
using CsvWpfApp.Views;

namespace CsvWpfApp
{
    public partial class App : Application
    {
        public IConfiguration Configuration { get; private set; } = null!;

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