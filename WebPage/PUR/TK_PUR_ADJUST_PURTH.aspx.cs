using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Web.UI;
using System.Web.UI.WebControls;
using Ede.Uof.Utility.Data;
using Ede.Uof.EIP.SystemInfo;

/// <summary>
/// 進貨單（PURI09）未稅金額 / 稅額 調整
///
/// 可修改：原幣未稅(TH045)、原幣稅額(TH046)、本幣未稅(TH047)、本幣稅額(TH048)
///   未稅、稅額各為一對；改原幣 → 本幣 = ROUND(原幣 × 匯率)，改本幣 → 原幣 = ROUND(本幣 ÷ 匯率)；本國幣別：原幣 = 本幣
/// 連動：
///   PURTH  TH019 原幣進貨金額 = 原幣未稅(+原幣稅額，應稅內含時) + 扣款金額；TH018 單價 = TH019 ÷ 計價數量
///   PURTG  TG017、TG019、TG028、TG031、TG032 重新加總
///   已確認：INVLA 成本 = 本幣未稅 + 進貨費用；INVMB.MB065、INVMC.MC008 加減差額；INVLD、PCSLA（有專案代號）
/// 不可修改：已有未作廢的應付憑單(ACPTB)、已產生分錄、已關帳、作廢
///   ※ 檢查都在 SAVE_ROW 的修改 SQL 內、鎖定資料後執行，不符合就整段 ROLLBACK
/// 所有 SQL 都直接寫在本檔各方法內（不使用預存程序、不讀外部檔案）
/// 修改紀錄：[TK].dbo.Z_TK_PUR_ADJUST_PURTH（不存在時自動建立）
/// </summary>
public partial class CDS_WebPage_PUR_TK_PUR_ADJUST_PURTH : Ede.Uof.Utility.Page.BasePage
{
    string ACCOUNT = null;

    static string ConnStr
    {
        get { return ConfigurationManager.ConnectionStrings["ERPconnectionstring"].ConnectionString; }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        ACCOUNT = Current.Account;

        if (!IsPostBack)
        {
            DateTime today = DateTime.Today;
            TextBox_SDATE.Text = new DateTime(today.Year, today.Month, 1).ToString("yyyy-MM-dd");
            TextBox_EDATE.Text = today.ToString("yyyy-MM-dd");
        }
    }

    #region 查詢

    void SEARCH()
    {
        // 查詢 SQL
        string cmdTxt = @"
            SELECT TOP 1000
                 PURTG.TG001, PURTG.TG002, PURTH.TH003, PURTG.TG003
                ,PURTG.TG005 + ' ' + ISNULL(PURMA.MA002,'') AS VENDOR
                ,PURTH.TH004, PURTH.TH005
                ,PURTG.TG007, PURTG.TG008, PURTG.TG010
                ,CASE PURTG.TG010 WHEN '1' THEN N'應稅內含' WHEN '2' THEN N'應稅外加' WHEN '3' THEN N'零稅率'
                                  WHEN '4' THEN N'免稅' WHEN '9' THEN N'不計稅' ELSE PURTG.TG010 END AS TAXNAME
                ,PURTH.TH019, PURTH.TH020
                ,PURTH.TH045, PURTH.TH046, PURTH.TH047, PURTH.TH048
                ,PURTH.TH030, ISNULL(PURTH.TH043,'N') AS TH043
                ,ISNULL(AP.APNO,'') AS APNO
                ,CASE WHEN PURTG.TG007 = CMSMA.MA003 THEN 1 ELSE 0 END AS IS_LOCAL
                ,ISNULL(MFO.MF004,2) AS DEC_O
                ,ISNULL(MFL.MF004,0) AS DEC_L
            FROM [TK].dbo.PURTG PURTG
            INNER JOIN [TK].dbo.PURTH PURTH ON PURTH.TH001 = PURTG.TG001 AND PURTH.TH002 = PURTG.TG002
            LEFT JOIN [TK].dbo.PURMA PURMA ON PURMA.MA001 = PURTG.TG005
            CROSS JOIN (SELECT TOP 1 MA003 FROM [TK].dbo.CMSMA) CMSMA
            LEFT JOIN [TK].dbo.CMSMF MFO ON MFO.MF001 = PURTG.TG007
            LEFT JOIN [TK].dbo.CMSMF MFL ON MFL.MF001 = CMSMA.MA003
            OUTER APPLY (
                SELECT TOP 1 TB001 + '-' + TB002 + '-' + TB003 AS APNO
                FROM [TK].dbo.ACPTB
                WHERE TB004 = '1' AND TB005 = PURTH.TH001 AND TB006 = PURTH.TH002
                  AND (TB007 = PURTH.TH003 OR LTRIM(RTRIM(ISNULL(TB007,''))) = '')
                  AND ISNULL(TB012,'') <> 'V'
            ) AP
            WHERE PURTG.TG013 <> 'V' AND ISNULL(PURTH.TH030,'') <> 'V'
              AND (@TG001 = '' OR PURTG.TG001 = @TG001)
              AND (@TG002 = '' OR PURTG.TG002 LIKE '%' + @TG002 + '%')
              AND (@SDATE = '' OR PURTG.TG003 >= @SDATE)
              AND (@EDATE = '' OR PURTG.TG003 <= @EDATE)
              AND (@VENDOR = '' OR PURTG.TG005 LIKE @VENDOR + '%' OR PURMA.MA002 LIKE '%' + @VENDOR + '%')
              AND (@ONLYOPEN = 0 OR (AP.APNO IS NULL AND ISNULL(PURTH.TH043,'N') <> 'Y'))
            ORDER BY PURTG.TG001, PURTG.TG002, PURTH.TH003";

        DatabaseHelper m_db = new DatabaseHelper(ConnStr);
        m_db.AddParameter("@TG001", TextBox_TG001.Text.Trim());
        m_db.AddParameter("@TG002", TextBox_TG002.Text.Trim());
        m_db.AddParameter("@SDATE", YMD(TextBox_SDATE.Text));
        m_db.AddParameter("@EDATE", YMD(TextBox_EDATE.Text));
        m_db.AddParameter("@VENDOR", TextBox_VENDOR.Text.Trim());
        m_db.AddParameter("@ONLYOPEN", CheckBox_ONLYOPEN.Checked ? 1 : 0);

        DataTable dt = new DataTable();
        dt.Load(m_db.ExecuteReader(cmdTxt));

        int editable = 0;
        foreach (DataRow r in dt.Rows)
            if (LOCK_REASON(r) == "") editable++;

        Grid1.DataSource = dt;
        Grid1.DataBind();

        Label_COUNT.Text = string.Format("共 {0} 筆，可修改 {1} 筆{2}", dt.Rows.Count, editable,
            dt.Rows.Count >= 1000 ? "（只顯示前 1000 筆，請縮小條件）" : "");
        Button_SAVEALL.Visible = editable > 0;
    }

