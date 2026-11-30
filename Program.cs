using System;
using System.Windows.Forms;

namespace AttendanceReportUtility;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        var settings = AppSettings.Load();
        if (args.Any(a => string.Equals(a, "--auto", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                ReportGenerator.Generate(settings, DateTime.Today.AddDays(-1));
                Environment.ExitCode = 0;
            }
            catch (Exception ex)
            {
                File.AppendAllText(AppSettings.LogFile,
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} AUTO ERROR: {ex}{Environment.NewLine}");
                Environment.ExitCode = 1;
            }
            return;
        }

        Application.Run(new MainForm(settings));
    }
}
