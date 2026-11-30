ATTENDANCE REPORT UTILITY - EMPLOYEE SELECTION VERSION

This update adds employee filtering to the existing utility.

SQL Server: 10.245.16.35
Database: etimetracklite1
Table: dbo.AttenInfo
Employee list source: DISTINCT EmpCode from dbo.AttenInfo

Employee modes:
- Process All Employees: includes all employees currently present in dbo.AttenInfo.
- Uncheck Process All Employees and check one employee: single employee report.
- Check several employees: multiple employee report.
- Select All: checks all employee codes currently loaded in the list.
- Clear Selection: clears the currently displayed employee checks.
- Search Employee: filters the visible list by employee code.

Important:
- Click Test Connection or Load / Refresh to load employee codes.
- Select employees, then generate the report.
- The selected employee codes and All Employees mode are saved in the user's settings.
- The automatic daily task uses the saved employee mode/selection at the configured time.
- If Process All Employees is unchecked, at least one employee must be selected.

Report columns remain:
Employee Code | Punch Date | Time Punch | Direction

Build the self-contained Windows x64 EXE with GitHub Actions:
Actions -> Build Windows EXE -> Run workflow.
