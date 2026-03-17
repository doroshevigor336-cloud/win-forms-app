using System;
using System.Collections.ObjectModel;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Win32;
using CsvWpfApp.Models;
using CsvWpfApp.Services;

namespace CsvWpfApp.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private readonly AppDbContext _dbContext;
        private readonly FilterService _filterService;
        private readonly ExcelExportService _excelExportService;
        private readonly XmlExportService _xmlExportService;
        private readonly string _connectionString;
        private const int BATCH_SIZE = 5000;

        // Collections for data showcases
        private ObservableCollection<Record> _records = new();
        private ObservableCollection<string> _cities = new();
        private ObservableCollection<string> _countries = new();

        // Properties for filtration
        private string _selectedCity = "(Все города)";
        private string _selectedCountry = "(Все страны)";
        private string _firstName = string.Empty;
        private string _lastName = string.Empty;
        private string _surName = string.Empty;
        private DateTime _dateFrom;
        private DateTime _dateTo;

        // Status properties
        private string _statusMessage = string.Empty;
        private int _progressValue;
        private bool _isProgressVisible;

        // Property for buttons availability
        private bool _isImporting;
        private CancellationTokenSource? _cancellationTokenSource;


        public MainViewModel(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") 
                ?? throw new InvalidOperationException("Connection string not found");
            _dbContext = new AppDbContext();
            _filterService = new FilterService(_dbContext);
            _excelExportService = new ExcelExportService(_filterService);
            _xmlExportService = new XmlExportService(_filterService);

            // Commands
            ImportCommand = new RelayCommand(ExecuteImport, CanExecuteImport);
            FilterCommand = new RelayCommand(ExecuteFilter);
            ExportExcelCommand = new RelayCommand(ExecuteExportExcel);
            ExportXmlCommand = new RelayCommand(ExecuteExportXml);
            CancelCommand = new RelayCommand(ExecuteCancel, CanExecuteCancel);

            // Standart values
            _dateFrom = DateTime.Today.AddMonths(-1);
            _dateTo = DateTime.Today;

            LoadFilters();
            LoadData();
        }

        // Collections for data showcases
        public ObservableCollection<Record> Records
        {
            get => _records;
            set => SetProperty(ref _records, value);
        }

        public ObservableCollection<string> Cities
        {
            get => _cities;
            set => SetProperty(ref _cities, value);
        }

        public ObservableCollection<string> Countries
        {
            get => _countries;
            set => SetProperty(ref _countries, value);
        }

        // Properties for filtration
        public string SelectedCity
        {
            get => _selectedCity;
            set
            {
                if (SetProperty(ref _selectedCity, value))
                    LoadData();
            }
        }

        public string SelectedCountry
        {
            get => _selectedCountry;
            set
            {
                if (SetProperty(ref _selectedCountry, value))
                    LoadData();
            }
        }

        public string FirstName
        {
            get => _firstName;
            set
            {
                if (SetProperty(ref _firstName, value))
                    LoadData();
            }
        }

        public string LastName
        {
            get => _lastName;
            set
            {
                if (SetProperty(ref _lastName, value))
                    LoadData();
            }
        }

        public string SurName
        {
            get => _surName;
            set
            {
                if (SetProperty(ref _surName, value))
                    LoadData();
            }
        }

        public DateTime DateFrom
        {
            get => _dateFrom;
            set
            {
                if (SetProperty(ref _dateFrom, value))
                    LoadData();
            }
        }

        public DateTime DateTo
        {
            get => _dateTo;
            set
            {
                if (SetProperty(ref _dateTo, value))
                    LoadData();
            }
        }

        // Properties for status
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public int ProgressValue
        {
            get => _progressValue;
            set => SetProperty(ref _progressValue, value);
        }

        public bool IsProgressVisible
        {
            get => _isProgressVisible;
            set => SetProperty(ref _isProgressVisible, value);
        }

        // Properties for button unavailability
        public bool IsImporting
        {
            get => _isImporting;
            set
            {
                if (SetProperty(ref _isImporting, value))
                    CommandManager.InvalidateRequerySuggested();
            }
        }

        // Commands
        public ICommand ImportCommand { get; }
        public ICommand FilterCommand { get; }
        public ICommand ExportExcelCommand { get; }
        public ICommand ExportXmlCommand { get; }
        public ICommand CancelCommand { get; }

        private bool CanExecuteImport(object? parameter) => !IsImporting;
        private bool CanExecuteCancel(object? parameter) => IsImporting;

        private void ExecuteCancel(object? parameter)
        {
            _cancellationTokenSource?.Cancel();
        }

        // CSV import
        private async void ExecuteImport(object? parameter)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                Title = "Выберите CSV файл"
            };

            if (dialog.ShowDialog() != true) return;

            IsImporting = true;
            IsProgressVisible = true;
            _cancellationTokenSource = new CancellationTokenSource();

            try
            {
                var filePath = dialog.FileName;
                var fileInfo = new FileInfo(filePath);

                StatusMessage = "Начало импорта";
                ProgressValue = 0;

                // Counts lines for the progressbar
                var totalLines = await CountLinesAsync(filePath, _cancellationTokenSource.Token);
                StatusMessage = $"Обработка файла ({totalLines:N0} строк)";

                // Import function
                var importedCount = await ImportCsvOptimizedAsync(filePath, totalLines, _cancellationTokenSource.Token);

                // If the import is successful 
                if (!_cancellationTokenSource.IsCancellationRequested)
                {
                    StatusMessage = $"Импорт завершен: {importedCount:N0} записей";
                    
                    // Updates filters and data
                    LoadFilters();
                    LoadData();
                }
            }

            // If cancelled
            catch (OperationCanceledException)
            {
                StatusMessage = "Импорт отменен";
            }

            // If an error occurs
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка: {ex.Message}";
            }

            finally
            {
                IsImporting = false;
                IsProgressVisible = false;
                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = null;
            }
        }

        // Function that counts lines for progressbar
        private async Task<int> CountLinesAsync(string filePath, CancellationToken cancellationToken)
        {
            return await Task.Run(() =>
            {
                var count = 0;
                using var reader = new StreamReader(filePath);
                while (reader.ReadLine() != null)
                {
                    count++;
                    if (count % 10000 == 0 && cancellationToken.IsCancellationRequested)
                        break;
                }
                return count;
            }, cancellationToken);
        }

        // A function for CSV import
        private async Task<int> ImportCsvOptimizedAsync(string filePath, int totalLines, CancellationToken cancellationToken)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            StatusMessage = "Очистка старых данных";
            await ClearTableAsync(connection, cancellationToken);

            await CreateTempTableAsync(connection, cancellationToken);

            using var reader = new StreamReader(filePath);
            await reader.ReadLineAsync();

            var dataTable = new DataTable();
            dataTable.Columns.Add("Date", typeof(DateTime));
            dataTable.Columns.Add("FirstName", typeof(string));
            dataTable.Columns.Add("LastName", typeof(string));
            dataTable.Columns.Add("SurName", typeof(string));
            dataTable.Columns.Add("City", typeof(string));
            dataTable.Columns.Add("Country", typeof(string));

            var importedCount = 0;
            var batchCount = 0;

            string line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                var cols = line.Split(';');
                if (cols.Length < 6) continue;

                try
                {
                    var row = dataTable.NewRow();
                    row["Date"] = DateTime.Parse(cols[0].Trim());
                    row["FirstName"] = cols[1].Trim();
                    row["LastName"] = cols[2].Trim();
                    row["SurName"] = cols[3].Trim();
                    row["City"] = cols[4].Trim();
                    row["Country"] = cols[5].Trim();
                    dataTable.Rows.Add(row);

                    importedCount++;
                    batchCount++;

                    if (batchCount >= BATCH_SIZE)
                    {
                        await BulkInsertAsync(connection, dataTable, cancellationToken);

                        ProgressValue = (int)((double)importedCount / totalLines * 100);
                        StatusMessage = $"Импортировано {importedCount:N0} из {totalLines - 1:N0} строк";

                        dataTable.Clear();
                        batchCount = 0;
                    }
                }
                catch (FormatException)
                {
                    continue;
                }
            }

            // Final batch and import info 
            if (!cancellationToken.IsCancellationRequested && dataTable.Rows.Count > 0)
            {
                await BulkInsertAsync(connection, dataTable, cancellationToken);
                ProgressValue = (int)((double)importedCount / totalLines * 100);
                StatusMessage = $"Импортировано {importedCount:N0} из {totalLines - 1:N0} строк";
            }

            if (!cancellationToken.IsCancellationRequested && importedCount > 0)
            {
                StatusMessage = "Завершение импорта";
                await MergeTempTableAsync(connection, cancellationToken);
            }

            return importedCount;
        }

        private async Task ClearTableAsync(SqlConnection connection, CancellationToken cancellationToken)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "TRUNCATE TABLE Records";
            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        // Function is used to clear tables
        private async Task CreateTempTableAsync(SqlConnection connection, CancellationToken cancellationToken)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                IF OBJECT_ID('tempdb..#TempRecords') IS NOT NULL
                    DROP TABLE #TempRecords;
                    
                CREATE TABLE #TempRecords (
                    Date DATETIME,
                    FirstName NVARCHAR(100),
                    LastName NVARCHAR(100),
                    SurName NVARCHAR(100),
                    City NVARCHAR(100),
                    Country NVARCHAR(100)
                )";
            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        // Bulk insert is used for more optimized processes
        private async Task BulkInsertAsync(SqlConnection connection, DataTable dataTable, CancellationToken cancellationToken)
        {
            using var bulkCopy = new SqlBulkCopy(connection)
            {
                DestinationTableName = "#TempRecords",
                BatchSize = BATCH_SIZE,
                BulkCopyTimeout = 60
            };

            bulkCopy.ColumnMappings.Add("Date", "Date");
            bulkCopy.ColumnMappings.Add("FirstName", "FirstName");
            bulkCopy.ColumnMappings.Add("LastName", "LastName");
            bulkCopy.ColumnMappings.Add("SurName", "SurName");
            bulkCopy.ColumnMappings.Add("City", "City");
            bulkCopy.ColumnMappings.Add("Country", "Country");

            await bulkCopy.WriteToServerAsync(dataTable, cancellationToken);
        }

        // This function merges tables during bulk inserts
        private async Task MergeTempTableAsync(SqlConnection connection, CancellationToken cancellationToken)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO Records (Date, FirstName, LastName, SurName, City, Country)
                SELECT Date, FirstName, LastName, SurName, City, Country
                FROM #TempRecords
                
                DROP TABLE #TempRecords";
            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        // Filter
        private void ExecuteFilter(object? parameter)
        {
            LoadData();
        }

        // Excel export
        private async void ExecuteExportExcel(object? parameter)
        {
            IsImporting = true;
            try
            {
                await _excelExportService.ExportWithDialogAsync(
                    dateFrom: DateFrom,
                    dateTo: DateTo,
                    city: SelectedCity != "(Все города)" ? SelectedCity : null,
                    country: SelectedCountry != "(Все страны)" ? SelectedCountry : null,
                    firstName: string.IsNullOrWhiteSpace(FirstName) ? null : FirstName,
                    lastName: string.IsNullOrWhiteSpace(LastName) ? null : LastName,
                    surName: string.IsNullOrWhiteSpace(SurName) ? null : SurName);

                StatusMessage = "Экспорт в Excel завершен";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка: {ex.Message}";
            }
            finally
            {
                IsImporting = false;
            }
        }

        // XML export
        private async void ExecuteExportXml(object? parameter)
        {
            IsImporting = true;
            try
            {
                await _xmlExportService.ExportWithDialogAsync(
                    dateFrom: DateFrom,
                    dateTo: DateTo,
                    city: SelectedCity != "(Все города)" ? SelectedCity : null,
                    country: SelectedCountry != "(Все страны)" ? SelectedCountry : null,
                    firstName: string.IsNullOrWhiteSpace(FirstName) ? null : FirstName,
                    lastName: string.IsNullOrWhiteSpace(LastName) ? null : LastName,
                    surName: string.IsNullOrWhiteSpace(SurName) ? null : SurName);

                StatusMessage = "Экспорт в XML завершен";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка: {ex.Message}";
            }
            finally
            {
                IsImporting = false;
            }
        }

        // Loads filters
        private void LoadFilters()
        {
            try
            {
                Cities = new ObservableCollection<string>(
                    _dbContext.Records
                        .Select(r => r.City)
                        .Where(c => c != null)
                        .Distinct()
                        .OrderBy(c => c)
                        .ToList()!);
                Cities.Insert(0, "(Все города)");
                SelectedCity = "(Все города)";

                Countries = new ObservableCollection<string>(
                    _dbContext.Records
                        .Select(r => r.Country)
                        .Where(c => c != null)
                        .Distinct()
                        .OrderBy(c => c)
                        .ToList()!);
                Countries.Insert(0, "(Все страны)");
                SelectedCountry = "(Все страны)";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка загрузки фильтров: {ex.Message}";
            }
        }

        // Loads data
        private void LoadData()
        {
            try
            {
                var query = _filterService.ApplyFilters(
                    dateFrom: DateFrom,
                    dateTo: DateTo,
                    city: SelectedCity != "(Все города)" ? SelectedCity : null,
                    country: SelectedCountry != "(Все страны)" ? SelectedCountry : null,
                    firstName: string.IsNullOrWhiteSpace(FirstName) ? null : FirstName,
                    lastName: string.IsNullOrWhiteSpace(LastName) ? null : LastName,
                    surName: string.IsNullOrWhiteSpace(SurName) ? null : SurName);

                query = query.OrderBy(r => r.Id);

                var records = query
                    .Take(1000000)
                    .ToList();

                Records = new ObservableCollection<Record>(records);
                StatusMessage = $"Загружено {records.Count} записей";
            }

            // If an error occurs
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка загрузки: {ex.Message}";
            }
        }
    }
}