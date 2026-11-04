using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Ede.Uof.EIP.SystemInfo;
using Ede.Uof.Utility.Data;
using Ede.Uof.Utility.Page.Common;

//20261103 查製令+預排的行事歷
public partial class CDS_WebPage_COWORK_MOC_CALENDAR : Ede.Uof.Utility.Page.BasePage
{
    string ACCOUNT = null;
    string NAME = null;

    protected void Page_Load(object sender, EventArgs e)
    {
        ACCOUNT = Current.Account;
        NAME = Current.User.Name;

        if (!IsPostBack)
        {
            TextBox1.Text = DateTime.Now.ToString("yyyyMM");
            BindAll(true);
        }
    }

    #region FUNCTION
    private DateTime GetMonth()
    {
        DateTime d;
        if (DateTime.TryParseExact(TextBox1.Text.Trim(), "yyyyMM", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
        {
            return new DateTime(d.Year, d.Month, 1);
        }
        DateTime now = DateTime.Now;
        TextBox1.Text = now.ToString("yyyyMM");
        return new DateTime(now.Year, now.Month, 1);
    }

    private DataTable SEARCHDATA(DateTime SDATE, DateTime EDATE)
    {
        string connectionString = ConfigurationManager.ConnectionStrings["ERPconnectionstring"].ToString();
        Ede.Uof.Utility.Data.DatabaseHelper m_db = new Ede.Uof.Utility.Data.DatabaseHelper(connectionString);

        StringBuilder cmdTxt = new StringBuilder();
        cmdTxt.Append(@"
                        SELECT *
                        FROM (
                            SELECT
                                 TA.TA021                  AS [生產線]
                                ,ISNULL(MD.MD002, TA.TA021) AS [生產線別]
                                ,TA.TA009                  AS [預計開工]
                                ,TA.TA006                  AS [品號]
                                ,MB.MB002                  AS [品名]
                                ,TA.TA015                  AS [預計產量]
                                ,TA.TA007                  AS [單位]
                            FROM [TK].dbo.MOCTA AS TA
                            INNER JOIN [TK].dbo.INVMB AS MB ON MB.MB001 = TA.TA006
                            LEFT  JOIN [TK].dbo.CMSMD AS MD ON MD.MD001 = TA.TA021
                            WHERE TA.TA006 >= '4' AND TA.TA006 < '6'
                              AND TA.TA013 <> 'V'
                              AND TA.TA009 >= CONVERT(CHAR(8), @SDATE, 112)
                              AND TA.TA009 <  CONVERT(CHAR(8), @EDATE, 112)

                            UNION ALL

                            SELECT
                                 N'預排'
                                ,ML.[MANU]
                                ,CONVERT(NVARCHAR(8), ML.[MANUDATE], 112)
                                ,ML.[MB001]
                                ,MB.MB002
                                ,ML.[NUM]
                                ,MB.MB004
                            FROM [TKMOC].dbo.MOCMANULINE AS ML
                            INNER JOIN [TK].dbo.INVMB AS MB ON MB.MB001 = ML.MB001
                            WHERE ML.MB001 >= '4' AND ML.MB001 < '6'
                              AND ML.[MANUDATE] >= @SDATE
                              AND ML.[MANUDATE] <  @EDATE
                              AND NOT EXISTS (
                                    SELECT 1
                                    FROM [TKMOC].dbo.MOCMANULINERESULT AS R
                                    WHERE R.SID = ML.ID
                              )
                        ) AS T
                        ORDER BY [預計開工], CASE WHEN [生產線] = N'預排' THEN 1 ELSE 0 END, [生產線別], [品號]
                        ");

        m_db.AddParameter("@SDATE", SDATE);
        m_db.AddParameter("@EDATE", EDATE);

        DataTable dt = new DataTable();
        dt.Load(m_db.ExecuteReader(cmdTxt.ToString()));
        return dt;
    }

    private void BindAll(bool rebuildLines)
    {
        DateTime SDATE = GetMonth();
        DateTime EDATE = SDATE.AddMonths(1);

        lblTitle.Text = SDATE.ToString("yyyy 年 MM 月");

        DataTable dt = SEARCHDATA(SDATE, EDATE);

        // 生產線下拉
        string selected = DropDownList1.SelectedValue;
        if (rebuildLines || DropDownList1.Items.Count == 0)
        {
            DropDownList1.Items.Clear();
            DropDownList1.Items.Add(new ListItem("全部", ""));
            SortedSet<string> lines = new SortedSet<string>();
            foreach (DataRow r in dt.Rows)
            {
                string s = Convert.ToString(r["生產線別"]).Trim();
                if (s.Length > 0) lines.Add(s);
            }
            foreach (string s in lines)
            {
                DropDownList1.Items.Add(new ListItem(s, s));
            }
            if (DropDownList1.Items.FindByValue(selected) != null)
            {
                DropDownList1.SelectedValue = selected;
            }
        }

        // 篩選
        DataTable view = dt;
        if (!string.IsNullOrEmpty(DropDownList1.SelectedValue))
        {
            string line = DropDownList1.SelectedValue;
            view = dt.Clone();
            foreach (DataRow r in dt.Rows)
            {
                if (Convert.ToString(r["生產線別"]).Trim() == line) view.ImportRow(r);
            }
        }

        int mocCnt = 0;
        foreach (DataRow r in view.Rows)
        {
            if (Convert.ToString(r["生產線"]) != "預排") mocCnt++;
        }
        int preCnt = view.Rows.Count - mocCnt;
        lblSummary.Text = string.Format("　共 {0} 筆（製令 {1}、預排 {2}）", view.Rows.Count, mocCnt, preCnt);

        litCalendar.Text = BuildCalendar(SDATE, view);

        Grid1.DataSource = view;
        Grid1.DataBind();
    }

    private string BuildCalendar(DateTime month, DataTable dt)
    {
        // 依日期分組
        Dictionary<string, List<DataRow>> byDay = new Dictionary<string, List<DataRow>>();
        foreach (DataRow r in dt.Rows)
        {
            string key = Convert.ToString(r["預計開工"]).Trim();
            if (!byDay.ContainsKey(key)) byDay[key] = new List<DataRow>();
            byDay[key].Add(r);
        }

        StringBuilder sb = new StringBuilder();
        sb.Append("<table class='moc-cal'><tr>");
        string[] weeks = { "日", "一", "二", "三", "四", "五", "六" };
        foreach (string w in weeks) sb.AppendFormat("<th>{0}</th>", w);
        sb.Append("</tr>");

        DateTime start = month.AddDays(-(int)month.DayOfWeek);         // 當週週日
        DateTime last = month.AddMonths(1).AddDays(-1);
        DateTime end = last.AddDays(6 - (int)last.DayOfWeek);          // 當週週六
        string today = DateTime.Today.ToString("yyyyMMdd");

        for (DateTime d = start; d <= end; d = d.AddDays(1))
        {
            if (d.DayOfWeek == DayOfWeek.Sunday) sb.Append("<tr>");

            string key = d.ToString("yyyyMMdd");
            List<string> css = new List<string>();
            if (d.Month != month.Month) css.Add("other");
            if (key == today) css.Add("today");
            if (d.DayOfWeek == DayOfWeek.Sunday || d.DayOfWeek == DayOfWeek.Saturday) css.Add("weekend");

            sb.AppendFormat("<td class='{0}'>", string.Join(" ", css));

            List<DataRow> items = null;
            bool inMonth = d.Month == month.Month;
            if (inMonth) byDay.TryGetValue(key, out items);

            sb.AppendFormat("<div class='daynum'>{0}{1}</div>",
                d.Day,
                (items != null && items.Count > 0) ? "<span class='daycnt'>" + items.Count + " 筆</span>" : "");

            if (items != null)
            {
                foreach (DataRow r in items)
                {
                    bool isPre = Convert.ToString(r["生產線"]) == "預排";
                    string lineName = Convert.ToString(r["生產線別"]).Trim();
                    string tip = string.Format("{0}｜{1}｜{2} {3}｜{4} {5}",
                        isPre ? "預排" : "製令", lineName,
                        Convert.ToString(r["品號"]).Trim(), Convert.ToString(r["品名"]).Trim(),
                        FormatQty(r["預計產量"]), Convert.ToString(r["單位"]).Trim());

                    sb.AppendFormat("<div class='item {0}' title='{1}'><span class='tag {0}'>{6}</span><span class='line'>[{2}]</span> {3} <span class='qty'>{4}</span>{5}</div>",
                        isPre ? "pre" : "moc",
                        HttpUtility.HtmlAttributeEncode(tip),
                        HttpUtility.HtmlEncode(lineName),
                        HttpUtility.HtmlEncode(Convert.ToString(r["品名"]).Trim()),
                        FormatQty(r["預計產量"]),
                        HttpUtility.HtmlEncode(Convert.ToString(r["單位"]).Trim()),
                        isPre ? "預" : "製");
                }
            }

            sb.Append("</td>");
            if (d.DayOfWeek == DayOfWeek.Saturday) sb.Append("</tr>");
        }

        sb.Append("</table>");
        return sb.ToString();
    }

    private string FormatQty(object v)
    {
        decimal n;
        if (v != null && v != DBNull.Value && decimal.TryParse(v.ToString(), out n))
        {
            return n.ToString("#,0.##");
        }
        return Convert.ToString(v);
    }

    private void ShiftMonth(int m)
    {
        TextBox1.Text = GetMonth().AddMonths(m).ToString("yyyyMM");
        BindAll(true);
    }

    public void MsgBox(String ex, Page pg, Object obj)
    {
        string s = "<SCRIPT language='javascript'>alert('" + ex.Replace("\r\n", "\\n").Replace("'", "") + "'); </SCRIPT>";
        Type cstype = obj.GetType();
        ClientScriptManager cs = pg.ClientScript;
        cs.RegisterClientScriptBlock(cstype, s, s.ToString());
    }
    #endregion

    #region BUTTON
    protected void Button1_Click(object sender, EventArgs e)
    {
        BindAll(true);
    }
    protected void btnPrev_Click(object sender, EventArgs e)
    {
        ShiftMonth(-1);
    }
    protected void btnNext_Click(object sender, EventArgs e)
    {
        ShiftMonth(1);
    }
    protected void btnThisMonth_Click(object sender, EventArgs e)
    {
        TextBox1.Text = DateTime.Now.ToString("yyyyMM");
        BindAll(true);
    }
    protected void grid_PageIndexChanging1(object sender, GridViewPageEventArgs e)
    {
    }
    public void OnBeforeExport1(object sender, Ede.Uof.Utility.Component.BeforeExportEventArgs e)
    {
    }
    #endregion
}
