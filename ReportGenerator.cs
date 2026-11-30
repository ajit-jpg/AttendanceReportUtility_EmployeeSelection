using ClosedXML.Excel;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Text;

namespace AttendanceReportUtility;

public static class ReportGenerator
{
    public static List<string> GetEmployeeCodes(AppSettings settings)
    {
        using var conn = new SqlConnection(BuildConnectionString(settings));
        conn.Open();
        using var cmd = new SqlCommand("SELECT DISTINCT LTRIM(RTRIM(EmpCode)) AS EmpCode FROM dbo.AttenInfo WHERE EmpCode IS NOT NULL AND LTRIM(RTRIM(EmpCode)) <> '' ORDER BY LTRIM(RTRIM(EmpCode));", conn);
        using var reader = cmd.ExecuteReader();
        var employees = new List<string>();
        while (reader.Read())
        {
            var code = reader["EmpCode"]?.ToString()?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) employees.Add(code);
        }
        return employees;
    }

    public static string Generate(AppSettings settings, DateTime reportDate)
    {
        if (string.IsNullOrWhiteSpace(settings.Server)) throw new Exception("SQL Server is required.");
        if (string.IsNullOrWhiteSpace(settings.Database)) throw new Exception("Database is required.");
        if (string.IsNullOrWhiteSpace(settings.OutputFolder)) throw new Exception("Output folder is required.");
        if (!settings.AllEmployees && (settings.SelectedEmployeeCodes == null || settings.SelectedEmployeeCodes.Count == 0))
            throw new Exception("No employees selected. Select one or more employees, or enable All Employees.");

        Directory.CreateDirectory(settings.OutputFolder);
        var fileName = reportDate.ToString("dd-MMM-yyyy") + ".xlsx";
        var outputPath = Path.Combine(settings.OutputFolder, fileName);
        if (File.Exists(outputPath) && !settings.OverwriteExisting)
            throw new IOException($"File already exists: {outputPath}");

        using var conn = new SqlConnection(BuildConnectionString(settings));
        conn.Open();

        var sql = new StringBuilder("""
            SELECT EmpCode, EntryDate, EntryTime, InOutFlag
            FROM dbo.AttenInfo
            WHERE EntryDate >= @FromDate
              AND EntryDate < DATEADD(DAY, 1, @ToDate)
            """);

        using var cmd = new SqlCommand();
        cmd.Connection = conn;
        cmd.Parameters.Add("@FromDate", SqlDbType.Date).Value = reportDate.Date;
        cmd.Parameters.Add("@ToDate", SqlDbType.Date).Value = reportDate.Date;

        if (!settings.AllEmployees)
        {
            var codes = settings.SelectedEmployeeCodes
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (codes.Count == 0) throw new Exception("No valid employee codes are selected.");

            sql.Append(" AND EmpCode IN (");
            for (int i = 0; i < codes.Count; i++)
            {
                if (i > 0) sql.Append(", ");
                var parameterName = "@Emp" + i;
                sql.Append(parameterName);
                cmd.Parameters.Add(parameterName, SqlDbType.NVarChar, 100).Value = codes[i];
            }
            sql.Append(")");
        }

        sql.Append(" ORDER BY EmpCode, EntryDate, EntryTime, srno;");
        cmd.CommandText = sql.ToString();

        using var reader = cmd.ExecuteReader();
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Sheet 1");
        string[] headers = { "Employee Code", "Punch Date", "Time Punch", "Direction" };
        for (int c = 0; c < headers.Length; c++)
        {
            var cell = ws.Cell(1, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        }

        int row = 2;
        while (reader.Read())
        {
            ws.Cell(row, 1).Value = reader["EmpCode"]?.ToString()?.Trim('\u00A0', ' ') ?? "";
            ws.Cell(row, 2).Value = Convert.ToDateTime(reader["EntryDate"]).Date;
            ws.Cell(row, 3).Value = Convert.ToDateTime(reader["EntryTime"]);
            ws.Cell(row, 4).Value = reader["InOutFlag"]?.ToString() ?? "";
            ws.Cell(row, 2).Style.DateFormat.Format = "dd-mmm-yyyy";
            ws.Cell(row, 3).Style.DateFormat.Format = "hh:mm:ss";
            for (int c = 1; c <= 4; c++)
            {
                ws.Cell(row, c).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                ws.Cell(row, c).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            }
            row++;
        }

        ws.Columns(1, 4).AdjustToContents();
        ws.Column(1).Width = Math.Max(ws.Column(1).Width, 16);
        ws.Column(2).Width = Math.Max(ws.Column(2).Width, 15);
        ws.Column(3).Width = Math.Max(ws.Column(3).Width, 14);
        ws.Column(4).Width = Math.Max(ws.Column(4).Width, 12);
        ws.SheetView.FreezeRows(1);
        ws.Range(1, 1, Math.Max(1, row - 1), 4).SetAutoFilter();
        ws.Row(1).Height = 22;

        wb.SaveAs(outputPath);
        File.AppendAllText(AppSettings.LogFile,
            $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} Generated {outputPath}; employee mode: {(settings.AllEmployees ? "ALL" : string.Join(",", settings.SelectedEmployeeCodes))}{Environment.NewLine}");
        return outputPath;
    }

    public static void TestConnection(AppSettings settings)
    {
        using var conn = new SqlConnection(BuildConnectionString(settings));
        conn.Open();
        using var cmd = new SqlCommand("SELECT DB_NAME();", conn);
        _ = cmd.ExecuteScalar();
    }

    private static string BuildConnectionString(AppSettings settings)
    {
        var b = new SqlConnectionStringBuilder
        {
            DataSource = settings.Server,
            InitialCatalog = settings.Database,
            TrustServerCertificate = true,
            ConnectTimeout = 15,
            Encrypt = false
        };
        if (settings.WindowsAuthentication) b.IntegratedSecurity = true;
        else
        {
            b.UserID = settings.Username;
            b.Password = settings.Password;
            b.IntegratedSecurity = false;
        }
        return b.ConnectionString;
    }
}
