using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace calculator
{
    public partial class Form1 : Form
    {
        // Data
        private List<Transaction> _allTransactions = new List<Transaction>();
        private DateTime _currentMonth = DateTime.Today;
        private Guid? _selectedTransactionId = null;

        // UI Controls
        private DateTimePicker _dtpMonthSelector;
        private Button _btnPrevMonth;
        private Button _btnNextMonth;
        
        private Label _lblIncomeTotal;
        private Label _lblWithdrawalTotal;
        private Label _lblNetTotal;

        private DataGridView _dgvTransactions;

        private DateTimePicker _dtpEntryDate;
        private TextBox _txtName;
        private NumericUpDown _numAmount;
        private ComboBox _cmbType;
        
        private Button _btnAdd;
        private Button _btnUpdate;
        private Button _btnDelete;
        private Button _btnClear;

        public Form1()
        {
            InitializeComponent();
            SetupUI();
            
            // Load Data
            _allTransactions = StorageHelper.LoadTransactions();
            
            // Set initial view
            UpdateMonthDisplay();
            RefreshData();
        }

        private void SetupUI()
        {
            this.Text = "Monthly Spending Tracker";
            this.Size = new Size(900, 600);
            this.StartPosition = FormStartPosition.CenterScreen;

            // 1. Top Panel: Month Selection
            Panel panelTop = new Panel { Dock = DockStyle.Top, Height = 60, Padding = new Padding(10) };
            
            _btnPrevMonth = new Button { Text = "<", Width = 40, Height = 30, Top = 15, Left = 10 };
            _btnPrevMonth.Click += (s, e) => ChangeMonth(-1);
            
            _dtpMonthSelector = new DateTimePicker 
            { 
                Format = DateTimePickerFormat.Custom, 
                CustomFormat = "MMMM yyyy", 
                Width = 150, 
                Top = 15, 
                Left = 60,
                ShowUpDown = true // Makes it easier to pick month
            };
            _dtpMonthSelector.ValueChanged += (s, e) => 
            {
                _currentMonth = _dtpMonthSelector.Value;
                RefreshData();
            };

            _btnNextMonth = new Button { Text = ">", Width = 40, Height = 30, Top = 15, Left = 220 };
            _btnNextMonth.Click += (s, e) => ChangeMonth(1);

            // Summary Labels
            _lblIncomeTotal = new Label { Top = 15, Left = 300, AutoSize = true, Font = new Font(this.Font, FontStyle.Bold), ForeColor = Color.Green };
            _lblWithdrawalTotal = new Label { Top = 15, Left = 450, AutoSize = true, Font = new Font(this.Font, FontStyle.Bold), ForeColor = Color.Red };
            _lblNetTotal = new Label { Top = 15, Left = 600, AutoSize = true, Font = new Font(this.Font, FontStyle.Bold), ForeColor = Color.Blue };

            panelTop.Controls.AddRange(new Control[] { _btnPrevMonth, _dtpMonthSelector, _btnNextMonth, _lblIncomeTotal, _lblWithdrawalTotal, _lblNetTotal });
            this.Controls.Add(panelTop);

            // 2. Bottom Panel: Entry Controls
            GroupBox grpEntry = new GroupBox { Text = "Transaction Details", Dock = DockStyle.Bottom, Height = 100, Padding = new Padding(10) };
            
            // Row 1: Inputs
            Label lblDate = new Label { Text = "Date:", Top = 25, Left = 10, AutoSize = true };
            _dtpEntryDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Top = 22, Left = 50, Width = 100 };
            
            Label lblType = new Label { Text = "Type:", Top = 25, Left = 160, AutoSize = true };
            _cmbType = new ComboBox { Top = 22, Left = 200, Width = 100, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbType.DataSource = Enum.GetValues(typeof(TransactionType));
            
            Label lblName = new Label { Text = "Name:", Top = 25, Left = 310, AutoSize = true };
            _txtName = new TextBox { Top = 22, Left = 355, Width = 200 };
            
            Label lblAmount = new Label { Text = "Amount:", Top = 25, Left = 565, AutoSize = true };
            _numAmount = new NumericUpDown { Top = 22, Left = 620, Width = 100, Maximum = 10000000, DecimalPlaces = 2 };

            // Row 2: Buttons
            _btnAdd = new Button { Text = "Add", Top = 60, Left = 10, Width = 80, BackColor = Color.LightBlue };
            _btnAdd.Click += BtnAdd_Click;
            
            _btnUpdate = new Button { Text = "Update", Top = 60, Left = 100, Width = 80, Enabled = false };
            _btnUpdate.Click += BtnUpdate_Click;
            
            _btnDelete = new Button { Text = "Delete", Top = 60, Left = 190, Width = 80, ForeColor = Color.Red, Enabled = false };
            _btnDelete.Click += BtnDelete_Click;
            
            _btnClear = new Button { Text = "Clear", Top = 60, Left = 280, Width = 80 };
            _btnClear.Click += (s, e) => ClearEntryControls();

            grpEntry.Controls.AddRange(new Control[] { lblDate, _dtpEntryDate, lblType, _cmbType, lblName, _txtName, lblAmount, _numAmount, _btnAdd, _btnUpdate, _btnDelete, _btnClear });
            this.Controls.Add(grpEntry);

            // 3. Middle: DataGridView
            _dgvTransactions = new DataGridView 
            { 
                Dock = DockStyle.Fill, 
                AutoGenerateColumns = false, 
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ReadOnly = true,
                AllowUserToAddRows = false
            };
            
            _dgvTransactions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Date", HeaderText = "Date", Width = 100, DefaultCellStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd" } });
            _dgvTransactions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Type", HeaderText = "Type", Width = 80 });
            _dgvTransactions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Name", HeaderText = "Name", Width = 300, AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            _dgvTransactions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Amount", HeaderText = "Amount", Width = 120, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });

            _dgvTransactions.SelectionChanged += DgvTransactions_SelectionChanged;

            this.Controls.Add(_dgvTransactions);
            _dgvTransactions.BringToFront(); // Ensure it takes up the middle space properly
        }

        private void ChangeMonth(int months)
        {
            // Update the DateTimePicker value, which triggers the ValueChanged event
            _dtpMonthSelector.Value = _dtpMonthSelector.Value.AddMonths(months);
        }

        private void UpdateMonthDisplay()
        {
            _dtpMonthSelector.Value = _currentMonth;
        }

        private void RefreshData()
        {
            // Filter by selected month/year
            var monthTransactions = _allTransactions
                .Where(t => t.Date.Year == _currentMonth.Year && t.Date.Month == _currentMonth.Month)
                .OrderBy(t => t.Date)
                .ToList();

            // Bind to grid
            _dgvTransactions.DataSource = null; // Reset to force refresh
            _dgvTransactions.DataSource = monthTransactions;

            // Compute Totals
            decimal incomeSum = monthTransactions.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
            decimal withdrawalSum = monthTransactions.Where(t => t.Type == TransactionType.Withdrawal).Sum(t => t.Amount);
            decimal net = incomeSum - withdrawalSum;

            _lblIncomeTotal.Text = $"Income: {incomeSum:C0}";
            _lblWithdrawalTotal.Text = $"Withdrawal: {withdrawalSum:C0}";
            _lblNetTotal.Text = $"Net: {net:C0}";
        }

        private void ClearEntryControls()
        {
            _selectedTransactionId = null;
            _dtpEntryDate.Value = DateTime.Today;
            _txtName.Text = "";
            _numAmount.Value = 0;
            _cmbType.SelectedIndex = 1; // Default to Withdrawal
            
            _btnAdd.Enabled = true;
            _btnUpdate.Enabled = false;
            _btnDelete.Enabled = false;
            
            _dgvTransactions.ClearSelection();
        }

        private void DgvTransactions_SelectionChanged(object sender, EventArgs e)
        {
            if (_dgvTransactions.SelectedRows.Count > 0)
            {
                var transaction = (Transaction)_dgvTransactions.SelectedRows[0].DataBoundItem;
                if (transaction != null)
                {
                    _selectedTransactionId = transaction.Id;
                    _dtpEntryDate.Value = transaction.Date;
                    _txtName.Text = transaction.Name;
                    _numAmount.Value = transaction.Amount;
                    _cmbType.SelectedItem = transaction.Type;

                    _btnAdd.Enabled = false;
                    _btnUpdate.Enabled = true;
                    _btnDelete.Enabled = true;
                }
            }
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            var newTx = new Transaction
            {
                Date = _dtpEntryDate.Value,
                Name = _txtName.Text,
                Amount = _numAmount.Value,
                Type = (TransactionType)_cmbType.SelectedItem
            };

            _allTransactions.Add(newTx);
            SaveAndRefresh();
            ClearEntryControls();
        }

        private void BtnUpdate_Click(object sender, EventArgs e)
        {
            if (_selectedTransactionId == null) return;

            var tx = _allTransactions.FirstOrDefault(t => t.Id == _selectedTransactionId);
            if (tx != null)
            {
                tx.Date = _dtpEntryDate.Value;
                tx.Name = _txtName.Text;
                tx.Amount = _numAmount.Value;
                tx.Type = (TransactionType)_cmbType.SelectedItem;

                SaveAndRefresh();
                ClearEntryControls();
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (_selectedTransactionId == null) return;

            var result = MessageBox.Show("Are you sure you want to delete this transaction?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result == DialogResult.Yes)
            {
                var tx = _allTransactions.FirstOrDefault(t => t.Id == _selectedTransactionId);
                if (tx != null)
                {
                    _allTransactions.Remove(tx);
                    SaveAndRefresh();
                    ClearEntryControls();
                }
            }
        }

        private void SaveAndRefresh()
        {
            StorageHelper.SaveTransactions(_allTransactions);
            RefreshData();
        }
    }
}
