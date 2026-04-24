using System.Globalization;
using System.Threading;

namespace CsvWinFormsApp
{
    internal static class Program
    {
        // Event for language
        public static event EventHandler? LanguageChanged;
        
        // Method for language
        public static void ChangeLanguage(string cultureName)
        {
            var culture = new CultureInfo(cultureName);
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
            
            LanguageChanged?.Invoke(null, EventArgs.Empty);
        }
        
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new Form1());
        }
    }
}