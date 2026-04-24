using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Demo.WPF.Models;
using Demo.WPF.Services;

namespace Demo.WPF.Services
{
    // Inherits the abstract class
    public class ExcelExportService : ExportService
    {
        // Main class fields
        private const int FIXED_BATCH_SIZE = 20000;
        private XLWorkbook? _workbook;
        private IXLWorksheet? _worksheet;
        // Changed to the window instead of the form
        private ExcelProgressWindow? _progressWindow;
        private int _totalRecords;
        private int _processedRecords;
        private int _currentRow;
        private bool _cancelled;
        
        public ExcelExportService(FilterService filterService) 
            : base(filterService)
        {
        }
        
        internal bool IsCancelled => _cancelled;
        
        public override async Task<bool> ExportAsync(ExportParams parameters)
        {
            try
            {
                // Gets a filtered query
                var query = GetFilteredQuery(
                    parameters.DateFrom,
                    parameters.DateTo,
                    parameters.City,
                    parameters.LastName,
                    parameters.FirstName,
                    parameters.Country,
                    parameters.SurName);
                
                // Creates a progress window with 0 progress
                _progressWindow = new ExcelProgressWindow(ResourceService.Dialog_Info, 0, this);
                _progressWindow.Show();
                
                // Exports with batches for more optimized process
                var success = await ExportWithFixedBatchesAsync(parameters.FilePath, query);
                
                _progressWindow?.Close();
                
                if (success && !_cancelled)
                {
                    return true;
                }
                else if (_cancelled)
                {
                    try { if (File.Exists(parameters.FilePath)) File.Delete(parameters.FilePath); } catch { }
                    return false;
                }
                
                return false;
            }
            catch (Exception)
            {
                _progressWindow?.Close();
                return false;
            }
        }
        
        private async Task<bool> ExportWithFixedBatchesAsync(
            string filePath,
            IQueryable<Record> query)
        {
            _cancelled = false;
            _processedRecords = 0;
            _currentRow = 2;
            _totalRecords = 0;
            
            try
            {
                // Creates a new Excel file
                _workbook = new XLWorkbook();
                _worksheet = _workbook.Worksheets.Add(ResourceService.Status_LoadingData);
                
                CreateHeaders();

                query = query.OrderBy(r => r.Id);
                
                int skip = 0;
                bool hasMoreData = true;
                
                // An algorithm creates groups of data (batches) for optimization
                while (hasMoreData && !_cancelled)
                {
                    var batch = await query
                        .Skip(skip)
                        .Take(FIXED_BATCH_SIZE)
                        .ToListAsync();
                    
                    if (batch.Count == 0){
                        // Tells that there is no more data
                        hasMoreData = false;
                        break;
                    }

                    WriteBatchToExcel(batch);
                    
                    skip += batch.Count;
                    _processedRecords += batch.Count;
                    _totalRecords = skip;
                    
                    _progressWindow?.UpdateProgress(_processedRecords, _totalRecords);
                    
                    if (_processedRecords > 2000000 && _processedRecords % 2000000 == 0)
                    {
                        _workbook.SaveAs(filePath);
                    }
                    
                    batch.Clear();
                }
                
                if (!_cancelled)
                {
                    _worksheet.Columns().AdjustToContents();
                    _workbook.SaveAs(filePath);
                }
                
                _workbook?.Dispose();
                _workbook = null;
                _worksheet = null;
                
                return !_cancelled;
            }
            catch (Exception)
            {
                _workbook?.Dispose();
                _workbook = null;
                _worksheet = null;
                return false;
            }
        }
        
        // Creates headers
        private void CreateHeaders()
        {
            if (_worksheet == null) return;
            
            _worksheet.Cell(1, 1).Value = "ID";
            _worksheet.Cell(1, 2).Value = ResourceService.Filter_DateFrom;
            _worksheet.Cell(1, 3).Value = ResourceService.Filter_LastName;
            _worksheet.Cell(1, 4).Value = ResourceService.Filter_FirstName;
            _worksheet.Cell(1, 5).Value = ResourceService.Filter_SurName;
            _worksheet.Cell(1, 6).Value = ResourceService.Filter_City;
            _worksheet.Cell(1, 7).Value = ResourceService.Filter_Country;
            
            var headerRange = _worksheet.Range("A1:G1");
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }
        
