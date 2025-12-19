using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Calculator
{
    public class MainForm : Form
    {
        // Data
        private AppData _appData;
        private DateTime _currentMonth;
        private Guid? _selectedTxnId = null;

        // UI Components - Tab 1
        private TabControl _tabControl;
        private TabPage _tabCashflow;
        private TabPage _tabRevolving;
        
        private Label _lblMonth;
        private DateTimePicker _dtpDate;
        private TextBox _txtName;
        private NumericUpDown _numAmount;
        private ComboBox _cmbType;
        private Button _btnAdd;
        private Button _btnUpdate;
        private Button _btnDelete;
        private Button _btnClear;
        private DataGridView _gridTxn;
        private Label _lblSummary; // Income, Withdrawal, Net

        // UI Components - Tab 2
        private NumericUpDown _numInitBal;
        private NumericUpDown _numAPR;
        private ComboBox _cmbRounding;
        private NumericUpDown _numBuffer;
        
        private RadioButton _rbModeFixed;
        private RadioButton _rbModePercent;
        private RadioButton _rbModeCashflow;

        private NumericUpDown _numFixedPayment;
        private NumericUpDown _numPercent;
        
        private RadioButton _rbStrategyAll;
        private RadioButton _rbStrategyCap;
        private NumericUpDown _numTargetCap;
        
        private Button _btnCalculate;
        private Label _lblPayoffSummary;
        private DataGridView _gridPayoff;

        public MainForm()
        {
            InitializeComponent();
            _currentMonth = DateTime.Today;
        }

        private void InitializeComponent()
        {
            this.Text = "Integrated Cashflow & Payoff Calculator";
            this.Size = new Size(1000, 700);
            this.StartPosition = FormStartPosition.CenterScreen;

            _tabControl = new TabControl { Dock = DockStyle.Fill };
            _tabCashflow = new TabPage("Cashflow Tracker");
            _tabRevolving = new TabPage("Revolving Payoff");
            _tabControl.Controls.Add(_tabCashflow);
            _tabControl.Controls.Add(_tabRevolving);
            this.Controls.Add(_tabControl);

            InitializeCashflowTab();
            InitializeRevolvingTab();

            this.Load += MainForm_Load;
        }

        private void InitializeCashflowTab()
        {
            var panelTop = new Panel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(5) };
            var btnPrev = new Button { Text = "<", Width = 30, Dock = DockStyle.Left };
            var btnNext = new Button { Text = ">", Width = 30, Dock = DockStyle.Left };
            _lblMonth = new Label { Text = "YYYY-MM", Width = 150, TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Left, Font = new Font(this.Font.FontFamily, 12, FontStyle.Bold) };
            
            btnPrev.Click += (s, e) => ChangeMonth(-1);
            btnNext.Click += (s, e) => ChangeMonth(1);

            panelTop.Controls.Add(_lblMonth);
            panelTop.Controls.Add(btnNext);
            panelTop.Controls.Add(btnPrev);

            var panelEntry = new Panel { Dock = DockStyle.Top, Height = 60, Padding = new Padding(5) };
            _dtpDate = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Top = 15, Left = 10 };
            _txtName = new TextBox { Width = 150, Top = 15, Left = 140, PlaceholderText = "Name" };
            _numAmount = new NumericUpDown { Width = 100, Top = 15, Left = 300, Maximum = 1000000000, DecimalPlaces = 0, ThousandsSeparator = true };
            _cmbType = new ComboBox { Width = 100, Top = 15, Left = 410, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbType.DataSource = Enum.GetValues(typeof(TxnType));

            _btnAdd = new Button { Text = "Add", Top = 14, Left = 520, Width = 60 };
            _btnUpdate = new Button { Text = "Update", Top = 14, Left = 590, Width = 60, Enabled = false };
            _btnDelete = new Button { Text = "Delete", Top = 14, Left = 660, Width = 60, Enabled = false };
            _btnClear = new Button { Text = "Clear", Top = 14, Left = 730, Width = 60 };

            _btnAdd.Click += BtnAdd_Click;
            _btnUpdate.Click += BtnUpdate_Click;
            _btnDelete.Click += BtnDelete_Click;
            _btnClear.Click += BtnClear_Click;

            panelEntry.Controls.AddRange(new Control[] { _dtpDate, _txtName, _numAmount, _cmbType, _btnAdd, _btnUpdate, _btnDelete, _btnClear });

            var panelBottom = new Panel { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(5) };
            _lblSummary = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font(SystemFonts.DefaultFont, FontStyle.Bold) };
            panelBottom.Controls.Add(_lblSummary);

            _gridTxn = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false, AllowUserToAddRows = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, ReadOnly = true };
            _gridTxn.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Date", DataPropertyName = "Date", Width = 100 });
            _gridTxn.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Name", DataPropertyName = "Name", Width = 200 });
            _gridTxn.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Type", DataPropertyName = "Type", Width = 100 });
            _gridTxn.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Amount", DataPropertyName = "Amount", Width = 120, DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight } });
            
            _gridTxn.SelectionChanged += GridTxn_SelectionChanged;

            _tabCashflow.Controls.Add(_gridTxn);
            _tabCashflow.Controls.Add(panelBottom);
            _tabCashflow.Controls.Add(panelEntry);
            _tabCashflow.Controls.Add(panelTop);
        }

        private void InitializeRevolvingTab()
        {
            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 250 };
            
            var panelConfig = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(10) };
            
            // Layout helpers
            int y = 10;
            int x1 = 10, x2 = 150;
            
            // Row 1: Balance
            panelConfig.Controls.Add(new Label { Text = "Initial Principal (Start):", Top = y + 3, Left = x1, Width = 130 });
            _numInitBal = new NumericUpDown { Top = y, Left = x2, Maximum = 10000000000, DecimalPlaces = 0, ThousandsSeparator = true, Width = 120 };
            panelConfig.Controls.Add(_numInitBal);
            
            // Row 2: APR
            y += 30;
            panelConfig.Controls.Add(new Label { Text = "APR (%):", Top = y + 3, Left = x1 });
            _numAPR = new NumericUpDown { Top = y, Left = x2, Maximum = 100, DecimalPlaces = 2, Value = 15.8m, Width = 80 };
            panelConfig.Controls.Add(_numAPR);

            // Row 3: Rounding
            y += 30;
            panelConfig.Controls.Add(new Label { Text = "Fee Rounding:", Top = y + 3, Left = x1 });
            _cmbRounding = new ComboBox { Top = y, Left = x2, DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
            _cmbRounding.DataSource = Enum.GetValues(typeof(FeeRoundingRule));
            panelConfig.Controls.Add(_cmbRounding);

            // Row 4: Buffer
            y += 30;
            panelConfig.Controls.Add(new Label { Text = "Buffer (Keep Cash):", Top = y + 3, Left = x1 });
            _numBuffer = new NumericUpDown { Top = y, Left = x2, Maximum = 1000000000, DecimalPlaces = 0, ThousandsSeparator = true, Width = 120 };
            panelConfig.Controls.Add(_numBuffer);

            // Mode Group Box
            y += 40;
            var grpMode = new GroupBox { Text = "Payment Mode", Top = y, Left = x1, Width = 500, Height = 130 };
            
            _rbModeFixed = new RadioButton { Text = "Fixed Amount:", Top = 20, Left = 10, Checked = true };
            _numFixedPayment = new NumericUpDown { Top = 18, Left = 150, Maximum = 1000000000, DecimalPlaces = 0, ThousandsSeparator = true, Width = 100 };
            
            _rbModePercent = new RadioButton { Text = "% of Original:", Top = 50, Left = 10 };
            _numPercent = new NumericUpDown { Top = 48, Left = 150, Minimum = 10, Maximum = 100, Increment = 10, Value = 10, Width = 60 };

            _rbModeCashflow = new RadioButton { Text = "Cashflow Based (Tab 1)", Top = 80, Left = 10 };
            
            _rbStrategyAll = new RadioButton { Text = "All Available", Top = 80, Left = 180, Checked = true, Enabled = false };
            _rbStrategyCap = new RadioButton { Text = "Cap at Target:", Top = 80, Left = 280, Enabled = false };
            _numTargetCap = new NumericUpDown { Top = 78, Left = 380, Maximum = 1000000000, DecimalPlaces = 0, ThousandsSeparator = true, Width = 100, Enabled = false };

            grpMode.Controls.AddRange(new Control[] { 
                _rbModeFixed, _numFixedPayment, 
                _rbModePercent, _numPercent, 
                _rbModeCashflow, _rbStrategyAll, _rbStrategyCap, _numTargetCap 
            });
            panelConfig.Controls.Add(grpMode);

            // Events for Mode UI logic
            EventHandler modeChanged = (s, e) => {
                _numFixedPayment.Enabled = _rbModeFixed.Checked;
                _numPercent.Enabled = _rbModePercent.Checked;
                bool isCf = _rbModeCashflow.Checked;
                _rbStrategyAll.Enabled = isCf;
                _rbStrategyCap.Enabled = isCf;
                _numTargetCap.Enabled = isCf && _rbStrategyCap.Checked;
            };
            _rbModeFixed.CheckedChanged += modeChanged;
            _rbModePercent.CheckedChanged += modeChanged;
            _rbModeCashflow.CheckedChanged += modeChanged;
            _rbStrategyCap.CheckedChanged += modeChanged;

            // Calculate Button
            _btnCalculate = new Button { Text = "Calculate Payoff", Top = y + 140, Left = x1, Width = 150, Height = 30, BackColor = Color.LightBlue };
            _btnCalculate.Click += BtnCalculate_Click;
            panelConfig.Controls.Add(_btnCalculate);

            split.Panel1.Controls.Add(panelConfig);

            // Bottom: Grid + Summary
            var panelResult = new Panel { Dock = DockStyle.Fill };
            _lblPayoffSummary = new Label { Dock = DockStyle.Top, Height = 40, TextAlign = ContentAlignment.MiddleLeft, Font = new Font(SystemFonts.DefaultFont, FontStyle.Bold) };
            
            _gridPayoff = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true, AllowUserToAddRows = false };
            _gridPayoff.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Month", DataPropertyName = "Month", Width = 80 });
            _gridPayoff.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Start Bal", DataPropertyName = "StartBalance", DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight } });
            _gridPayoff.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "+ Usage", DataPropertyName = "NewUsage", DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight } });
            _gridPayoff.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fee", DataPropertyName = "Fee", DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight } });
            _gridPayoff.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Planned", DataPropertyName = "PlannedPayment", DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight } });
            _gridPayoff.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Actual", DataPropertyName = "ActualPayment", DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight } });
            _gridPayoff.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "End Bal", DataPropertyName = "EndBalance", DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight } });
            
            panelResult.Controls.Add(_gridPayoff);
            panelResult.Controls.Add(_lblPayoffSummary);
            
            split.Panel2.Controls.Add(panelResult);
            _tabRevolving.Controls.Add(split);
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            _appData = Storage.Load();
            _currentMonth = _appData.LastSelectedMonth != DateTime.MinValue ? _appData.LastSelectedMonth : DateTime.Today;
            
            UpdateMonthDisplay();
            RefreshCashflowGrid();
            LoadRevolvingConfig();
        }

        // --- CASHFLOW LOGIC ---

        private void ChangeMonth(int offset)
        {
            _currentMonth = _currentMonth.AddMonths(offset);
            _appData.LastSelectedMonth = _currentMonth;
            Storage.Save(_appData); // Small save to remember pref
            UpdateMonthDisplay();
            RefreshCashflowGrid();
        }

        private void UpdateMonthDisplay()
        {
            _lblMonth.Text = _currentMonth.ToString("yyyy-MM");
            // Set date picker default to this month, or today if same month
            if (_dtpDate.Value.Year != _currentMonth.Year || _dtpDate.Value.Month != _currentMonth.Month)
            {
                _dtpDate.Value = new DateTime(_currentMonth.Year, _currentMonth.Month, 1);
            }
        }

        private void RefreshCashflowGrid()
        {
            ClearEntry();
            var txs = _appData.Transactions
                .Where(t => t.Date.Year == _currentMonth.Year && t.Date.Month == _currentMonth.Month)
                .OrderBy(t => t.Date)
                .ToList();
            
            _gridTxn.DataSource = null;
            _gridTxn.DataSource = txs;

            // Formats
            foreach(DataGridViewColumn c in _gridTxn.Columns)
            {
                if(c.DataPropertyName == "Date") c.DefaultCellStyle.Format = "yyyy-MM-dd";
            }

            // Summary
            var result = CashflowService.CalculateMonth(_currentMonth, _appData.Transactions);
            decimal usage = CashflowService.GetMonthlyUsage(_currentMonth, _appData.Transactions);
            _lblSummary.Text = $"Income: {result.Income:N0}   Withdrawal: {result.Withdrawal:N0}   Net: {result.Net:N0}   (New Debt: {usage:N0})";
            
            // Check warnings for negative net? optional.
            if(result.Net < 0) _lblSummary.ForeColor = Color.Red;
            else _lblSummary.ForeColor = Color.Black;
        }

        private void GridTxn_SelectionChanged(object sender, EventArgs e)
        {
            if (_gridTxn.SelectedRows.Count > 0)
            {
                var txn = _gridTxn.SelectedRows[0].DataBoundItem as CashTxn;
                if (txn != null)
                {
                    _selectedTxnId = txn.Id;
                    _dtpDate.Value = txn.Date;
                    _txtName.Text = txn.Name;
                    _numAmount.Value = txn.Amount;
                    _cmbType.SelectedItem = txn.Type;

                    _btnAdd.Enabled = false;
                    _btnUpdate.Enabled = true;
                    _btnDelete.Enabled = true;
                }
            }
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            var txn = new CashTxn
            {
                Date = _dtpDate.Value,
                Name = _txtName.Text,
                Amount = _numAmount.Value,
                Type = (TxnType)_cmbType.SelectedItem
            };
            _appData.Transactions.Add(txn);
            SaveAndRefresh();
        }

        private void BtnUpdate_Click(object sender, EventArgs e)
        {
            if (_selectedTxnId == null) return;
            var txn = _appData.Transactions.FirstOrDefault(t => t.Id == _selectedTxnId);
            if (txn != null)
            {
                txn.Date = _dtpDate.Value;
                txn.Name = _txtName.Text;
                txn.Amount = _numAmount.Value;
                txn.Type = (TxnType)_cmbType.SelectedItem;
                SaveAndRefresh();
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (_selectedTxnId == null) return;
            if (MessageBox.Show("Are you sure you want to delete this transaction?", "Confirm Delete", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                var txn = _appData.Transactions.FirstOrDefault(t => t.Id == _selectedTxnId);
                if (txn != null)
                {
                    _appData.Transactions.Remove(txn);
                    SaveAndRefresh();
                }
            }
        }

        private void BtnClear_Click(object sender, EventArgs e)
        {
            ClearEntry();
        }

        private void ClearEntry()
        {
            _selectedTxnId = null;
            _txtName.Clear();
            _numAmount.Value = 0;
            _btnAdd.Enabled = true;
            _btnUpdate.Enabled = false;
            _btnDelete.Enabled = false;
            _gridTxn.ClearSelection();
        }

        private void SaveAndRefresh()
        {
            Storage.Save(_appData);
            // If the date changed to a different month, should we jump there? 
            // The prompt says "Changing month filters grid", usually implies we stay on view unless user navigates.
            // But if I add a txn for May while looking at April, it won't appear.
            // I'll stick to refreshing current month view.
            RefreshCashflowGrid();
        }


        // --- REVOLVING LOGIC ---

        private void LoadRevolvingConfig()
        {
            var c = _appData.Revolving;
            _numInitBal.Value = c.InitialBalance;
            _numAPR.Value = c.APR;
            _cmbRounding.SelectedItem = c.RoundingRule;
            _numBuffer.Value = c.Buffer;

            // Modes
            _rbModeFixed.Checked = c.Mode == PaymentMode.Fixed;
            _rbModePercent.Checked = c.Mode == PaymentMode.PercentOfOriginal;
            _rbModeCashflow.Checked = c.Mode == PaymentMode.CashflowBased;
            
            _numFixedPayment.Value = c.FixedPayment;
            if(c.PercentOfOriginal >= 10 && c.PercentOfOriginal <= 100)
                _numPercent.Value = c.PercentOfOriginal;
            
            // Strategies
            _rbStrategyAll.Checked = c.CFStrategy == CashflowStrategy.AllAvailable;
            _rbStrategyCap.Checked = c.CFStrategy == CashflowStrategy.CapByTarget;
            _numTargetCap.Value = c.TargetPaymentCap;

            // Trigger UI update
            // (Events fire on check change)
        }

        private void SaveRevolvingConfig()
        {
            var c = _appData.Revolving;
            c.InitialBalance = _numInitBal.Value;
            c.APR = _numAPR.Value;
            c.RoundingRule = (FeeRoundingRule)_cmbRounding.SelectedItem;
            c.Buffer = _numBuffer.Value;

            if (_rbModeFixed.Checked) c.Mode = PaymentMode.Fixed;
            else if (_rbModePercent.Checked) c.Mode = PaymentMode.PercentOfOriginal;
            else c.Mode = PaymentMode.CashflowBased;

            c.FixedPayment = _numFixedPayment.Value;
            c.PercentOfOriginal = (int)_numPercent.Value;

            if (_rbStrategyAll.Checked) c.CFStrategy = CashflowStrategy.AllAvailable;
            else c.CFStrategy = CashflowStrategy.CapByTarget;
            
            c.TargetPaymentCap = _numTargetCap.Value;

            Storage.Save(_appData);
        }

        private void BtnCalculate_Click(object sender, EventArgs e)
        {
            SaveRevolvingConfig();
            
            var result = RevolvingEngine.Calculate(_appData.Revolving, _appData.Transactions, _currentMonth);
            
            _gridPayoff.DataSource = result.Schedule;
            
            string summary = $"Months: {result.MonthsToPayoff}, Total Fees: {result.TotalFees:N0}, Total Paid: {result.TotalPaid:N0}";
            if (!string.IsNullOrEmpty(result.WarningMessage))
            {
                summary += $"\n{result.WarningMessage}";
                _lblPayoffSummary.ForeColor = Color.Red;
            }
            else
            {
                _lblPayoffSummary.ForeColor = Color.DarkGreen;
            }
            _lblPayoffSummary.Text = summary;
        }
    }
}