    // 2026-12-07 → 20261207
    static string YMD(string s)
    {
        DateTime d;
        if (DateTime.TryParse((s ?? "").Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
            return d.ToString("yyyyMMdd");
        return "";
    }

    static string LOCK_REASON(DataRow r)
    {
        if (r["APNO"].ToString().Trim() != "") return "已有應付憑單\n" + r["APNO"].ToString().Trim();
        if (r["TH043"].ToString().Trim() == "Y") return "已產生分錄";
        return "";
    }

    protected void Grid1_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        DataRow r = ((DataRowView)e.Row.DataItem).Row;
        int decO = Convert.ToInt32(r["DEC_O"]);
        int decL = Convert.ToInt32(r["DEC_L"]);

        // 給前端換算用：放在 <tr> 的 data 屬性
        e.Row.Attributes["data-rate"] = Convert.ToDecimal(r["TG008"]).ToString(CultureInfo.InvariantCulture);
        e.Row.Attributes["data-deco"] = decO.ToString();
        e.Row.Attributes["data-decl"] = decL.ToString();
        e.Row.Attributes["data-local"] = r["IS_LOCAL"].ToString();
        e.Row.Attributes["data-tax"] = r["TG010"].ToString().Trim();
        e.Row.Attributes["data-th020"] = Convert.ToDecimal(r["TH020"]).ToString(CultureInfo.InvariantCulture);
        e.Row.Attributes["data-doc"] = r["TG001"].ToString().Trim() + "-" + r["TG002"].ToString().Trim() + "-" + r["TH003"].ToString().Trim();
        e.Row.CssClass = "pur-row";

        SET_MONEY(e.Row, "045", r["TH045"], decO);
        SET_MONEY(e.Row, "046", r["TH046"], decO);
        SET_MONEY(e.Row, "047", r["TH047"], decL);
        SET_MONEY(e.Row, "048", r["TH048"], decL);

        string reason = LOCK_REASON(r);
        if (reason != "")
        {
            e.Row.CssClass = "pur-row pur-locked";
            foreach (string f in new string[] { "045", "046", "047", "048" })
                ((TextBox)e.Row.FindControl("TextBox_" + f)).Enabled = false;
            ((Button)e.Row.FindControl("Button_SAVE")).Visible = false;
            ((HyperLink)e.Row.FindControl("Link_RESET")).Visible = false;
            Label lock_ = (Label)e.Row.FindControl("Label_LOCK");
            lock_.Text = Server.HtmlEncode(reason).Replace("\n", "<br />");
            lock_.Visible = true;
        }
    }

    static void SET_MONEY(GridViewRow row, string f, object v, int dec)
    {
        string s = NUM(v, dec);
        TextBox tb = (TextBox)row.FindControl("TextBox_" + f);
        tb.Text = s;
        tb.Attributes["data-old"] = s;
        tb.Attributes["data-f"] = f;
        tb.Attributes["oninput"] = "purInput(this)";
        tb.Attributes["autocomplete"] = "off";
        ((Label)row.FindControl("Label_OLD_" + f)).Text = FMT(v, dec);
    }

    static string NUM(object v, int dec)
    {
        if (v == null || v == DBNull.Value) return "0";
        return Math.Round(Convert.ToDecimal(v), dec, MidpointRounding.AwayFromZero).ToString("F" + dec, CultureInfo.InvariantCulture);
    }

    static string FMT(object v, int dec)
    {
        if (v == null || v == DBNull.Value) return "";
        return Math.Round(Convert.ToDecimal(v), dec, MidpointRounding.AwayFromZero).ToString("N" + dec, CultureInfo.InvariantCulture);
    }

    protected void grid_PageIndexChanging1(object sender, GridViewPageEventArgs e)
    {
    }

    // 雖然不應該被觸發，但定義它以避免 HttpException
    protected void Grid1_RowUpdating(object sender, GridViewUpdateEventArgs e)
    {
        Grid1.EditIndex = -1;
    }

    public void OnBeforeExport1(object sender, Ede.Uof.Utility.Component.BeforeExportEventArgs e)
    {
    }
    #endregion

    #region 修改
    protected void Grid1_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "SAVE") return;

