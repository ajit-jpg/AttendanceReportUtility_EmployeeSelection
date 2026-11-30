using System.Text.Json;

namespace AttendanceReportUtility;

public sealed class AppSettings
{
    public string Server { get; set; } = "10.245.16.35";
    public string Database { get; set; } = "etimetracklite1";
    public bool WindowsAuthentication { get; set; } = true;
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string OutputFolder { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "AttendanceReports");
    public bool OverwriteExisting { get; set; } = true;
    public bool AutoEnabled { get; set; } = true;
    public string AutoTime { get; set; } = "09:30";

    // When true, the report includes every employee currently present in dbo.AttenInfo.
    // When false, only SelectedEmployeeCodes are included.
    public bool AllEmployees { get; set; } = true;
    public List<string> SelectedEmployeeCodes { get; set; } = new();

    public static string AppFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AttendanceReportUtility");
    public static string SettingsFile => Path.Combine(AppFolder, "settings.json");
    public static string LogFile => Path.Combine(AppFolder, "attendance_report.log");

    public static AppSettings Load()
    {
        try
        {
            Directory.CreateDirectory(AppFolder);
            if (File.Exists(SettingsFile))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsFile)) ?? new AppSettings();
        }
        catch { }
        return new AppSettings();
    }

    public void Save()
    {
        Directory.CreateDirectory(AppFolder);
        File.WriteAllText(SettingsFile, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
