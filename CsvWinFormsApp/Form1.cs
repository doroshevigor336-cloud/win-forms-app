using System;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using CsvWinFormsApp.Services;

// Added 'using' for configuration files
using Microsoft.Extensions.Configuration;
using System.IO;

namespace CsvWinFormsApp
{
    public partial class Form1 : Form
    {
        private readonly string _connectionString;
        private Stopwatch _stopwatch;
        private CancellationTokenSource _cancellationTokenSource;
        private AppDbContext _dbContext;
        
        // Initialization of services
        private FilterService _filterService;
        private ExcelExportService _excelExportService;
        private XmlExportService _xmlExportService;
        
        public Form1()
        {
            // Initializes components from the designer
            InitializeComponent();
            
            // Connection to a database with appsettings file
            var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();
        
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _dbContext = new AppDbContext();
            
            // Initialization of services
            _filterService = new FilterService(_dbContext);
            _excelExportService = new ExcelExportService(_filterService);
            _xmlExportService = new XmlExportService(_filterService);
        }
        
        // Loads Form1 and sets up filters
        private void Form1_Load(object sender, EventArgs e)
        {
            // Sets up data filter
            dateTimePickerFrom.Value = DateTime.Today.AddMonths(-1);
            dateTimePickerTo.Value = DateTime.Today;
            
            // Sets up city and country filters
            LoadCitiesForFilter();
            LoadCountriesForFilter();
            
            // Sets up data
            LoadData();
        }
        
