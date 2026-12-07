<%@ Page Title="" Language="C#" MasterPageFile="~/Master/DefaultMasterPage.master" AutoEventWireup="true" CodeFile="TK_PUR_ADJUST_PURTH.aspx.cs" Inherits="CDS_WebPage_PUR_TK_PUR_ADJUST_PURTH" %>

<%@ Register Assembly="Ede.Uof.Utility.Component.Grid" Namespace="Ede.Uof.Utility.Component" TagPrefix="Fast" %>

<asp:Content ID="Content1" ContentPlaceHolderID="ContentPlaceHolder1" runat="Server">

    <style>
        /* ===== 表格（沿用 TK_COP_ADJUST_COPTH） ===== */
        .fast-grid th {
            background-color: dodgerblue;
            color: white;
            font-weight: bold;
            border: 2px solid white;
            padding: 5px;
            text-align: center;
        }

        .fast-grid td {
            border: 1px solid #c9d3df;
            padding: 5px 6px;
            vertical-align: middle;
            font-size: 14px;
        }

        /* ===== 按鈕 ===== */
        .grid-btn {
            font-family: "Microsoft JhengHei", sans-serif;
            font-weight: 600;
            font-size: 14px;
            padding: 6px 12px;
            border-radius: 6px;
            border: none;
            cursor: pointer;
            transition: all 0.2s ease;
            width: 100%;
            box-shadow: 0 2px 4px rgba(0,0,0,0.1);
        }

            .grid-btn:hover {
                transform: translateY(-1px);
                filter: brightness(1.1);
            }

        .btn-save { background: #f39c12; color: white !important; }
        .btn-save:hover { background: #e67e22; }

        .btn-search {
            font-family: "Microsoft JhengHei", sans-serif;
            font-weight: 600;
            font-size: 15px;
            letter-spacing: 2px;
            color: #ffffff !important;
            background-color: #4a90e2;
            padding: 5px 22px;
            border: 1px solid #345577;
            border-radius: 4px;
            cursor: pointer;
            box-shadow: 0 2px 4px rgba(0, 0, 0, 0.1);
            transition: all 0.2s ease;
        }

            .btn-search:hover { background-color: #5180b3; }

        .btn-saveall {
            font-family: "Microsoft JhengHei", sans-serif;
            font-weight: 600;
            font-size: 15px;
            color: #ffffff !important;
            background-color: #2ecc71;
            padding: 5px 22px;
            border: none;
            border-radius: 4px;
            cursor: pointer;
            box-shadow: 0 2px 4px rgba(0, 0, 0, 0.1);
        }

            .btn-saveall:hover { background-color: #27ae60; }
            .btn-saveall[disabled] { background-color: #b0b8c0; cursor: not-allowed; }

        /* ===== 查詢列 ===== */
        .search-bar {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 8px 16px;
            padding: 10px 12px;
            background: #f5f9ff;
            border: 1px solid #d6e4f5;
            border-radius: 6px;
            font-family: "Microsoft JhengHei", sans-serif;
            font-size: 14px;
        }

            .search-bar input[type=text], .search-bar input[type=date] {
                padding: 3px 6px;
                border: 1px solid #b8c7d9;
                border-radius: 4px;
            }

        .status-bar {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 8px 16px;
            margin: 8px 0;
            font-family: "Microsoft JhengHei", sans-serif;
            font-size: 14px;
        }

        .hint { color: #6b7785; font-size: 13px; }
        .dirty-count { color: #d35400; font-weight: bold; }

        .pur-result { display: block; padding: 6px 10px; border-radius: 4px; margin: 6px 0; }
        .pur-result-ok { background: #e6f4ea; color: #1e7e34; }
        .pur-result-err { background: #fde2e2; color: #a12622; }

        /* ===== 列狀態 ===== */
        tr.pur-locked td { background: #eeeeee; color: #888888; }
        tr.pur-dirty td { background: #fff4e0; }

        .doc-no { font-weight: bold; }
        .sub { color: #6b7785; font-size: 12px; }

        /* 金額輸入：原幣 / 本幣 上下兩格 */
        .money-pair { display: grid; grid-template-columns: auto 1fr; gap: 2px 4px; align-items: center; }
        .money-pair .tag { font-size: 12px; color: #6b7785; }
        .money {
            width: 110px;
            text-align: right;
            font-size: 14px;
            padding: 2px 4px;
            border: 1px solid #b8c7d9;
            border-radius: 3px;
        }

            .money.auto { background: #fffbe6; }          /* 依匯率自動換算 */
            .money.changed { border-color: #e67e22; font-weight: bold; }
            .money[disabled] { background: #eeeeee; border-color: #dddddd; }

        .old { font-size: 12px; color: #8a96a3; text-align: right; }
        .new019 { display: block; color: #d35400; font-weight: bold; }
        .lock-reason { color: #a12622; font-size: 13px; }
        .reset-link { display: block; margin-top: 4px; font-size: 12px; text-align: center; }

        .log-new { background: #fffbe6; }
    </style>

    <script type="text/javascript">
        // ---------- 共用 ----------
        var PUR_PAIR = {            // 欄位 → [另一幣欄位, 哪一對(U未稅/T稅額), 改的是哪邊(O原幣/L本幣)]
            '045': ['047', 'U', 'O'], '047': ['045', 'U', 'L'],
            '046': ['048', 'T', 'O'], '048': ['046', 'T', 'L']
        };
        var PUR_NAME = { '045': '原幣未稅', '046': '原幣稅額', '047': '本幣未稅', '048': '本幣稅額' };

        function purRound(v, d) {   // 四捨五入（遠離零），與 SQL Server ROUND 相同
            var f = Math.pow(10, d);
            var r = Math.round(Math.abs(v) * f + 1e-9) / f;
            return (v < 0 ? -r : r).toFixed(d);
        }
        function purNum(s) {
            var v = parseFloat(String(s).replace(/,/g, ''));
            return isNaN(v) ? null : v;
        }
        function purFmt(v, d) {
            return Number(v).toLocaleString('en-US', { minimumFractionDigits: d, maximumFractionDigits: d });
        }
        function purBox(tr, f) { return tr.querySelector('input[data-f="' + f + '"]'); }
        function purSide(tr, p) { return tr.querySelector('input[id$="HiddenField_SIDE_' + p + '"]'); }

        // ---------- 輸入：另一幣依匯率換算 ----------
        function purInput(el) {
            var tr = el.closest('tr');
            var p = PUR_PAIR[el.getAttribute('data-f')];
            var dst = purBox(tr, p[0]);
            var rate = parseFloat(tr.getAttribute('data-rate')) || 0;
            var local = tr.getAttribute('data-local') === '1';
            var decDst = parseInt(tr.getAttribute(p[2] === 'O' ? 'data-decl' : 'data-deco'), 10) || 0;

            purSide(tr, p[1]).value = p[2];
            el.classList.remove('auto');
            dst.classList.add('auto');

            var v = purNum(el.value);
            if (v === null) dst.value = '';
            else if (local) dst.value = purRound(v, decDst);
            else if (p[2] === 'O') dst.value = purRound(v * rate, decDst);
            else dst.value = rate > 0 ? purRound(v / rate, decDst) : '';

            purRefresh(tr);
        }

        // 列狀態：有沒有改、新的原幣進貨金額
        function purRefresh(tr) {
            var dirty = false;
            ['045', '046', '047', '048'].forEach(function (f) {
                var b = purBox(tr, f);
                var changed = purNum(b.value) !== purNum(b.getAttribute('data-old'));
                b.classList.toggle('changed', changed);
                if (changed) dirty = true;
            });
            tr.classList.toggle('pur-dirty', dirty);

            var decO = parseInt(tr.getAttribute('data-deco'), 10) || 0;
            var n045 = purNum(purBox(tr, '045').value) || 0;
            var n046 = purNum(purBox(tr, '046').value) || 0;
            var th020 = parseFloat(tr.getAttribute('data-th020')) || 0;
            var n019 = (tr.getAttribute('data-tax') === '1' ? n045 + n046 : n045) + th020;
            tr.querySelector('.new019').textContent = dirty ? '→ ' + purFmt(n019, decO) : '';

            purCount();
        }

        // 還原這一列
        function purReset(a) {
            var tr = a.closest('tr');
            ['045', '046', '047', '048'].forEach(function (f) {
                var b = purBox(tr, f);
                b.value = b.getAttribute('data-old');
                b.classList.remove('auto');
            });
            purSide(tr, 'U').value = '';
            purSide(tr, 'T').value = '';
            purRefresh(tr);
            return false;
        }

        // 單列確認：列出改前改後
        function purConfirm(btn) {
            var tr = btn.closest('tr');
            if (!tr.classList.contains('pur-dirty')) { alert('這一列沒有修改'); return false; }
            var lines = [];
            ['045', '047', '046', '048'].forEach(function (f) {
                var b = purBox(tr, f);
                if (purNum(b.value) !== purNum(b.getAttribute('data-old')))
                    lines.push(PUR_NAME[f] + '：' + b.getAttribute('data-old') + ' → ' + b.value);
            });
            return confirm('修改 ' + tr.getAttribute('data-doc') + '\n\n' + lines.join('\n') +
                '\n\n會同步更新 進貨金額、單頭合計、庫存成本，確定？');
        }

        // 已修改筆數、全部儲存
        function purCount() {
            var n = document.querySelectorAll('tr.pur-dirty').length;
            var lab = document.getElementById('purDirtyCount');
            if (lab) lab.textContent = n > 0 ? '已修改 ' + n + ' 筆，尚未儲存' : '';
            var btn = document.getElementById('Button_SAVEALL');
            if (btn) btn.disabled = n === 0;
        }
        function purConfirmAll() {
            var n = document.querySelectorAll('tr.pur-dirty').length;
            if (n === 0) { alert('沒有任何修改'); return false; }
            return confirm('儲存 ' + n + ' 筆修改？\n每一筆各自檢查，有問題的那筆不會寫入。');
        }

        // 金額欄按 Enter 不送出表單（避免觸發查詢、丟失輸入）
        function purKey(e) {
            if (e.keyCode === 13) { e.target.blur(); return false; }
            return true;
        }

        // 離開頁面前提醒尚未儲存
        window.addEventListener('beforeunload', function (e) {
            if (document.querySelectorAll('tr.pur-dirty').length > 0) { e.preventDefault(); e.returnValue = ''; }
        });

        // 頁面載入、以及每次 UpdatePanel 重新整理後，重算按鈕狀態
        document.addEventListener('DOMContentLoaded', function () {
            purCount();
            if (window.Sys && Sys.Application) Sys.Application.add_load(purCount);
        });
    </script>

    <asp:UpdatePanel ID="UpdatePanel1" runat="server">
        <ContentTemplate>
            <telerik:RadTabStrip ID="RadTabStrip2" runat="server" MultiPageID="RadMultiPage" SelectedIndex="0">
                <Tabs>
                    <telerik:RadTab Text="進貨單金額調整">
                    </telerik:RadTab>
                    <telerik:RadTab Text="修改紀錄">
                    </telerik:RadTab>
                </Tabs>
            </telerik:RadTabStrip>
            <telerik:RadMultiPage ID="RadMultiPage" runat="server" SelectedIndex="0">
                <telerik:RadPageView ID="RadPageView1" runat="server" Selected="true">
                    <div id="tabs-1" style="padding-top: 8px;">

                        <%-- ===== 查詢條件（按 Enter 即查詢） ===== --%>
                        <asp:Panel ID="Panel_SEARCH" runat="server" CssClass="search-bar" DefaultButton="Button1">
                            <span>單別 <asp:TextBox ID="TextBox_TG001" runat="server" Width="55px"></asp:TextBox></span>
                            <span>單號 <asp:TextBox ID="TextBox_TG002" runat="server" Width="120px" placeholder="可輸入部分"></asp:TextBox></span>
                            <span>進貨日期
                                <asp:TextBox ID="TextBox_SDATE" runat="server" TextMode="Date"></asp:TextBox>
                                ～
                                <asp:TextBox ID="TextBox_EDATE" runat="server" TextMode="Date"></asp:TextBox>
                            </span>
                            <span>廠商 <asp:TextBox ID="TextBox_VENDOR" runat="server" Width="110px" placeholder="代號或名稱"></asp:TextBox></span>
                            <asp:CheckBox ID="CheckBox_ONLYOPEN" runat="server" Text="只顯示可修改" />
                            <asp:Button ID="Button1" runat="server" Text="查詢" OnClick="Button1_Click" CssClass="btn-search" />
                        </asp:Panel>

                        <%-- ===== 狀態列 ===== --%>
                        <div class="status-bar">
                            <asp:Label ID="Label_COUNT" runat="server" CssClass="hint"></asp:Label>
                            <span id="purDirtyCount" class="dirty-count"></span>
                            <asp:Button ID="Button_SAVEALL" runat="server" ClientIDMode="Static" Text="儲存所有修改"
                                OnClick="Button_SAVEALL_Click" OnClientClick="return purConfirmAll();"
                                CssClass="btn-saveall" Visible="false" />
                            <span class="hint">在「原幣」或「本幣」輸入，另一邊依匯率自動換算（黃底）；已有應付憑單的列不能改。</span>
                        </div>
                        <asp:Label ID="Label_RESULT" runat="server" EnableViewState="false"></asp:Label>

                        <%-- ===== 明細 ===== --%>
                        <div style="overflow-x: auto; width: 100%">
                            <Fast:Grid ID="Grid1" runat="server" CssClass="fast-grid"
                                DataKeyNames="TG001,TG002,TH003"
                                OnRowUpdating="Grid1_RowUpdating" OnRowDataBound="Grid1_RowDataBound" OnRowCommand="Grid1_RowCommand"
                                OnBeforeExport="OnBeforeExport1" OnPageIndexChanging="grid_PageIndexChanging1"
                                AllowPaging="true" PageSize="1000" AllowSorting="False" AutoGenerateColumns="False"
                                AutoGenerateCheckBoxColumn="False" CustomDropDownListPage="False" DataKeyOnClientWithCheckBox="False"
                                DefaultSortDirection="Ascending" EmptyDataText="查無資料" EnhancePager="True" KeepSelectedRows="False"
                                SelectedRowColor="" UnSelectedRowColor="" meta:resourcekey="Grid1Resource1">
                                <EnhancePagerSettings FirstImageUrl="" FirstAltImageUrl="" PreviousImageUrl="" NextImageUrl="" LastImageUrl="" LastAltImage="" PageNumberCssClass="" PageNumberCurrentCssClass="" PageInfoCssClass="" PageRedirectCssClass="" NextIAltImageUrl="" PreviousAltImageUrl="" ShowHeaderPager="True"></EnhancePagerSettings>
                                <ExportExcelSettings AllowExportToExcel="true" ExportType="GridContent"></ExportExcelSettings>
                                <Columns>
                                    <asp:TemplateField HeaderText="進貨單" ItemStyle-Width="9%" ItemStyle-Wrap="false">
                                        <ItemTemplate>
                                            <span class="doc-no"><%# Eval("TG001") %>-<%# Eval("TG002") %></span><br />
                                            <span class="sub">序號 <%# Eval("TH003") %>　<%# Eval("TG003") %></span>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="廠商" ItemStyle-Width="9%">
                                        <ItemTemplate>
                                            <%# Server.HtmlEncode(Eval("VENDOR").ToString()) %>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="品號 / 品名" ItemStyle-Width="16%">
                                        <ItemTemplate>
                                            <%# Server.HtmlEncode(Eval("TH004").ToString()) %><br />
                                            <span class="sub"><%# Server.HtmlEncode(Eval("TH005").ToString()) %></span>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="幣別 / 匯率" ItemStyle-Width="7%" ItemStyle-Wrap="false">
                                        <ItemTemplate>
                                            <%# Eval("TG007") %>　<%# Eval("TG008", "{0:0.####}") %><br />
                                            <span class="sub"><%# Eval("TAXNAME") %></span>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="未稅金額" ItemStyle-Width="13%">
                                        <ItemTemplate>
                                            <div class="money-pair">
                                                <span class="tag">原</span>
                                                <asp:TextBox ID="TextBox_045" runat="server" CssClass="money" onkeydown="return purKey(event)"></asp:TextBox>
                                                <span></span><asp:Label ID="Label_OLD_045" runat="server" CssClass="old"></asp:Label>
                                                <span class="tag">本</span>
                                                <asp:TextBox ID="TextBox_047" runat="server" CssClass="money" onkeydown="return purKey(event)"></asp:TextBox>
                                                <span></span><asp:Label ID="Label_OLD_047" runat="server" CssClass="old"></asp:Label>
                                            </div>
                                            <asp:HiddenField ID="HiddenField_SIDE_U" runat="server" />
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="稅額" ItemStyle-Width="13%">
                                        <ItemTemplate>
                                            <div class="money-pair">
                                                <span class="tag">原</span>
                                                <asp:TextBox ID="TextBox_046" runat="server" CssClass="money" onkeydown="return purKey(event)"></asp:TextBox>
                                                <span></span><asp:Label ID="Label_OLD_046" runat="server" CssClass="old"></asp:Label>
                                                <span class="tag">本</span>
                                                <asp:TextBox ID="TextBox_048" runat="server" CssClass="money" onkeydown="return purKey(event)"></asp:TextBox>
                                                <span></span><asp:Label ID="Label_OLD_048" runat="server" CssClass="old"></asp:Label>
                                            </div>
                                            <asp:HiddenField ID="HiddenField_SIDE_T" runat="server" />
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="原幣進貨金額" ItemStyle-Width="9%" ItemStyle-HorizontalAlign="Right">
                                        <ItemTemplate>
                                            <%# Eval("TH019", "{0:#,0.##}") %>
                                            <span class="new019"></span>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="操作" ItemStyle-Width="8%" ItemStyle-HorizontalAlign="Center">
                                        <ItemTemplate>
                                            <asp:Button ID="Button_SAVE" runat="server" Text="修改"
                                                CommandName="SAVE"
                                                CommandArgument='<%# ((GridViewRow)Container).RowIndex %>'
                                                OnClientClick="return purConfirm(this);"
                                                CssClass="grid-btn btn-save" />
                                            <asp:HyperLink ID="Link_RESET" runat="server" NavigateUrl="#" CssClass="reset-link"
                                                onclick="return purReset(this);">還原</asp:HyperLink>
                                            <asp:Label ID="Label_LOCK" runat="server" CssClass="lock-reason" Visible="false"></asp:Label>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                            </Fast:Grid>
                        </div>
                    </div>
                </telerik:RadPageView>

                <telerik:RadPageView ID="RadPageView99" runat="server">
                    <div id="tabs-99" style="padding-top: 8px;">
                        <asp:Panel ID="Panel_LOG" runat="server" CssClass="search-bar" DefaultButton="Button_LOG">
                            <span>單號 <asp:TextBox ID="TextBox_LOGDOC" runat="server" Width="140px" placeholder="空白 = 全部"></asp:TextBox></span>
                            <asp:Button ID="Button_LOG" runat="server" Text="查詢修改紀錄" OnClick="Button_LOG_Click" CssClass="btn-search" />
                            <span class="hint">最近 500 筆，黃底為修改後的值</span>
                        </asp:Panel>
                        <div style="overflow-x: auto; width: 100%; margin-top: 8px;">
                            <asp:GridView ID="Grid2" runat="server" CssClass="fast-grid" AutoGenerateColumns="true"
                                OnRowDataBound="Grid2_RowDataBound" EmptyDataText="尚無紀錄"></asp:GridView>
                        </div>
                    </div>
                </telerik:RadPageView>
            </telerik:RadMultiPage>
        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
