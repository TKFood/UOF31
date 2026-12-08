using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Ede.Uof.EIP.SystemInfo;
using Ede.Uof.Utility.Data;
using Ede.Uof.Utility.Page.Common;
using OfficeOpenXml;
using Telerik.Web.UI;

/// <summary>
/// 查詢 1004.無品號試吃製作申請單、2001.產品開發+包裝設計申請單、2001A.產品開發+包裝設計申請單(行企專用)
/// 顯示表單編號、主旨，並可記錄工時(新增/修改/刪除)
/// 工時資料表：192.168.1.223 [UOF].[dbo].[TB_UOF_FORMS_WORKHOURS] (connectionstring)
/// </summary>
public partial class CDS_WebPage_COWORK_SALES_UOF_FORMS_WORKHOURS : Ede.Uof.Utility.Page.BasePage
{
    DataTable EXCELLDT = new DataTable();

    // 要查詢的表單
    private static readonly string[] FORM_NAMES = new string[]
    {
        "1004.無品號試吃製作申請單",
        "2001.產品開發+包裝設計申請單",
        "2001A.產品開發+包裝設計申請單(行企專用)"
    };

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            // 預設本月 1 號 ~ 月底
            DateTime today = DateTime.Today;
            DateTime firstDay = new DateTime(today.Year, today.Month, 1);
            txtDateStart.Text = firstDay.ToString("yyyy-MM-dd");
            txtDateEnd.Text = firstDay.AddMonths(1).AddDays(-1).ToString("yyyy-MM-dd");

