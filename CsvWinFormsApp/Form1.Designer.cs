namespace CsvWinFormsApp
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;
        
        // Initializes controls as fields
        private Button btnImport;
        private ProgressBar progressBar;
        private Label lblStatus;
        private Button btnCancel;
        private DataGridView dataGridView;
        
        // Language switch buttons
        private Button btnRussian;
        private Button btnEnglish;
        
        // Elements for filters
        private Label lblFirstName;
        private TextBox txtFirstName;
        private Label lblSurName;
        private TextBox txtSurName;
        private Label lblCity;
        private ComboBox comboBoxCity;
        private Label lblCountry;
        private ComboBox comboBoxCountry;
        private Label lblLastName;
        private TextBox txtLastName;
        private Label lblDateFrom;
        private DateTimePicker dateTimePickerFrom;
        private Label lblDateTo;
        private DateTimePicker dateTimePickerTo;

        // Buttons
        private Button btnFilter;
        private Button btnExportExcel;
        private Button btnExportXML;
        
        // Pagination controls
        private Button btnPrev;
        private Button btnNext;
        private Label lblPageInfo;
        private NumericUpDown numPage;
        private Panel pnlPagination;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        // Initializes all components
        private void InitializeComponent()
        {
            this.btnImport = new System.Windows.Forms.Button();
            this.progressBar = new System.Windows.Forms.ProgressBar();
            this.lblStatus = new System.Windows.Forms.Label();
            this.btnCancel = new System.Windows.Forms.Button();
            this.dataGridView = new System.Windows.Forms.DataGridView();
            
            // Language switch buttons
            this.btnRussian = new System.Windows.Forms.Button();
            this.btnEnglish = new System.Windows.Forms.Button();
            
            // Elements for filters
            this.lblFirstName = new System.Windows.Forms.Label();
            this.txtFirstName = new System.Windows.Forms.TextBox();
            this.lblSurName = new System.Windows.Forms.Label();
            this.txtSurName = new System.Windows.Forms.TextBox();
            this.lblCity = new System.Windows.Forms.Label();
            this.comboBoxCity = new System.Windows.Forms.ComboBox();
            this.lblCountry = new System.Windows.Forms.Label();
            this.comboBoxCountry = new System.Windows.Forms.ComboBox();
            this.lblLastName = new System.Windows.Forms.Label();
            this.txtLastName = new System.Windows.Forms.TextBox();
            this.lblDateFrom = new System.Windows.Forms.Label();
            this.dateTimePickerFrom = new System.Windows.Forms.DateTimePicker();
            this.lblDateTo = new System.Windows.Forms.Label();
            this.dateTimePickerTo = new System.Windows.Forms.DateTimePicker();
            this.btnFilter = new System.Windows.Forms.Button();
            this.btnExportExcel = new System.Windows.Forms.Button();
            this.btnExportXML = new System.Windows.Forms.Button();
            
            // Pagination controls
            this.btnPrev = new System.Windows.Forms.Button();
            this.btnNext = new System.Windows.Forms.Button();
            this.lblPageInfo = new System.Windows.Forms.Label();
            this.numPage = new System.Windows.Forms.NumericUpDown();
            this.pnlPagination = new System.Windows.Forms.Panel();
            
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numPage)).BeginInit();
            this.pnlPagination.SuspendLayout();
            this.SuspendLayout();
            
            // Import button
            this.btnImport.Location = new System.Drawing.Point(30, 30);
            this.btnImport.Name = "btnImport";
            this.btnImport.Size = new System.Drawing.Size(120, 40);
            this.btnImport.TabIndex = 0;
            this.btnImport.Text = "Импорт CSV";
            this.btnImport.UseVisualStyleBackColor = true;
            this.btnImport.Click += new System.EventHandler(this.btnImport_Click);
            
            // Russian language button
            this.btnRussian.Location = new System.Drawing.Point(620, 30);
            this.btnRussian.Name = "btnRussian";
            this.btnRussian.Size = new System.Drawing.Size(70, 40);
            this.btnRussian.TabIndex = 22;
            this.btnRussian.Text = "Русский";
            this.btnRussian.UseVisualStyleBackColor = true;
            this.btnRussian.Click += new System.EventHandler(this.SetRussianLanguage);
            
            // English language button
            this.btnEnglish.Location = new System.Drawing.Point(700, 30);
            this.btnEnglish.Name = "btnEnglish";
            this.btnEnglish.Size = new System.Drawing.Size(70, 40);
            this.btnEnglish.TabIndex = 23;
            this.btnEnglish.Text = "English";
            this.btnEnglish.UseVisualStyleBackColor = true;
            this.btnEnglish.Click += new System.EventHandler(this.SetEnglishLanguage);
            
            // ProgressBar to see the progress
            this.progressBar.Location = new System.Drawing.Point(30, 90);
            this.progressBar.Name = "progressBar";
            this.progressBar.Size = new System.Drawing.Size(740, 30);
            this.progressBar.TabIndex = 1;
            this.progressBar.Visible = false;
            
            // Status label
            this.lblStatus.AutoSize = true;
            this.lblStatus.Location = new System.Drawing.Point(30, 130);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(83, 15);
            this.lblStatus.TabIndex = 2;
            this.lblStatus.Text = "Готов к импорту";
            
            // Cancel button
            this.btnCancel.Enabled = false;
            this.btnCancel.Location = new System.Drawing.Point(170, 30);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(120, 40);
            this.btnCancel.TabIndex = 3;
            this.btnCancel.Text = "Отмена";
            this.btnCancel.UseVisualStyleBackColor = true;
            this.btnCancel.Click += new System.EventHandler(this.BtnCancel_Click);
            
            // Data Grid for data filters
            this.dataGridView.AllowUserToAddRows = false;
            this.dataGridView.AllowUserToDeleteRows = false;
            this.dataGridView.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dataGridView.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridView.Location = new System.Drawing.Point(30, 320);
            this.dataGridView.Name = "dataGridView";
            this.dataGridView.ReadOnly = true;
            this.dataGridView.RowTemplate.Height = 25;
            this.dataGridView.Size = new System.Drawing.Size(740, 260);
            this.dataGridView.TabIndex = 4;
            
            // Filter for first name 
            this.lblFirstName.AutoSize = true;
            this.lblFirstName.Location = new System.Drawing.Point(230, 170);
            this.lblFirstName.Name = "lblFirstName";
            this.lblFirstName.Size = new System.Drawing.Size(34, 15);
            this.lblFirstName.TabIndex = 5;
            this.lblFirstName.Text = "Имя:";
            
            this.txtFirstName.Location = new System.Drawing.Point(290, 167);
            this.txtFirstName.Name = "txtFirstName";
            this.txtFirstName.Size = new System.Drawing.Size(120, 23);
            this.txtFirstName.TabIndex = 6;
            
            // Filter for surname
            this.lblSurName.AutoSize = true;
            this.lblSurName.Location = new System.Drawing.Point(420, 170);
            this.lblSurName.Name = "lblSurName";
            this.lblSurName.Size = new System.Drawing.Size(61, 15);
            this.lblSurName.TabIndex = 7;
            this.lblSurName.Text = "Отчество:";
             
            this.txtSurName.Location = new System.Drawing.Point(490, 167);
            this.txtSurName.Name = "txtSurName";
            this.txtSurName.Size = new System.Drawing.Size(120, 23);
            this.txtSurName.TabIndex = 8;
            
            // Filter for last name
            this.lblLastName.AutoSize = true;
            this.lblLastName.Location = new System.Drawing.Point(30, 170);
            this.lblLastName.Name = "lblLastName";
            this.lblLastName.Size = new System.Drawing.Size(61, 15);
            this.lblLastName.TabIndex = 9;
            this.lblLastName.Text = "Фамилия:";
            
            this.txtLastName.Location = new System.Drawing.Point(100, 167);
            this.txtLastName.Name = "txtLastName";
            this.txtLastName.Size = new System.Drawing.Size(120, 23);
            this.txtLastName.TabIndex = 10;
            
            // Filter for city 
            this.lblCity.AutoSize = true;
            this.lblCity.Location = new System.Drawing.Point(30, 210);
            this.lblCity.Name = "lblCity";
            this.lblCity.Size = new System.Drawing.Size(40, 15);
            this.lblCity.TabIndex = 11;
            this.lblCity.Text = "Город:";
            
            this.comboBoxCity.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxCity.FormattingEnabled = true;
            this.comboBoxCity.Location = new System.Drawing.Point(78, 207);
            this.comboBoxCity.Name = "comboBoxCity";
            this.comboBoxCity.Size = new System.Drawing.Size(150, 23);
            this.comboBoxCity.TabIndex = 12;
            
            // Filter for country
            this.lblCountry.AutoSize = true;
            this.lblCountry.Location = new System.Drawing.Point(235, 210);
            this.lblCountry.Name = "lblCountry";
            this.lblCountry.Size = new System.Drawing.Size(49, 15);
            this.lblCountry.TabIndex = 13;
            this.lblCountry.Text = "Страна:";
            
            this.comboBoxCountry.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxCountry.FormattingEnabled = true;
            this.comboBoxCountry.Location = new System.Drawing.Point(290, 207);
            this.comboBoxCountry.Name = "comboBoxCountry";
            this.comboBoxCountry.Size = new System.Drawing.Size(150, 23);
            this.comboBoxCountry.TabIndex = 14;
            
            // Filter for date from
            this.lblDateFrom.AutoSize = true;
            this.lblDateFrom.Location = new System.Drawing.Point(28, 250);
            this.lblDateFrom.Name = "lblDateFrom";
            this.lblDateFrom.Size = new System.Drawing.Size(44, 15);
            this.lblDateFrom.TabIndex = 15;
            this.lblDateFrom.Text = "С даты:";
            
            this.dateTimePickerFrom.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dateTimePickerFrom.Location = new System.Drawing.Point(80, 247);
            this.dateTimePickerFrom.Name = "dateTimePickerFrom";
            this.dateTimePickerFrom.Size = new System.Drawing.Size(120, 23);
            this.dateTimePickerFrom.TabIndex = 16;
            
            // Filter for date to 
            this.lblDateTo.AutoSize = true;
            this.lblDateTo.Location = new System.Drawing.Point(220, 250);
            this.lblDateTo.Name = "lblDateTo";
            this.lblDateTo.Size = new System.Drawing.Size(52, 15);
            this.lblDateTo.TabIndex = 17;
            this.lblDateTo.Text = "По дату:";
            
            this.dateTimePickerTo.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dateTimePickerTo.Location = new System.Drawing.Point(280, 247);
            this.dateTimePickerTo.Name = "dateTimePickerTo";
            this.dateTimePickerTo.Size = new System.Drawing.Size(120, 23);
            this.dateTimePickerTo.TabIndex = 18;
            
            // Filter button 
            this.btnFilter.Location = new System.Drawing.Point(620, 235);
            this.btnFilter.Name = "btnFilter";
            this.btnFilter.Size = new System.Drawing.Size(150, 40);
            this.btnFilter.TabIndex = 19;
            this.btnFilter.Text = "Применить фильтры";
            this.btnFilter.UseVisualStyleBackColor = true;
            this.btnFilter.Click += new System.EventHandler(this.btnFilter_Click);
            
            // Export to Excel
            this.btnExportExcel.Location = new System.Drawing.Point(310, 30);
            this.btnExportExcel.Name = "btnExportExcel";
            this.btnExportExcel.Size = new System.Drawing.Size(120, 40);
            this.btnExportExcel.TabIndex = 20;
            this.btnExportExcel.Text = "Экспорт в Excel";
            this.btnExportExcel.UseVisualStyleBackColor = true;
            this.btnExportExcel.Click += new System.EventHandler(this.btnExportExcel_Click);
            
            // Export to XML 
            this.btnExportXML.Location = new System.Drawing.Point(440, 30);
            this.btnExportXML.Name = "btnExportXML";
            this.btnExportXML.Size = new System.Drawing.Size(120, 40);
            this.btnExportXML.TabIndex = 21;
            this.btnExportXML.Text = "Экспорт в XML";
            this.btnExportXML.UseVisualStyleBackColor = true;
            this.btnExportXML.Click += new System.EventHandler(this.btnExportXML_Click);
            
            // Pagination panel
            this.pnlPagination.BackColor = System.Drawing.SystemColors.Control;
            this.pnlPagination.Controls.Add(this.btnPrev);
            this.pnlPagination.Controls.Add(this.lblPageInfo);
            this.pnlPagination.Controls.Add(this.btnNext);
            this.pnlPagination.Controls.Add(this.numPage);
            this.pnlPagination.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlPagination.Height = 45;
            this.pnlPagination.Name = "pnlPagination";
            
            // Previous page button
            this.btnPrev.Location = new System.Drawing.Point(240, 10);
            this.btnPrev.Name = "btnPrev";
            this.btnPrev.Size = new System.Drawing.Size(50, 25);
            this.btnPrev.TabIndex = 0;
            this.btnPrev.Text = "<";
            this.btnPrev.UseVisualStyleBackColor = true;
            
            // Page info label
            this.lblPageInfo.AutoSize = true;
            this.lblPageInfo.Location = new System.Drawing.Point(300, 14);
            this.lblPageInfo.Name = "lblPageInfo";
            this.lblPageInfo.Size = new System.Drawing.Size(89, 15);
            this.lblPageInfo.TabIndex = 1;
            this.lblPageInfo.Text = "Страница 1 из 1";
            this.lblPageInfo.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            
            // Next page button
            this.btnNext.Location = new System.Drawing.Point(500, 10);
            this.btnNext.Name = "btnNext";
            this.btnNext.Size = new System.Drawing.Size(50, 25);
            this.btnNext.TabIndex = 2;
            this.btnNext.Text = ">";
            this.btnNext.UseVisualStyleBackColor = true;
            
            // Page number selector
            this.numPage.Location = new System.Drawing.Point(560, 10);
            this.numPage.Minimum = 1;
            this.numPage.Name = "numPage";
            this.numPage.Size = new System.Drawing.Size(60, 23);
            this.numPage.TabIndex = 3;
            this.numPage.Value = 1;
            
            // Form1
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(800, 630);
            this.Controls.Add(this.btnEnglish);
            this.Controls.Add(this.btnRussian);
            this.Controls.Add(this.pnlPagination);
            this.Controls.Add(this.btnExportXML);
            this.Controls.Add(this.btnExportExcel);
            this.Controls.Add(this.btnFilter);
            this.Controls.Add(this.dateTimePickerTo);
            this.Controls.Add(this.lblDateTo);
            this.Controls.Add(this.dateTimePickerFrom);
            this.Controls.Add(this.lblDateFrom);
            this.Controls.Add(this.comboBoxCountry);
            this.Controls.Add(this.lblCountry);
            this.Controls.Add(this.comboBoxCity);
            this.Controls.Add(this.lblCity);
            this.Controls.Add(this.txtLastName);
            this.Controls.Add(this.lblLastName);
            this.Controls.Add(this.txtSurName);
            this.Controls.Add(this.lblSurName);
            this.Controls.Add(this.txtFirstName);
            this.Controls.Add(this.lblFirstName);
            this.Controls.Add(this.dataGridView);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.lblStatus);
            this.Controls.Add(this.progressBar);
            this.Controls.Add(this.btnImport);
            this.Name = "Form1";
            this.Text = "Приложение для импорта CSV и экспорта в Excel/XML";
            this.Load += new System.EventHandler(this.Form1_Load);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numPage)).EndInit();
            this.pnlPagination.ResumeLayout(false);
            this.pnlPagination.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}