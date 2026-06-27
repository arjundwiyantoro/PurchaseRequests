using System.Data;
using ClosedXML.Excel;

namespace PurchaseRequest.Services;

public class ExportService
{
    public byte[] ExportToExcel(DataTable table, string sheetName = "Sheet1")
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(table, sheetName);

        ws.Columns().AdjustToContents(1, 50);
        var headerRow = ws.Row(1);
        headerRow.Style.Font.Bold = true;
        headerRow.Style.Fill.BackgroundColor = XLColor.FromArgb(30, 41, 59);
        headerRow.Style.Font.FontColor = XLColor.White;
        ws.SheetView.FreezeRows(1);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public DataTable CreatePurchaseRequestTable(IEnumerable<Models.PurchaseRequestModel> data)
    {
        var dt = new DataTable();
        dt.Columns.Add("Request No", typeof(string));
        dt.Columns.Add("Date", typeof(string));
        dt.Columns.Add("Department", typeof(string));
        dt.Columns.Add("Status", typeof(string));
        dt.Columns.Add("Grand Total", typeof(decimal));
        dt.Columns.Add("Items", typeof(int));

        foreach (var pr in data)
        {
            dt.Rows.Add(pr.RequestNo, pr.RequestDate.ToString("dd MMM yyyy"),
                pr.Department, pr.Status, pr.GrandTotal, pr.Items?.Count ?? 0);
        }
        return dt;
    }

    public DataTable CreateAuditLogTable(IEnumerable<Models.AuditLog> data)
    {
        var dt = new DataTable();
        dt.Columns.Add("Date/Time", typeof(string));
        dt.Columns.Add("User", typeof(string));
        dt.Columns.Add("Action", typeof(string));
        dt.Columns.Add("Entity", typeof(string));
        dt.Columns.Add("Entity ID", typeof(long));
        dt.Columns.Add("Details", typeof(string));

        foreach (var log in data)
        {
            var details = "";
            if (!string.IsNullOrEmpty(log.NewValues)) details += "New: " + log.NewValues;
            if (!string.IsNullOrEmpty(log.OldValues)) details += (details != "" ? " | " : "") + "Old: " + log.OldValues;

            dt.Rows.Add(log.CreatedAt.ToString("dd MMM yyyy HH:mm"), log.Username ?? "-",
                log.Action, log.EntityType, log.EntityId ?? 0, details);
        }
        return dt;
    }

    public DataTable CreateDepartmentTable(IEnumerable<Models.DepartmentModel> data)
    {
        var dt = new DataTable();
        dt.Columns.Add("Code", typeof(string));
        dt.Columns.Add("Name", typeof(string));
        dt.Columns.Add("Cost Center", typeof(string));
        dt.Columns.Add("Budget Limit", typeof(decimal));
        dt.Columns.Add("Active", typeof(string));

        foreach (var dept in data)
        {
            dt.Rows.Add(dept.DeptCode, dept.DeptName, dept.CostCenterCode ?? "-",
                dept.BudgetLimit, dept.IsActive ? "Yes" : "No");
        }
        return dt;
    }
}