        int rowIndex = Convert.ToInt32(e.CommandArgument);
        if (rowIndex < 0 || rowIndex >= Grid1.Rows.Count) return;

        string doc, msg;
        bool ok = SAVE_ROW(Grid1.Rows[rowIndex], out doc, out msg);
        SHOW_RESULT(ok ? 1 : 0, ok ? new List<string>() : new List<string> { doc + "：" + msg }, doc);
        SEARCH();
    }

    // 儲存所有有變更的列（每一列各自一個交易，某列失敗不影響其他列）
    protected void Button_SAVEALL_Click(object sender, EventArgs e)
    {
        int okCount = 0, changed = 0;
        List<string> fails = new List<string>();

        foreach (GridViewRow row in Grid1.Rows)
        {
            if (row.RowType != DataControlRowType.DataRow) continue;
            if (SIDE(row, "U") == "" && SIDE(row, "T") == "") continue;

            changed++;
            string doc, msg;
            if (SAVE_ROW(row, out doc, out msg)) okCount++;
            else fails.Add(doc + "：" + msg);
        }

        if (changed == 0)
        {
            MsgBox("沒有任何變更的列", this.Page, this);
            return;
        }
        SHOW_RESULT(okCount, fails, null);
        SEARCH();
    }

    void SHOW_RESULT(int okCount, List<string> fails, string singleDoc)
    {
        StringBuilder sb = new StringBuilder();
        if (singleDoc != null && fails.Count == 0) sb.Append(singleDoc + " 修改完成");
        else
        {
            sb.AppendFormat("成功 {0} 筆", okCount);
            if (fails.Count > 0) sb.AppendFormat("，失敗 {0} 筆：\n{1}", fails.Count, string.Join("\n", fails));
        }
        Label_RESULT.Text = Server.HtmlEncode(sb.ToString()).Replace("\n", "<br />");
        Label_RESULT.CssClass = fails.Count > 0 ? "pur-result pur-result-err" : "pur-result pur-result-ok";
        MsgBox(sb.ToString(), this.Page, this);
    }

    string SIDE(GridViewRow row, string pair)
    {
        return ((HiddenField)row.FindControl("HiddenField_SIDE_" + pair)).Value;
    }

    string TEXT(GridViewRow row, string f)
    {
        return ((TextBox)row.FindControl("TextBox_" + f)).Text;
    }

    /// <summary>
    /// 儲存一列：只送使用者改的那一邊（SIDE_U：未稅、SIDE_T：稅額；O=原幣、L=本幣），另一邊在 SQL 內依匯率換算
    /// </summary>
    bool SAVE_ROW(GridViewRow row, out string doc, out string msg)
    {
        DataKey key = Grid1.DataKeys[row.RowIndex];
        string TG001 = key["TG001"].ToString().Trim();
        string TG002 = key["TG002"].ToString().Trim();
        string TH003 = key["TH003"].ToString().Trim();
        doc = TG001 + "-" + TG002 + "-" + TH003;
        msg = "";

        string sideU = SIDE(row, "U"), sideT = SIDE(row, "T");
        string IN045 = sideU == "O" ? TEXT(row, "045") : "";
        string IN047 = sideU == "L" ? TEXT(row, "047") : "";
        string IN046 = sideT == "O" ? TEXT(row, "046") : "";
        string IN048 = sideT == "L" ? TEXT(row, "048") : "";

        if (!CLEAN_NUMBER(ref IN045, "原幣未稅金額", ref msg) || !CLEAN_NUMBER(ref IN046, "原幣稅額", ref msg)
            || !CLEAN_NUMBER(ref IN047, "本幣未稅金額", ref msg) || !CLEAN_NUMBER(ref IN048, "本幣稅額", ref msg))
            return false;
        if (IN045 == "" && IN046 == "" && IN047 == "" && IN048 == "")
        {
            msg = "沒有修改任何金額";
            return false;
        }

        string modifier = ACCOUNT ?? "";
        if (modifier.Length > 10) modifier = modifier.Substring(0, 10);   // ERP MODIFIER 欄位只有 10 碼

        // 修改 SQL：整段一個交易；先鎖定資料並檢查，不符合就 ROLLBACK + RAISERROR（訊息直接顯示給使用者）
        // 參數：@TG001 @TG002 @TH003、@IN045~@IN048（字串，空白=不改）、@USER_ID、@MODIFIER
        string cmdTxt = @"
            SET XACT_ABORT ON

            DECLARE @TG003 NVARCHAR(8),@TG007 NVARCHAR(10),@TG008 NUMERIC(20,9),@TG010 NVARCHAR(1),@TG013 NVARCHAR(1)
                   ,@TG038 NUMERIC(21,6),@TG039 NUMERIC(21,6)
                   ,@MA003 NVARCHAR(10),@MA011 NVARCHAR(6),@MA013 NVARCHAR(8),@MA014 NVARCHAR(1)
                   ,@DEC_PRICE INT,@DEC_O INT,@DEC_L INT,@DEC_UCOST INT,@DEC_COST INT,@IS_LOCAL BIT
                   ,@TH004 NVARCHAR(40),@TH009 NVARCHAR(10),@TH014 NVARCHAR(8),@TH016 NUMERIC(21,6),@TH018 NUMERIC(21,6)
                   ,@TH019 NUMERIC(21,6),@TH020 NUMERIC(21,6),@TH024 NUMERIC(21,6),@TH030 NVARCHAR(1),@TH042 NVARCHAR(20),@TH043 NVARCHAR(1)
                   ,@TH045 NUMERIC(21,6),@TH046 NUMERIC(21,6),@TH047 NUMERIC(21,6),@TH048 NUMERIC(21,6)
                   ,@N045 NUMERIC(21,6),@N046 NUMERIC(21,6),@N047 NUMERIC(21,6),@N048 NUMERIC(21,6),@N019 NUMERIC(21,6),@N018 NUMERIC(21,6)
                   ,@V045 NUMERIC(21,6),@V046 NUMERIC(21,6),@V047 NUMERIC(21,6),@V048 NUMERIC(21,6)
                   ,@OLD_LA013 NUMERIC(21,6),@NEW_LA013 NUMERIC(21,6),@LA011 NUMERIC(21,6),@DELTA NUMERIC(21,6)

            SELECT @V045 = CASE WHEN @IN045 = '' THEN NULL ELSE CONVERT(NUMERIC(21,6),@IN045) END
                  ,@V046 = CASE WHEN @IN046 = '' THEN NULL ELSE CONVERT(NUMERIC(21,6),@IN046) END
                  ,@V047 = CASE WHEN @IN047 = '' THEN NULL ELSE CONVERT(NUMERIC(21,6),@IN047) END
                  ,@V048 = CASE WHEN @IN048 = '' THEN NULL ELSE CONVERT(NUMERIC(21,6),@IN048) END

            BEGIN TRAN

            /* ---------- 單頭（鎖定） ---------- */
            SELECT @TG003=TG003,@TG007=TG007,@TG008=ISNULL(TG008,0),@TG010=TG010,@TG013=TG013
                  ,@TG038=ISNULL(TG038,0),@TG039=ISNULL(TG039,0)
            FROM [TK].dbo.PURTG WITH (UPDLOCK,HOLDLOCK)
            WHERE TG001=@TG001 AND TG002=@TG002

            IF @TG003 IS NULL BEGIN ROLLBACK TRAN; RAISERROR(N'找不到進貨單',16,1); RETURN; END
            IF @TG013 = 'V'   BEGIN ROLLBACK TRAN; RAISERROR(N'進貨單已作廢',16,1); RETURN; END

            /* ---------- 共用參數、取位 ---------- */
            SELECT TOP 1 @MA003=MA003,@MA011=MA011,@MA013=ISNULL(MA013,''),@MA014=MA014 FROM [TK].dbo.CMSMA
            SELECT @DEC_PRICE=MF003,@DEC_O=MF004 FROM [TK].dbo.CMSMF WHERE MF001=@TG007
            SELECT @DEC_L=MF004,@DEC_UCOST=MF005,@DEC_COST=MF006 FROM [TK].dbo.CMSMF WHERE MF001=@MA003
            SELECT @DEC_PRICE=ISNULL(@DEC_PRICE,4),@DEC_O=ISNULL(@DEC_O,2),@DEC_L=ISNULL(@DEC_L,0)
                  ,@DEC_UCOST=ISNULL(@DEC_UCOST,4),@DEC_COST=ISNULL(@DEC_COST,0)
                  ,@IS_LOCAL=CASE WHEN @TG007=@MA003 THEN 1 ELSE 0 END

            IF @IS_LOCAL = 0 AND @TG008 <= 0
            BEGIN ROLLBACK TRAN; RAISERROR(N'單頭匯率必須大於零，無法換算原幣/本幣',16,1); RETURN; END

            /* ---------- 單身（鎖定） ---------- */
            SELECT @TH004=TH004,@TH009=TH009,@TH014=TH014,@TH016=ISNULL(TH016,0),@TH018=ISNULL(TH018,0)
                  ,@TH019=ISNULL(TH019,0),@TH020=ISNULL(TH020,0),@TH024=ISNULL(TH024,0),@TH030=TH030
                  ,@TH042=ISNULL(TH042,''),@TH043=ISNULL(TH043,'N')
                  ,@TH045=ISNULL(TH045,0),@TH046=ISNULL(TH046,0),@TH047=ISNULL(TH047,0),@TH048=ISNULL(TH048,0)
            FROM [TK].dbo.PURTH WITH (UPDLOCK,HOLDLOCK)
            WHERE TH001=@TG001 AND TH002=@TG002 AND TH003=@TH003

            IF @TH004 IS NULL BEGIN ROLLBACK TRAN; RAISERROR(N'找不到進貨單單身',16,1); RETURN; END
            IF @TH030 = 'V'   BEGIN ROLLBACK TRAN; RAISERROR(N'單身已作廢',16,1); RETURN; END
            IF @TH043 = 'Y'   BEGIN ROLLBACK TRAN; RAISERROR(N'已產生分錄，不可修改',16,1); RETURN; END

            /* ---------- 應付憑單（未作廢） ---------- */
            IF EXISTS (SELECT 1 FROM [TK].dbo.ACPTB WITH (UPDLOCK,HOLDLOCK)
                       WHERE TB004='1' AND TB005=@TG001 AND TB006=@TG002
                         AND (TB007=@TH003 OR LTRIM(RTRIM(ISNULL(TB007,'')))='')
                         AND ISNULL(TB012,'')<>'V')
            OR EXISTS (SELECT 1 FROM [TK].dbo.PURTH TH
                       INNER JOIN [TK].dbo.ACPTB TB ON TB.TB001=TH.TH039 AND TB.TB002=TH.TH040 AND TB.TB003=TH.TH041
                       WHERE TH.TH001=@TG001 AND TH.TH002=@TG002 AND TH.TH003=@TH003 AND ISNULL(TB.TB012,'')<>'V')
            BEGIN ROLLBACK TRAN; RAISERROR(N'已有應付憑單，不可修改',16,1); RETURN; END

            /* ---------- 已確認：已關帳不可改 ---------- */
            IF @TH030 = 'Y' AND (LEFT(@TH014,6) < @MA011 OR @TH014 <= @MA013 OR LEFT(@TG003,6) < @MA011 OR @TG003 <= @MA013)
            BEGIN ROLLBACK TRAN; RAISERROR(N'已關帳（驗收日/進貨日早於庫存現行年月或帳務凍結日），不可修改',16,1); RETURN; END

            /* ---------- 原幣 ↔ 本幣 換算 ---------- */
            SELECT @N045=@TH045,@N046=@TH046,@N047=@TH047,@N048=@TH048

            IF @V045 IS NOT NULL
                SELECT @N045 = ROUND(@V045,@DEC_O)
                      ,@N047 = CASE WHEN @IS_LOCAL=1 THEN ROUND(@V045,@DEC_O) ELSE ROUND(ROUND(@V045,@DEC_O)*@TG008,@DEC_L) END
            ELSE IF @V047 IS NOT NULL
                SELECT @N047 = ROUND(@V047,@DEC_L)
                      ,@N045 = CASE WHEN @IS_LOCAL=1 THEN ROUND(@V047,@DEC_L) ELSE ROUND(ROUND(@V047,@DEC_L)/@TG008,@DEC_O) END

            IF @V046 IS NOT NULL
                SELECT @N046 = ROUND(@V046,@DEC_O)
                      ,@N048 = CASE WHEN @IS_LOCAL=1 THEN ROUND(@V046,@DEC_O) ELSE ROUND(ROUND(@V046,@DEC_O)*@TG008,@DEC_L) END
            ELSE IF @V048 IS NOT NULL
                SELECT @N048 = ROUND(@V048,@DEC_L)
                      ,@N046 = CASE WHEN @IS_LOCAL=1 THEN ROUND(@V048,@DEC_L) ELSE ROUND(ROUND(@V048,@DEC_L)/@TG008,@DEC_O) END

            IF @N045=@TH045 AND @N046=@TH046 AND @N047=@TH047 AND @N048=@TH048
            BEGIN ROLLBACK TRAN; RAISERROR(N'金額與目前資料相同，沒有修改',16,1); RETURN; END

            SELECT @N019 = CASE WHEN @TG010='1' THEN @N045+@N046 ELSE @N045 END + @TH020
            SELECT @N018 = CASE WHEN @TH016<>0 THEN ROUND(@N019/@TH016,@DEC_PRICE) ELSE @TH018 END

            /* ---------- 預付待抵 ---------- */
            IF @TG038 > (SELECT SUM(CASE WHEN TH003=@TH003 THEN @N045 ELSE ISNULL(TH045,0) END) FROM [TK].dbo.PURTH WHERE TH001=@TG001 AND TH002=@TG002 AND ISNULL(TH030,'')<>'V')
            OR @TG039 > (SELECT SUM(CASE WHEN TH003=@TH003 THEN @N046 ELSE ISNULL(TH046,0) END) FROM [TK].dbo.PURTH WHERE TH001=@TG001 AND TH002=@TG002 AND ISNULL(TH030,'')<>'V')
            BEGIN ROLLBACK TRAN; RAISERROR(N'修改後原幣貨款/稅額小於預付待抵沖抵金額，不可修改',16,1); RETURN; END

            /* ---------- 庫存成本（已確認、非標準成本、管庫存、成本倉） ---------- */
            IF @TH030 = 'Y' AND @MA014 <> '1'
                SELECT @OLD_LA013=LA.LA013,@LA011=LA.LA011
                FROM [TK].dbo.INVLA LA WITH (UPDLOCK,HOLDLOCK)
                INNER JOIN [TK].dbo.INVMB MB ON MB.MB001=@TH004 AND MB.MB019='Y'
                INNER JOIN [TK].dbo.CMSMC MC ON MC.MC001=@TH009 AND MC.MC004='1'
                WHERE LA.LA006=@TG001 AND LA.LA007=@TG002 AND LA.LA008=@TH003 AND LA.LA005=1

            IF @OLD_LA013 IS NOT NULL
                SELECT @NEW_LA013 = ROUND(@N047+@TH024,@DEC_COST)

            /* ---------- 修改紀錄 ---------- */
            IF OBJECT_ID('[TK].dbo.Z_TK_PUR_ADJUST_PURTH','U') IS NULL
            CREATE TABLE [TK].dbo.Z_TK_PUR_ADJUST_PURTH (
                LOG_ID INT IDENTITY(1,1) PRIMARY KEY, LOG_TIME DATETIME NOT NULL DEFAULT GETDATE(),
                USER_ID NVARCHAR(50) NOT NULL, TH001 NVARCHAR(4) NOT NULL, TH002 NVARCHAR(11) NOT NULL, TH003 NVARCHAR(4) NOT NULL,
                OLD_TH018 NUMERIC(15,6), NEW_TH018 NUMERIC(15,6), OLD_TH019 NUMERIC(21,6), NEW_TH019 NUMERIC(21,6),
                OLD_TH045 NUMERIC(21,6), NEW_TH045 NUMERIC(21,6), OLD_TH046 NUMERIC(21,6), NEW_TH046 NUMERIC(21,6),
                OLD_TH047 NUMERIC(21,6), NEW_TH047 NUMERIC(21,6), OLD_TH048 NUMERIC(21,6), NEW_TH048 NUMERIC(21,6),
                OLD_LA013 NUMERIC(21,6), NEW_LA013 NUMERIC(21,6))

            INSERT INTO [TK].dbo.Z_TK_PUR_ADJUST_PURTH
                (USER_ID,TH001,TH002,TH003
                ,OLD_TH018,NEW_TH018,OLD_TH019,NEW_TH019
                ,OLD_TH045,NEW_TH045,OLD_TH046,NEW_TH046
                ,OLD_TH047,NEW_TH047,OLD_TH048,NEW_TH048
                ,OLD_LA013,NEW_LA013)
            VALUES
                (@USER_ID,@TG001,@TG002,@TH003
                ,@TH018,@N018,@TH019,@N019
                ,@TH045,@N045,@TH046,@N046
                ,@TH047,@N047,@TH048,@N048
                ,@OLD_LA013,@NEW_LA013)

            /* ---------- PURTH ---------- */
            UPDATE [TK].dbo.PURTH
            SET  TH018=@N018, TH019=@N019
                ,TH045=@N045, TH046=@N046, TH047=@N047, TH048=@N048
                ,TH031=CASE WHEN @TH030='Y' AND @N019=0 THEN 'Y'
                            WHEN @TH030='Y' AND @TH019=0 AND TH031='Y' THEN 'N'
                            ELSE TH031 END
                ,MODIFIER=@MODIFIER
                ,FLAG=(CONVERT(INT,FLAG)+1)%1000
            WHERE TH001=@TG001 AND TH002=@TG002 AND TH003=@TH003

            /* ---------- PURTG：用單身重新加總 ---------- */
            UPDATE [TK].dbo.PURTG
            SET  TG017=S.S019, TG019=S.S046, TG028=S.S045, TG031=S.S047, TG032=S.S048
                ,MODIFIER=@MODIFIER
                ,FLAG=(CONVERT(INT,FLAG)+1)%1000
            FROM [TK].dbo.PURTG
            CROSS APPLY (
                SELECT ISNULL(SUM(TH019),0) AS S019,ISNULL(SUM(TH045),0) AS S045,ISNULL(SUM(TH046),0) AS S046
                      ,ISNULL(SUM(TH047),0) AS S047,ISNULL(SUM(TH048),0) AS S048
                FROM [TK].dbo.PURTH
                WHERE TH001=@TG001 AND TH002=@TG002 AND ISNULL(TH030,'')<>'V'
            ) S
            WHERE TG001=@TG001 AND TG002=@TG002

            /* ---------- INVLA、INVMB、INVMC ---------- */
            IF @OLD_LA013 IS NOT NULL AND @NEW_LA013 <> @OLD_LA013
            BEGIN
                SELECT @DELTA = @NEW_LA013 - @OLD_LA013

                UPDATE [TK].dbo.INVLA
                SET  LA013=@NEW_LA013, LA017=@NEW_LA013, LA018=0, LA019=0, LA020=0
                    ,LA012=CASE WHEN @LA011<>0 THEN ROUND(@NEW_LA013/@LA011,@DEC_UCOST) ELSE 0 END
                    ,MODIFIER=@MODIFIER
                    ,FLAG=(CONVERT(INT,FLAG)+1)%1000
                WHERE LA006=@TG001 AND LA007=@TG002 AND LA008=@TH003 AND LA005=1

                UPDATE [TK].dbo.INVMB
                SET  MB065=MB065+@DELTA, MODIFIER=@MODIFIER, FLAG=(CONVERT(INT,FLAG)+1)%1000
                WHERE MB001=@TH004

                UPDATE [TK].dbo.INVMC
                SET  MC008=MC008+@DELTA, MODIFIER=@MODIFIER, FLAG=(CONVERT(INT,FLAG)+1)%1000
                WHERE MC001=@TH004 AND MC002=@TH009
            END

            /* ---------- 專案：INVLD、PCSLA ---------- */
            IF @TH030 = 'Y' AND @TH042 <> '' AND @N047 <> @TH047
                UPDATE [TK].dbo.INVLD
                SET  LD012=@N047
                    ,LD011=CASE WHEN LD010<>0 THEN ROUND(@N047/LD010,@DEC_UCOST) ELSE 0 END
                    ,MODIFIER=@MODIFIER
                    ,FLAG=(CONVERT(INT,FLAG)+1)%1000
                WHERE LD001=@TH042 AND LD002=@TH004 AND LD004=1
                  AND LD005=@TG001 AND LD006=@TG002 AND LD007=@TH003

            IF @TH030 = 'Y' AND @TH042 <> '' AND OBJECT_ID('[TK].dbo.PCSLA','U') IS NOT NULL
                UPDATE [TK].dbo.PCSLA
                SET  LA009=@N047, LA010=@N048, LA014=ROUND(@N018*@TG008,@DEC_PRICE)
                    ,MODIFIER=@MODIFIER
                    ,FLAG=(CONVERT(INT,FLAG)+1)%1000
                WHERE LA001=@TG001 AND LA002=@TG002 AND LA003=@TH003

            COMMIT TRAN";

        try
        {
            DatabaseHelper m_db = new DatabaseHelper(ConnStr);
            m_db.AddParameter("@TG001", TG001);
            m_db.AddParameter("@TG002", TG002);
            m_db.AddParameter("@TH003", TH003);
            m_db.AddParameter("@IN045", IN045);
            m_db.AddParameter("@IN046", IN046);
            m_db.AddParameter("@IN047", IN047);
            m_db.AddParameter("@IN048", IN048);
            m_db.AddParameter("@USER_ID", ACCOUNT ?? "");
            m_db.AddParameter("@MODIFIER", modifier);
            m_db.ExecuteNonQuery(cmdTxt);
            return true;
        }
        catch (Exception ex)
        {
            msg = SQL_MESSAGE(ex);
            return false;
        }
    }

    // 空白 = 不改；有值必須是 >= 0 的數字（去掉千分位逗號）
    static bool CLEAN_NUMBER(ref string s, string name, ref string err)
    {
        s = (s ?? "").Trim().Replace(",", "");
        if (s == "") return true;
        decimal d;
        if (!decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out d) || d < 0)
        {
            err = name + " 必須是大於等於 0 的數字";
            return false;
        }
        s = d.ToString(CultureInfo.InvariantCulture);
        return true;
    }

    // 取出 RAISERROR 的訊息（DatabaseHelper 可能把 SqlException 包在 InnerException）
    static string SQL_MESSAGE(Exception ex)
    {
        for (Exception e = ex; e != null; e = e.InnerException)
            if (e is SqlException) return e.Message;
        return ex.Message;
    }

    #endregion

    #region 修改紀錄

    void SEARCH_LOG()
    {
        // 修改紀錄 SQL
        string cmdTxt = @"
            IF OBJECT_ID('[TK].dbo.Z_TK_PUR_ADJUST_PURTH','U') IS NULL
                SELECT TOP 0 1 AS '編號'
            ELSE
                SELECT TOP 500
                     LOG_ID AS '編號'
                    ,CONVERT(NVARCHAR(19),LOG_TIME,120) AS '時間'
                    ,USER_ID AS '人員'
                    ,TH001 + '-' + TH002 + '-' + TH003 AS '單據'
                    ,OLD_TH045 AS '原 原幣未稅', NEW_TH045 AS '新 原幣未稅'
                    ,OLD_TH046 AS '原 原幣稅額', NEW_TH046 AS '新 原幣稅額'
                    ,OLD_TH047 AS '原 本幣未稅', NEW_TH047 AS '新 本幣未稅'
                    ,OLD_TH048 AS '原 本幣稅額', NEW_TH048 AS '新 本幣稅額'
                    ,OLD_TH019 AS '原 進貨金額', NEW_TH019 AS '新 進貨金額'
                    ,OLD_LA013 AS '原 庫存成本', NEW_LA013 AS '新 庫存成本'
                FROM [TK].dbo.Z_TK_PUR_ADJUST_PURTH
                WHERE (@DOC = '' OR TH002 LIKE '%' + @DOC + '%')
                ORDER BY LOG_ID DESC";

        DatabaseHelper m_db = new DatabaseHelper(ConnStr);
        m_db.AddParameter("@DOC", TextBox_LOGDOC.Text.Trim());

        DataTable dt = new DataTable();
        dt.Load(m_db.ExecuteReader(cmdTxt));

        // 記下哪些欄是金額（「原 」「新 」開頭），綁定時格式化
        logMoneyCols = new Dictionary<int, bool>();
        for (int i = 0; i < dt.Columns.Count; i++)
        {
            string name = dt.Columns[i].ColumnName;
            if (name.StartsWith("原 ") || name.StartsWith("新 ")) logMoneyCols[i] = name.StartsWith("新 ");
        }

        Grid2.DataSource = dt;
        Grid2.DataBind();
    }

    Dictionary<int, bool> logMoneyCols = new Dictionary<int, bool>();   // 欄位索引 → 是否為新值

    protected void Grid2_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        // 金額欄靠右、加千分位，新值底色標示
        if (e.Row.RowType != DataControlRowType.DataRow) return;
        foreach (KeyValuePair<int, bool> col in logMoneyCols)
        {
            if (col.Key >= e.Row.Cells.Count) continue;
            TableCell cell = e.Row.Cells[col.Key];
            decimal d;
            if (decimal.TryParse(Server.HtmlDecode(cell.Text).Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out d))
                cell.Text = d.ToString("#,0.######", CultureInfo.InvariantCulture);
            cell.HorizontalAlign = HorizontalAlign.Right;
            if (col.Value) cell.CssClass = "log-new";
        }
    }
    #endregion

    public void MsgBox(String ex, Page pg, Object obj)
    {
        string script = "alert('" + ex.Replace("\\", "\\\\").Replace("\r\n", "\\n").Replace("\n", "\\n").Replace("'", "") + "');";
        ScriptManager.RegisterStartupScript(pg, obj.GetType(), "AlertScript", script, true);
    }

    #region BUTTON
    protected void Button1_Click(object sender, EventArgs e)
    {
        Label_RESULT.Text = "";
        SEARCH();
    }

    protected void Button_LOG_Click(object sender, EventArgs e)
    {
        SEARCH_LOG();
    }
    #endregion
}
