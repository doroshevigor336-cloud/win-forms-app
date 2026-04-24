using System.Resources;

namespace CsvWinFormsApp.Services
{
    public static class ResourceService
    {
        private static ResourceManager _resourceManager;
        
        static ResourceService()
        {
            _resourceManager = new ResourceManager("CsvWinFormsApp.Resources.LangResources", typeof(ResourceService).Assembly);
        }
        
        public static string GetString(string key)
        {
            return _resourceManager.GetString(key) ?? key;
        }
        
        // Window title
        public static string MainWindow_Title => GetString("MainWindow_Title");
        
        // Buttons for localization
        public static string Language_Russian => GetString("Language_Russian");
        public static string Language_English => GetString("Language_English");
        
        // Buttons
        public static string Import_Button => GetString("Import_Button");
        public static string Cancel_Button => GetString("Cancel_Button");
        public static string ExportExcel_Button => GetString("ExportExcel_Button");
        public static string ExportXml_Button => GetString("ExportXml_Button");
        public static string Filter_Button => GetString("Filter_Button");
        
        // Filter labels
        public static string Filter_LastName => GetString("Filter_LastName");
        public static string Filter_FirstName => GetString("Filter_FirstName");
        public static string Filter_SurName => GetString("Filter_SurName");
        public static string Filter_City => GetString("Filter_City");
        public static string Filter_Country => GetString("Filter_Country");
        public static string Filter_DateFrom => GetString("Filter_DateFrom");
        public static string Filter_DateTo => GetString("Filter_DateTo");
        public static string Filter_AllCities => GetString("Filter_AllCities");
        public static string Filter_AllCountries => GetString("Filter_AllCountries");
        
        // Pagination buttons
        public static string Pagination_Page => GetString("Pagination_Page");
        public static string Pagination_Of => GetString("Pagination_Of");
        public static string Pagination_Prev => GetString("Pagination_Prev");
        public static string Pagination_Next => GetString("Pagination_Next");
        
        // Status 
        public static string Status_Ready => GetString("Status_Ready");
        public static string Status_NoData => GetString("Status_NoData");
        public static string Status_ImportStarted => GetString("Status_ImportStarted");
        public static string Status_ImportCompleted => GetString("Status_ImportCompleted");
        public static string Status_ImportCancelled => GetString("Status_ImportCancelled");
        public static string Status_ClearingData => GetString("Status_ClearingData");
        public static string Status_FinalizingImport => GetString("Status_FinalizingImport");
        
        // Import status
        public static string Import_RecordsCount => GetString("Import_RecordsCount");
        public static string Import_Imported => GetString("Import_Imported");
        
        // Errors
        public static string Error_LoadCities => GetString("Error_LoadCities");
        public static string Error_LoadCountries => GetString("Error_LoadCountries");
        public static string Error_LoadData => GetString("Error_LoadData");
        public static string Error_Import => GetString("Error_Import");
        public static string Error_ExportExcel => GetString("Error_ExportExcel");
        public static string Error_ExportXml => GetString("Error_ExportXml");
        
        // Dialogs
        public static string Dialog_ExportExcelSuccess => GetString("Dialog_ExportExcelSuccess");
        public static string Dialog_ExportXmlSuccess => GetString("Dialog_ExportXmlSuccess");
        public static string Dialog_ImportSuccess => GetString("Dialog_ImportSuccess");
        public static string Dialog_Error => GetString("Dialog_Error");
        public static string Dialog_Info => GetString("Dialog_Info");
        
        // File Dialogs
        public static string FileDialog_SelectCsv => GetString("FileDialog_SelectCsv");
    }
}