        // Writes batches to Excel
        private void WriteBatchToExcel(System.Collections.Generic.List<Record> batch)
        {
            if (_worksheet == null) return;
            
            foreach (var record in batch)
            {
                if (_cancelled) break;
                
                _worksheet.Cell(_currentRow, 1).Value = record.Id;
                _worksheet.Cell(_currentRow, 2).Value = record.Date;
                _worksheet.Cell(_currentRow, 2).Style.DateFormat.Format = "dd.MM.yyyy";
                _worksheet.Cell(_currentRow, 3).Value = record.LastName;
                _worksheet.Cell(_currentRow, 4).Value = record.FirstName;
                _worksheet.Cell(_currentRow, 5).Value = record.SurName;
                _worksheet.Cell(_currentRow, 6).Value = record.City;
                _worksheet.Cell(_currentRow, 7).Value = record.Country;
                
                _currentRow++;
            }
        }
        
        // Cancellation method
        public void CancelExport()
        {
            _cancelled = true;
        }
        
        // A dialog window
        public async Task<bool> ExportWithDialogAsync(
            DateTime? dateFrom = null,
            DateTime? dateTo = null,
            string? city = null,
            string? lastName = null,
            string? firstName = null,
            string? country = null,
            string? surName = null)
        {
            // Changed to WPF
            var saveDialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Excel файлы (*.xlsx)|*.xlsx",
                DefaultExt = "xlsx",
                FileName = $"export_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx",
                Title = ResourceService.FileDialog_ExportExcel
            };
            
            if (saveDialog.ShowDialog() == true)
            {
                var parameters = new ExportParams(
                    FilePath: saveDialog.FileName,
                    DateFrom: dateFrom,
                    DateTo: dateTo,
                    City: city,
                    LastName: lastName,
                    FirstName: firstName,
                    Country: country,
                    SurName: surName);
                
                return await ExportAsync(parameters);
            }
            
            return false;
        }
        
        // A class used for displaying progress for WPF
        private class ExcelProgressWindow : Window
        {
            private readonly ProgressBar _progressBar;
            private readonly Label _lblStatus;
            private readonly ExcelExportService _parentService;
    
            public ExcelProgressWindow(string title, int totalRecords, ExcelExportService parentService)
            {
                _parentService = parentService ?? throw new ArgumentNullException(nameof(parentService));
        
                this.Title = title;
                this.Width = 400;
                this.Height = 130;
                this.ResizeMode = ResizeMode.NoResize;
                this.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                this.SizeToContent = SizeToContent.Manual;
                
                // Container for elements is created
                var grid = new Grid();
                grid.Margin = new Thickness(20);
                
                // Rows
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                
                _lblStatus = new Label
                {
                    Content = ResourceService.Status_ImportStarted,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Grid.SetRow(_lblStatus, 0);
                grid.Children.Add(_lblStatus);
        
                _progressBar = new ProgressBar
                {
                    Height = 30,
                    // Updates an amount of all records
                    Maximum = totalRecords > 0 ? totalRecords : 100,
                    Margin = new Thickness(0, 10, 0, 0)
                };
                Grid.SetRow(_progressBar, 1);
                grid.Children.Add(_progressBar);
                
                this.Content = grid;
        
                // Export cancellation
                this.Closing += (s, e) =>
                {
                    if (!_parentService.IsCancelled)
                    {
                        var result = MessageBox.Show(ResourceService.Dialog_ConfirmCancel, 
                            ResourceService.Dialog_Info, MessageBoxButton.YesNo, MessageBoxImage.Question);
                        if (result == MessageBoxResult.Yes)
                        {
                            _parentService.CancelExport();
                        }
                        else
                        {
                            e.Cancel = true;
                        }
                    }
                };
            }
    
            // Updates progress during export
            public void UpdateProgress(int current, int total)
            {
                if (!this.Dispatcher.CheckAccess())
                {
                    this.Dispatcher.Invoke(() => UpdateProgress(current, total));
                    return;
                }

                // Updates maximum amount of records
                if (_progressBar.Maximum != total && total > 0)
                {
                    _progressBar.Maximum = total;
                }

                _progressBar.Value = Math.Min(current, (int)_progressBar.Maximum);
                _lblStatus.Content = $"{ResourceService.Import_Imported}: {current:N0} / {total:N0}";
            }
        }
    }
}