        // Uses Entity Framework to create SQL request and set up the ComboBox for city filters
        private void LoadCitiesForFilter()
        {
            try
            {
                var cities = _dbContext.Records
                    .Select(r => r.City)
                    .Distinct()
                    .OrderBy(c => c)
                    .ToList();
                
                comboBoxCity.Items.Clear();
                comboBoxCity.Items.Add("(Все города)");
                comboBoxCity.Items.AddRange(cities.ToArray());
                comboBoxCity.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки городов: {ex.Message}", 
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        // Uses Entity Framework to create SQL request and set up the ComboBox for country filters
        private void LoadCountriesForFilter()
        {
            try
            {
                var countries = _dbContext.Records
                    .Select(r => r.Country)
                    .Distinct()
                    .OrderBy(c => c)
                    .ToList();
                
                comboBoxCountry.Items.Clear();
                comboBoxCountry.Items.Add("(Все страны)");
                comboBoxCountry.Items.AddRange(countries.ToArray());
                comboBoxCountry.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки стран: {ex.Message}", 
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        private void LoadData()
        {
            try
            {
                // Uses filters to select correct data with all fields
                var query = _filterService.ApplyFilters(
                    dateFrom: dateTimePickerFrom.Value,
                    dateTo: dateTimePickerTo.Value,
                    city: comboBoxCity.SelectedIndex > 0 ? comboBoxCity.Text : null,
                    country: comboBoxCountry.SelectedIndex > 0 ? comboBoxCountry.Text : null,
                    firstName: !string.IsNullOrWhiteSpace(txtFirstName.Text) ? txtFirstName.Text : null,
                    lastName: !string.IsNullOrWhiteSpace(txtLastName.Text) ? txtLastName.Text : null,
                    surName: !string.IsNullOrWhiteSpace(txtSurName.Text) ? txtSurName.Text : null);

                    query = query.OrderBy(r => r.Id);
                
                // Selects 1000000
                var records = query
                    .Take(1000000)
                    .ToList();
                
                // Sets up DataGrid
                dataGridView.DataSource = records;
                dataGridView.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                
                lblStatus.Text = $"Загружено {records.Count} записей";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", 
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        // This function imports data if the button is pressed
        private async void btnImport_Click(object sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog();
            ofd.Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*";
            ofd.Title = "Выберите CSV файл";
            
            if (ofd.ShowDialog() != DialogResult.OK) return;
            
            var path = ofd.FileName;
            var fileInfo = new FileInfo(path);
            
            // UI changes
            btnImport.Enabled = false;
            btnCancel.Enabled = true;
            progressBar.Visible = true;
            progressBar.Value = 0;
            lblStatus.Text = "Начало импорта";
            
            _stopwatch = Stopwatch.StartNew();
            _cancellationTokenSource = new CancellationTokenSource();
            
            try
            {
                // Counts lines for ProgressBar (because its easier to understand)
                var totalLines = await CountLinesAsync(path);
                lblStatus.Text = $"Обработка файла ({totalLines:N0} строк)";
                
                // Uses optimized import for large files
                var importedCount = await ImportCsvOptimizedAsync(path, totalLines, _cancellationTokenSource.Token);
                
                if (!_cancellationTokenSource.IsCancellationRequested)
                {
                    _stopwatch.Stop();
                    lblStatus.Text = $"Импорт завершен за {_stopwatch.Elapsed:mm\\:ss}";
                    MessageBox.Show($"Успешно импортировано {importedCount:N0} записей", 
                        "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    
                    // Updates data and filters
                    LoadCitiesForFilter();
                    LoadCountriesForFilter();
                    LoadData();
                }
            }
            // Stops if import is cancelled
            catch (OperationCanceledException)
            {
                lblStatus.Text = "Импорт отменен";
            }
            // Stops in case of an error
            catch (Exception ex)
            {
                lblStatus.Text = $"Ошибка: {ex.Message}";
                MessageBox.Show($"Ошибка импорта: {ex.Message}", 
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // UI changes
                btnImport.Enabled = true;
                btnCancel.Enabled = false;
                progressBar.Visible = false;
                _cancellationTokenSource?.Dispose();
            }
        }
        
        // This function counts lines in the file
        private async Task<int> CountLinesAsync(string filePath)
        {
            return await Task.Run(() =>
            {
                var count = 0;
                using var reader = new StreamReader(filePath);
                while (reader.ReadLine() != null) count++;
                return count;
            });
        }
        
        // Optimized import
        private async Task<int> ImportCsvOptimizedAsync(string filePath, int totalLines, CancellationToken cancellationToken)
        {

            // Uses smaller temporary tables for more optimized import
            const int batchSize = 5000;
            
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
            
            // Clears previous temporary table
            lblStatus.Text = "Очистка старых данных";
            await ClearTableAsync(connection, cancellationToken);
            
            // Creates a new table
            await CreateTempTableAsync(connection, cancellationToken);
            
            using var reader = new StreamReader(filePath);
            
            // Skips headlines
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
                
                // Adds a string to the DataTable
                var row = dataTable.NewRow();
                try
                {
                    row["Date"] = DateTime.Parse(cols[0].Trim());
                    row["FirstName"] = cols[1].Trim();
                    row["LastName"] = cols[2].Trim();
                    row["SurName"] = cols[3].Trim();
                    row["City"] = cols[4].Trim();
                    row["Country"] = cols[5].Trim();
                    dataTable.Rows.Add(row);
                }
                catch (FormatException)
                {
                    // Skips lines with errors
                    continue;
                }
                
                importedCount++;
                batchCount++;
                
                // Loads data to the database
                if (batchCount >= batchSize)
                {
                    await BulkInsertAsync(connection, dataTable, cancellationToken);
                    
                    // Updates UI
                    progressBar.Value = (int)((double)importedCount / totalLines * 100);
                    lblStatus.Text = $"Импортировано {importedCount:N0} из {totalLines - 1:N0} строк";
                    
                    // Clears DataTable
                    dataTable.Clear();
                    batchCount = 0;
                }
            }
            
            // If there is any data left, works with it
            if (!cancellationToken.IsCancellationRequested && dataTable.Rows.Count > 0)
            {
                await BulkInsertAsync(connection, dataTable, cancellationToken);
                
                // Updates UI
                progressBar.Value = (int)((double)importedCount / totalLines * 100);
                lblStatus.Text = $"Импортировано {importedCount:N0} из {totalLines - 1:N0} строк";
            }
            
            // Imports data from the temporary table to the main table
            if (!cancellationToken.IsCancellationRequested && importedCount > 0)
            {
                lblStatus.Text = "Финализация импорта";
                await MergeTempTableAsync(connection, cancellationToken);
            }
            
            return importedCount;
        }
        
        // This function clears the table
        private async Task ClearTableAsync(SqlConnection connection, CancellationToken cancellationToken)
        {
            var command = connection.CreateCommand();
            command.CommandText = "TRUNCATE TABLE Records";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        
        private async Task CreateTempTableAsync(SqlConnection connection, CancellationToken cancellationToken)
        {
            var command = connection.CreateCommand();

            // This deletes the old table and creates a new one
            command.CommandText = @"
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
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        

        // Copies data from one table to another
        private async Task BulkInsertAsync(SqlConnection connection, DataTable dataTable, CancellationToken cancellationToken)
        {
            if (dataTable.Rows.Count == 0) return;
            
            using var bulkCopy = new SqlBulkCopy(connection)
            {
                DestinationTableName = "#TempRecords",
                BatchSize = 5000,
                BulkCopyTimeout = 60
            };
            
            // Links columns
            bulkCopy.ColumnMappings.Add("Date", "Date");
            bulkCopy.ColumnMappings.Add("FirstName", "FirstName");
            bulkCopy.ColumnMappings.Add("LastName", "LastName");
            bulkCopy.ColumnMappings.Add("SurName", "SurName");
            bulkCopy.ColumnMappings.Add("City", "City");
            bulkCopy.ColumnMappings.Add("Country", "Country");
            
            // Copies all data using only one operation
            await bulkCopy.WriteToServerAsync(dataTable, cancellationToken);
        }
        
        private async Task MergeTempTableAsync(SqlConnection connection, CancellationToken cancellationToken)
        {
            var command = connection.CreateCommand();

            // Copies data from temporary table to the main table
            command.CommandText = @"
                INSERT INTO Records (Date, FirstName, LastName, SurName, City, Country)
                SELECT Date, FirstName, LastName, SurName, City, Country
                FROM #TempRecords
                
                DROP TABLE #TempRecords";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        
        private void BtnCancel_Click(object sender, EventArgs e)
        {

            // Cancels import if the button is pressed
            _cancellationTokenSource?.Cancel();
            btnCancel.Enabled = false;
        }
        
        private void btnFilter_Click(object sender, EventArgs e)
        {

            // Loads data to the table using filters
            LoadData();
        }
        
        private async void btnExportExcel_Click(object sender, EventArgs e)
        {

            // Blocks the button
            btnExportExcel.Enabled = false;
            
            try
            {

                // Uses the export service with filters from the main table
                var success = await _excelExportService.ExportWithDialogAsync(
                    dateFrom: dateTimePickerFrom.Value,
                    dateTo: dateTimePickerTo.Value,
                    city: comboBoxCity.SelectedIndex > 0 ? comboBoxCity.Text : null,
                    country: comboBoxCountry.SelectedIndex > 0 ? comboBoxCountry.Text : null,
                    firstName: !string.IsNullOrWhiteSpace(txtFirstName.Text) ? txtFirstName.Text : null,
                    lastName: !string.IsNullOrWhiteSpace(txtLastName.Text) ? txtLastName.Text : null,
                    surName: !string.IsNullOrWhiteSpace(txtSurName.Text) ? txtSurName.Text : null);
                
                if (success)
                {

                    // Shows up in case of a success
                    MessageBox.Show("Экспорт в Excel выполнен успешно!", 
                        "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                
                // Shows up in case of an error
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", 
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {

                // Enables the button again
                btnExportExcel.Enabled = true;
            }
        }
        
        private async void btnExportXML_Click(object sender, EventArgs e)
        {

            // Block the button
            btnExportXML.Enabled = false;
            
            try
            {
                // Uses the export service with filters from the main table
                var success = await _xmlExportService.ExportWithDialogAsync(
                    dateFrom: dateTimePickerFrom.Value,
                    dateTo: dateTimePickerTo.Value,
                    city: comboBoxCity.SelectedIndex > 0 ? comboBoxCity.Text : null,
                    country: comboBoxCountry.SelectedIndex > 0 ? comboBoxCountry.Text : null,
                    firstName: !string.IsNullOrWhiteSpace(txtFirstName.Text) ? txtFirstName.Text : null,
                    lastName: !string.IsNullOrWhiteSpace(txtLastName.Text) ? txtLastName.Text : null,
                    surName: !string.IsNullOrWhiteSpace(txtSurName.Text) ? txtSurName.Text : null);
                
                if (success)
                {

                    // Shows up in case of a success
                    MessageBox.Show("Экспорт в XML выполнен успешно!", 
                        "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {

                // Shows up in case of an error
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", 
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {

                // Enables the button again
                btnExportXML.Enabled = true;
            }
        }
        
        // Clears everything on exit
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _cancellationTokenSource?.Dispose();
            _dbContext?.Dispose();
            base.OnFormClosing(e);
        }
    }
}