using System.Diagnostics;
using System.Globalization;

namespace AttendanceReportUtility;

public sealed class MainForm : Form
{
    private readonly AppSettings settings;
    private TextBox txtServer = null!, txtDatabase = null!, txtUser = null!, txtPassword = null!, txtOutput = null!, txtEmployeeSearch = null!;
    private CheckBox chkWindows = null!, chkAuto = null!, chkOverwrite = null!, chkAllEmployees = null!;
    private DateTimePicker dtDate = null!, dtTime = null!;
    private CheckedListBox lstEmployees = null!;
    private Label lblStatus = null!, lblEmployeeCount = null!;
    private Button btnTest = null!, btnGenerate = null!, btnBrowse = null!, btnSchedule = null!, btnLoadEmployees = null!;
    private List<string> allEmployeeCodes = new();
    private readonly HashSet<string> selectedEmployeeCodes = new(StringComparer.OrdinalIgnoreCase);
    private bool loadingEmployeeList;

    public MainForm(AppSettings settings)
    {
        this.settings = settings;
        Text = "Attendance Report Utility";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(850, 760);
        Size = new Size(980, 900);
        Font = new Font("Segoe UI", 9.5F);
        BuildUi();
        LoadValues();
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(0) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        Controls.Add(root);

        var title = new Label
        {
            Text = "Attendance Report Utility",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 18F, FontStyle.Bold),
            Padding = new Padding(20, 8, 0, 0),
            TextAlign = ContentAlignment.MiddleLeft
        };
        root.Controls.Add(title, 0, 0);

        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(16, 4, 16, 8) };
        root.Controls.Add(scroll, 0, 1);

        var content = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3, RowCount = 0, Padding = new Padding(4) };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        scroll.Controls.Add(content);

        AddSection(content, "SQL CONNECTION");
        AddField(content, "SQL Server", out txtServer);
        content.SetColumnSpan(txtServer, 2);
        AddField(content, "Database", out txtDatabase);
        content.SetColumnSpan(txtDatabase, 2);

        AddLabel(content, "Authentication");
        chkWindows = new CheckBox { Text = "Windows Authentication", AutoSize = true, Anchor = AnchorStyles.Left };
        chkWindows.CheckedChanged += (_, _) => ToggleSqlCredentials();
        AddControl(content, chkWindows, 1, 2);

        AddField(content, "Username", out txtUser);
        content.SetColumnSpan(txtUser, 2);
        AddField(content, "Password", out txtPassword);
        txtPassword.UseSystemPasswordChar = true;
        btnTest = new Button { Text = "Test Connection", Dock = DockStyle.Fill, Height = 32 };
        btnTest.Click += (_, _) => TestConnection();
        AddControl(content, btnTest, 2, 1);

        AddSection(content, "EMPLOYEE SELECTION");
        AddLabel(content, "Employee Mode");
        chkAllEmployees = new CheckBox { Text = "Process All Employees", AutoSize = true, Anchor = AnchorStyles.Left };
        chkAllEmployees.CheckedChanged += (_, _) => UpdateEmployeeControls();
        AddControl(content, chkAllEmployees, 1, 2);

        AddLabel(content, "Search Employee");
        txtEmployeeSearch = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Search employee code..." };
        txtEmployeeSearch.TextChanged += (_, _) => RefreshEmployeeList();
        AddControl(content, txtEmployeeSearch, 1, 1);
        btnLoadEmployees = new Button { Text = "Load / Refresh", Dock = DockStyle.Fill };
        btnLoadEmployees.Click += (_, _) => LoadEmployees();
        AddControl(content, btnLoadEmployees, 2, 1);

        AddLabel(content, "Employees");
        lstEmployees = new CheckedListBox
        {
            Dock = DockStyle.Fill,
            CheckOnClick = true,
            IntegralHeight = false,
            BorderStyle = BorderStyle.FixedSingle
        };
        lstEmployees.ItemCheck += (_, e) =>
        {
            if (loadingEmployeeList) return;
            var code = lstEmployees.Items[e.Index]?.ToString();
            if (string.IsNullOrWhiteSpace(code)) return;
            BeginInvoke(new Action(() =>
            {
                if (e.NewValue == CheckState.Checked) selectedEmployeeCodes.Add(code);
                else selectedEmployeeCodes.Remove(code);
                UpdateEmployeeCount();
            }));
        };
        AddControl(content, lstEmployees, 1, 2);
        content.RowStyles[content.RowCount - 1].Height = 170;

        AddLabel(content, "Selection Tools");
        var employeeButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoSize = true };
        var btnSelectAll = new Button { Text = "Select All", AutoSize = true };
        btnSelectAll.Click += (_, _) => SetVisibleEmployeesChecked(true);
        var btnClear = new Button { Text = "Clear Selection", AutoSize = true };
        btnClear.Click += (_, _) => SetVisibleEmployeesChecked(false);
        employeeButtons.Controls.Add(btnSelectAll);
        employeeButtons.Controls.Add(btnClear);
        AddControl(content, employeeButtons, 1, 2);

        AddLabel(content, "Selection Status");
        lblEmployeeCount = new Label { Text = "Employees loaded: 0 | Selected: 0", AutoSize = true, ForeColor = SystemColors.GrayText, Padding = new Padding(0, 5, 0, 5) };
        AddControl(content, lblEmployeeCount, 1, 2);

        AddSection(content, "REPORT SETTINGS");
        AddLabel(content, "Report Date");
        dtDate = new DateTimePicker { Dock = DockStyle.Left, Width = 190, Format = DateTimePickerFormat.Custom, CustomFormat = "dd-MMM-yyyy" };
        AddControl(content, dtDate, 1, 2);

        AddLabel(content, "Output Folder");
        txtOutput = new TextBox { Dock = DockStyle.Fill };
        AddControl(content, txtOutput, 1, 1);
        btnBrowse = new Button { Text = "Browse...", Dock = DockStyle.Fill };
        btnBrowse.Click += (_, _) => BrowseOutput();
        AddControl(content, btnBrowse, 2, 1);

        AddLabel(content, "File Handling");
        chkOverwrite = new CheckBox { Text = "Overwrite existing report", AutoSize = true, Anchor = AnchorStyles.Left };
        AddControl(content, chkOverwrite, 1, 2);

        AddSection(content, "AUTOMATIC DAILY REPORT");
        AddLabel(content, "Automatic Daily");
        chkAuto = new CheckBox { Text = "Generate previous day's report automatically using saved employee mode/selection", AutoSize = true, Anchor = AnchorStyles.Left };
        AddControl(content, chkAuto, 1, 2);

        AddLabel(content, "Automatic Time");
        dtTime = new DateTimePicker { Dock = DockStyle.Left, Width = 110, Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true };
        AddControl(content, dtTime, 1, 2);

        var actionPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 10, 0, 10), WrapContents = false };
        btnGenerate = new Button { Text = "Generate Report", Width = 175, Height = 40 };
        btnGenerate.Click += (_, _) => GenerateManual();
        btnSchedule = new Button { Text = "Set Daily Schedule", Width = 175, Height = 40 };
        btnSchedule.Click += (_, _) => SetSchedule();
        actionPanel.Controls.Add(btnGenerate);
        actionPanel.Controls.Add(btnSchedule);
        AddControl(content, actionPanel, 1, 2);

        lblStatus = new Label { Text = "Ready. Connect to SQL Server, then load employees.", Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(10, 7, 10, 5), AutoEllipsis = true };
        root.Controls.Add(lblStatus, 0, 2);
    }

    private void AddSection(TableLayoutPanel table, string text)
    {
        int row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        var label = new Label { Text = text, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = SystemColors.Highlight, TextAlign = ContentAlignment.MiddleLeft };
        table.Controls.Add(label, 0, row);
        table.SetColumnSpan(label, 3);
    }

    private void AddLabel(TableLayoutPanel table, string text)
    {
        int row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        var label = new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        table.Controls.Add(label, 0, row);
    }

    private void AddField(TableLayoutPanel table, string label, out TextBox textBox)
    {
        AddLabel(table, label);
        textBox = new TextBox { Dock = DockStyle.Fill };
        AddControl(table, textBox, 1, 2);
    }

    private void AddControl(TableLayoutPanel table, Control control, int column, int columnSpan)
    {
        int row = table.RowCount - 1;
        table.Controls.Add(control, column, row);
        if (columnSpan > 1) table.SetColumnSpan(control, columnSpan);
        control.Margin = new Padding(3, 4, 3, 4);
    }

    private void LoadValues()
    {
        txtServer.Text = settings.Server;
        txtDatabase.Text = settings.Database;
        txtUser.Text = settings.Username;
        txtPassword.Text = settings.Password;
        txtOutput.Text = settings.OutputFolder;
        chkWindows.Checked = settings.WindowsAuthentication;
        chkAuto.Checked = settings.AutoEnabled;
        chkOverwrite.Checked = settings.OverwriteExisting;
        chkAllEmployees.Checked = settings.AllEmployees;
        selectedEmployeeCodes.Clear();
        foreach (var code in settings.SelectedEmployeeCodes) selectedEmployeeCodes.Add(code);
        if (TimeSpan.TryParseExact(settings.AutoTime, @"hh\:mm", CultureInfo.InvariantCulture, out var t)) dtTime.Value = DateTime.Today.Add(t);
        else dtTime.Value = DateTime.Today.AddHours(9).AddMinutes(30);
        dtDate.Value = DateTime.Today.AddDays(-1);
        ToggleSqlCredentials();
        UpdateEmployeeControls();
    }

    private void ReadValues()
    {
        settings.Server = txtServer.Text.Trim();
        settings.Database = txtDatabase.Text.Trim();
        settings.Username = txtUser.Text.Trim();
        settings.Password = txtPassword.Text;
        settings.OutputFolder = txtOutput.Text.Trim();
        settings.WindowsAuthentication = chkWindows.Checked;
        settings.AutoEnabled = chkAuto.Checked;
        settings.OverwriteExisting = chkOverwrite.Checked;
        settings.AutoTime = dtTime.Value.ToString("HH:mm");
        settings.AllEmployees = chkAllEmployees.Checked;
        settings.SelectedEmployeeCodes = selectedEmployeeCodes.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
        settings.Save();
    }

    private void ToggleSqlCredentials() => txtUser.Enabled = txtPassword.Enabled = !chkWindows.Checked;

    private void UpdateEmployeeControls()
    {
        bool enabled = !chkAllEmployees.Checked;
        txtEmployeeSearch.Enabled = enabled;
        lstEmployees.Enabled = enabled;
        UpdateEmployeeCount();
    }

    private void LoadEmployees()
    {
        try
        {
            ReadConnectionValuesOnly();
            SetStatus("Loading employee codes from dbo.AttenInfo...");
            btnLoadEmployees.Enabled = false;
            allEmployeeCodes = ReportGenerator.GetEmployeeCodes(settings);
            foreach (var savedCode in settings.SelectedEmployeeCodes) selectedEmployeeCodes.Add(savedCode);
            RefreshEmployeeList();
            SetStatus($"Loaded {allEmployeeCodes.Count} employee codes.");
        }
        catch (Exception ex)
        {
            SetStatus("Could not load employees.");
            MessageBox.Show(this, ex.Message, "Load Employees Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { btnLoadEmployees.Enabled = true; }
    }

    private void ReadConnectionValuesOnly()
    {
        settings.Server = txtServer.Text.Trim();
        settings.Database = txtDatabase.Text.Trim();
        settings.Username = txtUser.Text.Trim();
        settings.Password = txtPassword.Text;
        settings.WindowsAuthentication = chkWindows.Checked;
    }

    private void RefreshEmployeeList()
    {
        if (lstEmployees == null) return;
        var filtered = allEmployeeCodes.Where(x => x.Contains(txtEmployeeSearch.Text.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        loadingEmployeeList = true;
        lstEmployees.BeginUpdate();
        lstEmployees.Items.Clear();
        foreach (var code in filtered) lstEmployees.Items.Add(code, selectedEmployeeCodes.Contains(code));
        lstEmployees.EndUpdate();
        loadingEmployeeList = false;
        UpdateEmployeeCount();
    }

    private void SetVisibleEmployeesChecked(bool isChecked)
    {
        // Select All applies to every loaded employee, including codes hidden by the search filter.
        if (isChecked)
        {
            foreach (var code in allEmployeeCodes) selectedEmployeeCodes.Add(code);
        }
        else
        {
            // Clear Selection clears the complete selection, not just the filtered view.
            selectedEmployeeCodes.Clear();
        }
        RefreshEmployeeList();
        UpdateEmployeeCount();
    }

    private void UpdateEmployeeCount()
    {
        if (lblEmployeeCount == null || lstEmployees == null) return;
        int selectedCount = selectedEmployeeCodes.Count;
        lblEmployeeCount.Text = $"Employees loaded: {allEmployeeCodes.Count} | Selected: {selectedCount}";
    }

    private void BrowseOutput()
    {
        using var dlg = new FolderBrowserDialog { SelectedPath = txtOutput.Text };
        if (dlg.ShowDialog(this) == DialogResult.OK) txtOutput.Text = dlg.SelectedPath;
    }

    private void TestConnection()
    {
        try
        {
            ReadConnectionValuesOnly();
            SetStatus("Testing SQL connection...");
            ReportGenerator.TestConnection(settings);
            SetStatus("SQL connection successful. Loading employees...");
            LoadEmployees();
            MessageBox.Show(this, "SQL connection successful. Employee list refreshed.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            SetStatus("Connection failed.");
            MessageBox.Show(this, ex.Message, "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void GenerateManual()
    {
        try
        {
            ReadValues();
            SetBusy(true);
            SetStatus("Generating report...");
            var path = ReportGenerator.Generate(settings, dtDate.Value.Date);
            SetStatus($"Report created: {path}");
            MessageBox.Show(this, $"Report created successfully.\n\n{path}", "Report Generated", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            SetStatus("Report generation failed.");
            MessageBox.Show(this, ex.Message, "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    private void SetSchedule()
    {
        try
        {
            ReadValues();
            if (!settings.AllEmployees && settings.SelectedEmployeeCodes.Count == 0)
                throw new Exception("Select at least one employee, or enable Process All Employees, before setting the automatic schedule.");

            var taskName = "Attendance Report Utility - Daily";
            var exe = Environment.ProcessPath ?? Application.ExecutablePath;
            var time = dtTime.Value.ToString("HH:mm");
            var psi = new ProcessStartInfo
            {
                FileName = "schtasks.exe", UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
                Arguments = $"/Create /TN \"{taskName}\" /SC DAILY /ST {time} /TR \"\\\"{exe}\\\" --auto\" /F"
            };
            using var p = Process.Start(psi)!;
            var output = p.StandardOutput.ReadToEnd();
            var error = p.StandardError.ReadToEnd();
            p.WaitForExit();
            if (p.ExitCode != 0) throw new Exception(string.IsNullOrWhiteSpace(error) ? output : error);
            SetStatus($"Daily schedule set for {time}.");
            MessageBox.Show(this, $"Automatic report is scheduled daily at {time}.\n\nSaved employee mode/selection will be used.", "Schedule Created", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Schedule Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void SetBusy(bool busy)
    {
        btnGenerate.Enabled = !busy;
        btnTest.Enabled = !busy;
        btnLoadEmployees.Enabled = !busy;
        Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
    }

    private void SetStatus(string text) => lblStatus.Text = text;
}