            BindDropDownList1();
            BindGrid();
        }
    }

    #region FUNCTION
    private void BindDropDownList1()
    {
        DropDownList1.Items.Clear();
        DropDownList1.Items.Add(new ListItem("全部", "全部"));
        foreach (string name in FORM_NAMES)
        {
            DropDownList1.Items.Add(new ListItem(name, name));
        }
    }

    private void BindGrid()
    {
        string connectionString = ConfigurationManager.ConnectionStrings["connectionstring"].ToString();
        Ede.Uof.Utility.Data.DatabaseHelper m_db = new Ede.Uof.Utility.Data.DatabaseHelper(connectionString);

        StringBuilder filterForm = new StringBuilder();
        StringBuilder filterStatus = new StringBuilder();
        StringBuilder filterDate = new StringBuilder();
        StringBuilder filterKeyword = new StringBuilder();

        // 表單名稱
        string formName = DropDownList1.SelectedValue;
        if (!string.IsNullOrEmpty(formName) && formName != "全部")
        {
            filterForm.Append(" AND 表單名稱=@FormName ");
            m_db.AddParameter("@FormName", formName);
        }

        // 表單狀態 (簽核中 = 與 SALES_UOF_FORMS 相同條件)
        if (DropDownList2.SelectedValue == "RUNNING")
        {
            filterStatus.Append(" AND ISNULL(TASK_STATUS,'') NOT IN ('2','3') ");
        }

        // 申請日期 區間 (空白則不限制)
        DateTime dStart, dEnd;
        if (DateTime.TryParse(txtDateStart.Text.Trim(), out dStart))
        {
            filterDate.Append(" AND BEGIN_TIME >= @DATE_START ");
            m_db.AddParameter("@DATE_START", dStart.Date);
        }
        if (DateTime.TryParse(txtDateEnd.Text.Trim(), out dEnd))
        {
            // 含當天整天
            filterDate.Append(" AND BEGIN_TIME < @DATE_END ");
            m_db.AddParameter("@DATE_END", dEnd.Date.AddDays(1));
        }

        // 表單編號/主旨 關鍵字
        string keyword = QUERY_TextBox1.Text.Trim();
        if (!string.IsNullOrEmpty(keyword))
        {
            filterKeyword.Append(" AND (表單編號 LIKE '%'+@KEYWORD+'%' OR 主旨 LIKE '%'+@KEYWORD+'%') ");
            m_db.AddParameter("@KEYWORD", keyword);
        }

        string sql = string.Format(@"
                                    SELECT TEMP.*
                                    FROM
                                    (
                                        SELECT
                                            f.FORM_NAME       AS '表單名稱',
                                            t.DOC_NBR         AS '表單編號',
                                            CASE
                                                WHEN f.FORM_NAME = '1004.無品號試吃製作申請單'
                                                    THEN STUFF((
                                                        SELECT N',' + C.value('@fieldValue','nvarchar(200)')
                                                        FROM CURRENT_DOC.nodes('/Form/FormFieldValue/FieldItem[@fieldId=""DETAILS""]/DataGrid/Row/Cell[@fieldId=""DVV01""]') AS T(C)
                                                        FOR XML PATH(''), TYPE
                                                    ).value('.', 'nvarchar(max)'), 1, 1, '')
                                                WHEN f.FORM_NAME = '2001.產品開發+包裝設計申請單'
                                                    THEN t.CURRENT_DOC.value('(/Form/FormFieldValue/FieldItem[@fieldId=""FIELD3""]/@fieldValue)[1]', 'nvarchar(max)')
                                                WHEN f.FORM_NAME = '2001A.產品開發+包裝設計申請單(行企專用)'
                                                    THEN t.CURRENT_DOC.value('(/Form/FormFieldValue/FieldItem[@fieldId=""FIELD3""]/@fieldValue)[1]', 'nvarchar(max)')
                                                ELSE NULL
                                            END AS '主旨',
                                            u.NAME            AS '申請者',
                                            CONVERT(nvarchar,t.BEGIN_TIME,111) AS '申請日期',
                                            ISNULL(w.TOTAL_HOURS,0) AS '總工時',
                                            ISNULL(w.CNT,0) AS '明細筆數',
                                            t.TASK_ID,
                                            t.TASK_STATUS,
                                            t.BEGIN_TIME
                                        FROM [UOF].dbo.TB_WKF_TASK AS t WITH (NOLOCK)
                                        LEFT JOIN [UOF].dbo.TB_EB_USER AS u
                                            ON u.USER_GUID = t.USER_GUID
                                        JOIN [UOF].dbo.TB_WKF_FORM_VERSION AS fv
                                            ON t.FORM_VERSION_ID = fv.FORM_VERSION_ID
                                        JOIN [UOF].dbo.TB_WKF_FORM AS f
                                            ON f.FORM_ID = fv.FORM_ID
                                        LEFT JOIN
                                        (
                                            SELECT [DOC_NBR], SUM([WORK_HOURS]) AS TOTAL_HOURS, COUNT(*) AS CNT
                                            FROM [UOF].[dbo].[TB_UOF_FORMS_WORKHOURS]
                                            GROUP BY [DOC_NBR]
                                        ) AS w
                                            ON w.DOC_NBR = t.DOC_NBR
                                        WHERE 1=1
                                            AND f.FORM_NAME IN (
                                                N'1004.無品號試吃製作申請單',
                                                N'2001.產品開發+包裝設計申請單',
                                                N'2001A.產品開發+包裝設計申請單(行企專用)'
                                            )
                                    ) AS TEMP
                                    WHERE 1=1
                                    {0}
                                    {1}
                                    {2}
                                    {3}
                                    ORDER BY TEMP.表單名稱, TEMP.表單編號 DESC;
                                ", filterForm, filterStatus, filterDate, filterKeyword);

        DataTable dt = new DataTable();
        using (IDataReader reader = m_db.ExecuteReader(sql))
        {
            dt.Load(reader);
        }
        EXCELLDT = dt;

        Grid1.DataSource = dt.Rows.Count > 0 ? dt : null;
        Grid1.DataBind();
    }

    // ===== 工時記錄 =====
    private Ede.Uof.Utility.Data.DatabaseHelper GetUofDb()
    {
        // 192.168.1.223 UOF
        string connectionString = ConfigurationManager.ConnectionStrings["connectionstring"].ToString();
        return new Ede.Uof.Utility.Data.DatabaseHelper(connectionString);
    }

    private void BindHours()
    {
        Ede.Uof.Utility.Data.DatabaseHelper m_db = GetUofDb();

        string sql = @"
                        SELECT
                            [ID]
                            ,[DOC_NBR]
                            ,[WORK_DATE]
                            ,[WORK_HOURS]
                            ,[MEMO]
                            ,[CREATE_NAME]
                            ,ISNULL([MODIFY_DATE],[CREATE_DATE]) AS LAST_DATE
                        FROM [UOF].[dbo].[TB_UOF_FORMS_WORKHOURS]
                        WHERE [DOC_NBR]=@DOC_NBR
                        ORDER BY [WORK_DATE], [ID]
                        ";
        m_db.AddParameter("@DOC_NBR", hfDOC_NBR.Value);

        DataTable dt = new DataTable();
        using (IDataReader reader = m_db.ExecuteReader(sql))
        {
            dt.Load(reader);
        }

        GridView2.DataSource = dt;
        GridView2.DataBind();

        decimal total = 0;
        foreach (DataRow dr in dt.Rows)
        {
            if (dr["WORK_HOURS"] != DBNull.Value)
            {
                total += Convert.ToDecimal(dr["WORK_HOURS"]);
            }
        }
        lblTotal.Text = total.ToString("0.##");
    }

    /// <summary>
    /// 檢查工時：必須是數字、大於 0、不超過 999
    /// </summary>
    private bool TryParseHours(string text, out decimal hours)
    {
        hours = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (!decimal.TryParse(text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out hours)) return false;
        return hours > 0 && hours <= 999;
    }

    private object ParseDateOrNull(string text)
    {
        DateTime d;
        if (!string.IsNullOrWhiteSpace(text) && DateTime.TryParse(text.Trim(), out d))
        {
            return d.Date;
        }
        return DBNull.Value;
    }

    private void ShowMsg(string msg, bool ok)
    {
        lblMsg.Text = msg;
        lblMsg.CssClass = ok ? "msg-ok" : "msg-err";
    }

    public void ADD_WORKHOURS(string DOC_NBR, string TASK_ID, string FORM_NAME, object WORK_DATE, decimal WORK_HOURS, string MEMO)
    {
        Ede.Uof.Utility.Data.DatabaseHelper m_db = GetUofDb();

        string sql = @"
                        INSERT INTO [UOF].[dbo].[TB_UOF_FORMS_WORKHOURS]
                        ([DOC_NBR],[TASK_ID],[FORM_NAME],[WORK_DATE],[WORK_HOURS],[MEMO],[CREATE_USER],[CREATE_NAME],[CREATE_DATE])
                        VALUES
                        (@DOC_NBR,@TASK_ID,@FORM_NAME,@WORK_DATE,@WORK_HOURS,@MEMO,@CREATE_USER,@CREATE_NAME,GETDATE())
                        ";
        m_db.AddParameter("@DOC_NBR", DOC_NBR);
        m_db.AddParameter("@TASK_ID", TASK_ID);
        m_db.AddParameter("@FORM_NAME", FORM_NAME);
        m_db.AddParameter("@WORK_DATE", WORK_DATE);
        m_db.AddParameter("@WORK_HOURS", WORK_HOURS);
        m_db.AddParameter("@MEMO", MEMO ?? "");
        m_db.AddParameter("@CREATE_USER", Current.Account);
        m_db.AddParameter("@CREATE_NAME", Current.Name);

        m_db.ExecuteNonQuery(sql);
    }

    public void UPDATE_WORKHOURS(string ID, object WORK_DATE, decimal WORK_HOURS, string MEMO)
    {
        Ede.Uof.Utility.Data.DatabaseHelper m_db = GetUofDb();

        string sql = @"
                        UPDATE [UOF].[dbo].[TB_UOF_FORMS_WORKHOURS]
                        SET [WORK_DATE]=@WORK_DATE
                            ,[WORK_HOURS]=@WORK_HOURS
                            ,[MEMO]=@MEMO
                            ,[MODIFY_USER]=@MODIFY_USER
                            ,[MODIFY_DATE]=GETDATE()
                        WHERE [ID]=@ID
                        ";
        m_db.AddParameter("@ID", ID);
        m_db.AddParameter("@WORK_DATE", WORK_DATE);
        m_db.AddParameter("@WORK_HOURS", WORK_HOURS);
        m_db.AddParameter("@MEMO", MEMO ?? "");
        m_db.AddParameter("@MODIFY_USER", Current.Account);

        m_db.ExecuteNonQuery(sql);
    }

    public void DELETE_WORKHOURS(string ID)
    {
        Ede.Uof.Utility.Data.DatabaseHelper m_db = GetUofDb();

        string sql = @"DELETE [UOF].[dbo].[TB_UOF_FORMS_WORKHOURS] WHERE [ID]=@ID";
        m_db.AddParameter("@ID", ID);

        m_db.ExecuteNonQuery(sql);
    }

    public void MsgBox(string ex, Page pg, object obj)
    {
        string script = "alert('" + ex.Replace("\r\n", "\\n").Replace("'", "") + "');";
        ScriptManager.RegisterStartupScript(pg, obj.GetType(), "AlertScript", script, true);
    }
    #endregion

    #region GRID1 (表單清單)
    protected void grid1_PageIndexChanging(object sender, GridViewPageEventArgs e)
    {
        //與 SALES_UOF_FORMS 相同，分頁由 Fast:Grid 處理
    }

    protected void Grid1_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType == DataControlRowType.DataRow)
        {
            string taskId = DataBinder.Eval(e.Row.DataItem, "TASK_ID") as string;
            HyperLink hlTask = (HyperLink)e.Row.FindControl("hlTask");

            if (!string.IsNullOrEmpty(taskId))
            {
                hlTask.NavigateUrl = string.Format("https://eip.tkfood.com.tw/UOF/wkf/formuse/viewform.aspx?TASK_ID={0}", taskId);
            }
            else
            {
                hlTask.Visible = false;
            }

            // 多筆明細時，總工時 = 明細加總，只能從「明細」修改
            int cnt = Convert.ToInt32(DataBinder.Eval(e.Row.DataItem, "明細筆數"));
            TextBox txtTotal = (TextBox)e.Row.FindControl("txtTotal");
            Button btnHours = (Button)e.Row.FindControl("btnHours");
            if (txtTotal != null && cnt > 1)
            {
                txtTotal.ReadOnly = true;
                txtTotal.AutoPostBack = false;
                txtTotal.BackColor = System.Drawing.Color.FromArgb(238, 238, 238);
                txtTotal.ToolTip = "有 " + cnt + " 筆明細，請按「明細」修改";
            }
            else if (txtTotal != null)
            {
                txtTotal.ToolTip = "直接輸入總工時，離開欄位即儲存";
            }
            if (btnHours != null && cnt > 0)
            {
                btnHours.Text = "明細(" + cnt + ")";
            }
        }
    }

    protected string FormatHours(object v)
    {
        if (v == null || v == DBNull.Value) return "";
        decimal d = Convert.ToDecimal(v);
        return d == 0 ? "" : d.ToString("0.##");
    }

    /// <summary>
    /// 直接在清單填寫總工時：
    /// 0 筆明細 → 新增 1 筆；1 筆明細 → 修改該筆工時；清空 → 刪除該筆；多筆明細 → 不允許(請用明細)
    /// </summary>
    protected void txtTotal_TextChanged(object sender, EventArgs e)
    {
        TextBox txt = (TextBox)sender;
        GridViewRow row = txt.NamingContainer as GridViewRow;
        if (row == null) return;

        HiddenField hfRowTaskId = (HiddenField)row.FindControl("hfRowTaskId");
        Label lblDocNbr = (Label)row.FindControl("表單編號");
        Label lblFormName = (Label)row.FindControl("表單名稱");

        string docNbr = lblDocNbr != null ? lblDocNbr.Text : "";
        string taskId = hfRowTaskId != null ? hfRowTaskId.Value : "";
        string formName = lblFormName != null ? lblFormName.Text : "";
        string text = txt.Text.Trim();

        if (string.IsNullOrEmpty(docNbr)) return;

        decimal hours = 0;
        decimal parsedZero;
        bool isClear = string.IsNullOrEmpty(text)
            || (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out parsedZero) && parsedZero == 0);
        if (!isClear && !TryParseHours(text, out hours))
        {
            ShowGridMsg(docNbr + "：工時請輸入大於 0 且不超過 999 的數字", false);
            BindGrid();
            return;
        }

        try
        {
            // 查目前明細
            Ede.Uof.Utility.Data.DatabaseHelper m_db = GetUofDb();
            m_db.AddParameter("@DOC_NBR", docNbr);
            DataTable dt = new DataTable();
            using (IDataReader reader = m_db.ExecuteReader("SELECT [ID] FROM [UOF].[dbo].[TB_UOF_FORMS_WORKHOURS] WHERE [DOC_NBR]=@DOC_NBR"))
            {
                dt.Load(reader);
            }

            if (dt.Rows.Count > 1)
            {
                ShowGridMsg(docNbr + "：已有多筆明細，請按「明細」修改", false);
            }
            else if (dt.Rows.Count == 1)
            {
                string id = dt.Rows[0]["ID"].ToString();
                if (isClear)
                {
                    DELETE_WORKHOURS(id);
                    ShowGridMsg(docNbr + "：已清除工時", true);
                }
                else
                {
                    UPDATE_HOURS_ONLY(id, hours);
                    ShowGridMsg(docNbr + "：工時已儲存 " + hours.ToString("0.##") + " 小時", true);
                }
            }
            else if (!isClear)
            {
                ADD_WORKHOURS(docNbr, taskId, formName, DBNull.Value, hours, "");
                ShowGridMsg(docNbr + "：工時已儲存 " + hours.ToString("0.##") + " 小時", true);
            }
        }
        catch (Exception ex)
        {
            ShowGridMsg(docNbr + "：儲存失敗 " + ex.Message, false);
        }

        BindGrid();
    }

    private void ShowGridMsg(string msg, bool ok)
    {
        lblGridMsg.Text = msg;
        lblGridMsg.CssClass = ok ? "msg-ok" : "msg-err";
    }

    public void UPDATE_HOURS_ONLY(string ID, decimal WORK_HOURS)
    {
        Ede.Uof.Utility.Data.DatabaseHelper m_db = GetUofDb();

        string sql = @"
                        UPDATE [UOF].[dbo].[TB_UOF_FORMS_WORKHOURS]
                        SET [WORK_HOURS]=@WORK_HOURS
                            ,[MODIFY_USER]=@MODIFY_USER
                            ,[MODIFY_DATE]=GETDATE()
                        WHERE [ID]=@ID
                        ";
        m_db.AddParameter("@ID", ID);
        m_db.AddParameter("@WORK_HOURS", WORK_HOURS);
        m_db.AddParameter("@MODIFY_USER", Current.Account);

        m_db.ExecuteNonQuery(sql);
    }

    protected void Grid1_OnRowCommand(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName == "SelectForm")
        {
            GridViewRow row = ((Control)e.CommandSource).NamingContainer as GridViewRow;
            if (row == null) return;

            Label lblDocNbr = (Label)row.FindControl("表單編號");
            Label lblSubject = (Label)row.FindControl("主旨");
            Label lblFormName = (Label)row.FindControl("表單名稱");

            hfTASK_ID.Value = Convert.ToString(e.CommandArgument);
            hfDOC_NBR.Value = lblDocNbr != null ? lblDocNbr.Text : "";
            hfFORM_NAME.Value = lblFormName != null ? lblFormName.Text : "";

            lblDOC_NBR.Text = hfDOC_NBR.Value;
            lblSUBJECT.Text = lblSubject != null ? lblSubject.Text : "";

            txtAddDate.Text = DateTime.Today.ToString("yyyy-MM-dd");
            txtAddHours.Text = "";
            txtAddMemo.Text = "";
            lblMsg.Text = "";

            GridView2.EditIndex = -1;
            PanelHours.Visible = true;
            BindHours();

            lblGridMsg.Text = "";
        }
    }

    public void OnBeforeExport1(object sender, Ede.Uof.Utility.Component.BeforeExportEventArgs e)
    {
        BindGrid();
        if (EXCELLDT != null && EXCELLDT.Rows.Count >= 1)
        {
            SETEXCEL(EXCELLDT);
        }
    }

    public void SETEXCEL(DataTable dt)
    {
        if (dt.Rows.Count == 0) return;

        var fileName = "表單工時" + DateTime.Now.ToString("yyyy-MM-dd--HH-mm-ss") + ".xlsx";
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        string[] headers = { "表單名稱", "表單編號", "主旨", "申請者", "申請日期", "總工時" };

        using (var excel = new ExcelPackage())
        {
            var ws = excel.Workbook.Worksheets.Add("list");
            ws.DefaultRowHeight = 15;

            for (int c = 0; c < headers.Length; c++)
            {
                ws.Cells[1, c + 1].Value = headers[c];
                ws.Cells[1, c + 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                ws.Cells[1, c + 1].Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
                ws.Cells[1, c + 1].Style.Border.BorderAround(OfficeOpenXml.Style.ExcelBorderStyle.Thin);
            }

            int ROWS = 2;
            foreach (DataRow od in dt.Rows)
            {
                for (int c = 0; c < headers.Length; c++)
                {
                    if (headers[c] == "總工時")
                    {
                        ws.Cells[ROWS, c + 1].Value = od[headers[c]] == DBNull.Value ? 0 : Convert.ToDecimal(od[headers[c]]);
                    }
                    else
                    {
                        ws.Cells[ROWS, c + 1].Value = od[headers[c]].ToString();
                    }
                    ws.Cells[ROWS, c + 1].Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
                    ws.Cells[ROWS, c + 1].Style.Border.BorderAround(OfficeOpenXml.Style.ExcelBorderStyle.Thin);
                }
                ROWS++;
            }

            ws.Cells[ws.Dimension.Address].AutoFitColumns();

            var data = excel.GetAsByteArray();
            Response.Clear();
            Response.AddHeader("content-disposition", "attachment;  filename=" + HttpUtility.UrlEncode(fileName));
            Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            Response.BinaryWrite(data);
            Response.Flush();
            Response.End();
        }
    }
    #endregion

    #region GRIDVIEW2 (工時明細：修改/刪除)
    protected void GridView2_RowEditing(object sender, GridViewEditEventArgs e)
    {
        lblMsg.Text = "";
        GridView2.EditIndex = e.NewEditIndex;
        BindHours();
    }

    protected void GridView2_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e)
    {
        lblMsg.Text = "";
        GridView2.EditIndex = -1;
        BindHours();
    }

    protected void GridView2_RowUpdating(object sender, GridViewUpdateEventArgs e)
    {
        string id = Convert.ToString(GridView2.DataKeys[e.RowIndex].Value);
        GridViewRow row = GridView2.Rows[e.RowIndex];

        TextBox txtEditDate = (TextBox)row.FindControl("txtEditDate");
        TextBox txtEditHours = (TextBox)row.FindControl("txtEditHours");
        TextBox txtEditMemo = (TextBox)row.FindControl("txtEditMemo");

        decimal hours;
        if (!TryParseHours(txtEditHours.Text, out hours))
        {
            ShowMsg("工時請輸入大於 0 且不超過 999 的數字", false);
            e.Cancel = true;
            return;
        }

        try
        {
            UPDATE_WORKHOURS(id, ParseDateOrNull(txtEditDate.Text), hours, txtEditMemo.Text.Trim());
            ShowMsg("修改成功", true);
        }
        catch (Exception ex)
        {
            ShowMsg("修改失敗：" + ex.Message, false);
        }

        GridView2.EditIndex = -1;
        BindHours();
        BindGrid();
    }

    protected void GridView2_RowDeleting(object sender, GridViewDeleteEventArgs e)
    {
        string id = Convert.ToString(GridView2.DataKeys[e.RowIndex].Value);

        try
        {
            DELETE_WORKHOURS(id);
            ShowMsg("刪除成功", true);
        }
        catch (Exception ex)
        {
            ShowMsg("刪除失敗：" + ex.Message, false);
        }

        GridView2.EditIndex = -1;
        BindHours();
        BindGrid();
    }
    #endregion

    #region BUTTON
    protected void Button1_Click(object sender, EventArgs e)
    {
        PanelHours.Visible = false;
        BindGrid();
    }

    protected void btnAdd_Click(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(hfDOC_NBR.Value))
        {
            ShowMsg("請先選擇表單", false);
            return;
        }

        decimal hours;
        if (!TryParseHours(txtAddHours.Text, out hours))
        {
            ShowMsg("工時請輸入大於 0 且不超過 999 的數字", false);
            return;
        }

        try
        {
            ADD_WORKHOURS(hfDOC_NBR.Value, hfTASK_ID.Value, hfFORM_NAME.Value,
                ParseDateOrNull(txtAddDate.Text), hours, txtAddMemo.Text.Trim());

            ShowMsg("新增成功", true);
            txtAddHours.Text = "";
            txtAddMemo.Text = "";
        }
        catch (Exception ex)
        {
            ShowMsg("新增失敗：" + ex.Message, false);
        }

        GridView2.EditIndex = -1;
        BindHours();
        BindGrid();
    }

    protected void btnClose_Click(object sender, EventArgs e)
    {
        PanelHours.Visible = false;
        hfDOC_NBR.Value = "";
        hfTASK_ID.Value = "";
        hfFORM_NAME.Value = "";
    }
    #endregion
}
