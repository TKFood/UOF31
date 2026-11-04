<%@ Page Title="" Language="C#" MasterPageFile="~/Master/DefaultMasterPage.master" AutoEventWireup="true" CodeFile="MOC_CALENDAR.aspx.cs" Inherits="CDS_WebPage_COWORK_MOC_CALENDAR" %>

<%@ Register Assembly="Ede.Uof.Utility.Component.Grid" Namespace="Ede.Uof.Utility.Component" TagPrefix="Fast" %>
<asp:Content ID="Content1" ContentPlaceHolderID="ContentPlaceHolder1" runat="Server">
    <style>
        .moc-cal { width: 100%; border-collapse: collapse; table-layout: fixed; }
        .moc-cal th { background: #4a6fa5; color: #fff; padding: 6px; text-align: center; border: 1px solid #c8d3e3; }
        .moc-cal td { border: 1px solid #c8d3e3; vertical-align: top; height: 110px; padding: 2px 4px; background: #fff; }
        .moc-cal td.other { background: #f3f3f3; }
        .moc-cal td.today { background: #fff8dc; }
        .moc-cal td.weekend .daynum { color: #c0392b; }
        .moc-cal .daynum { font-weight: bold; font-size: 14px; margin-bottom: 2px; }
        .moc-cal .daycnt { float: right; font-size: 11px; color: #888; font-weight: normal; }
        .moc-cal .item { font-size: 12px; line-height: 1.35; margin: 1px 0; padding: 1px 3px; border-radius: 3px; word-break: break-all; }
        .moc-cal .item.moc { background: #e3f0ff; border-left: 4px solid #2b6cb0; }
        .moc-cal .item.pre { background: #fff1e0; border: 1px dashed #dd6b20; border-left: 4px dashed #dd6b20; }
        .tag { display: inline-block; padding: 0 4px; margin-right: 3px; border-radius: 3px; color: #fff; font-size: 11px; font-weight: bold; line-height: 16px; }
        .tag.moc { background: #2b6cb0; }
        .tag.pre { background: #dd6b20; }
        .moc-cal .item .line { color: #555; }
        .moc-cal .item .qty { color: #000; font-weight: bold; }
        .moc-legend span { display: inline-block; padding: 2px 8px; margin-right: 8px; border-radius: 3px; font-size: 12px; }
        .moc-legend .box.moc { background: #e3f0ff; border-left: 4px solid #2b6cb0; }
        .moc-legend .box.pre { background: #fff1e0; border: 1px dashed #dd6b20; border-left: 4px dashed #dd6b20; }
        .moc-title { font-size: 18px; font-weight: bold; margin: 0 12px; vertical-align: middle; }
    </style>

    <telerik:RadTabStrip ID="RadTabStrip1" runat="server" MultiPageID="RadMultiPage" SelectedIndex="0">
        <Tabs>
            <telerik:RadTab Text="行事歷"></telerik:RadTab>
            <telerik:RadTab Text="明細"></telerik:RadTab>
        </Tabs>
    </telerik:RadTabStrip>

    <table class="PopTable">
        <tr>
            <td class="PopTableLeftTD"></td>
            <td>
                <asp:Button ID="btnPrev" runat="server" Text=" ◀ 上月 " OnClick="btnPrev_Click" />
                <asp:Label ID="lblTitle" runat="server" CssClass="moc-title"></asp:Label>
                <asp:Button ID="btnNext" runat="server" Text=" 下月 ▶ " OnClick="btnNext_Click" />
                &nbsp;&nbsp;
                <asp:Label ID="Label1" runat="server" Text="年月(yyyyMM): "></asp:Label>
                <asp:TextBox ID="TextBox1" runat="server" Width="80px" MaxLength="6"></asp:TextBox>
                <asp:Label ID="Label2" runat="server" Text="生產線: "></asp:Label>
                <asp:DropDownList ID="DropDownList1" runat="server"></asp:DropDownList>
                <asp:Button ID="Button1" runat="server" Text=" 查詢 " OnClick="Button1_Click" />
                <asp:Button ID="btnThisMonth" runat="server" Text=" 本月 " OnClick="btnThisMonth_Click" />
            </td>
        </tr>
        <tr>
            <td class="PopTableLeftTD"></td>
            <td class="moc-legend">
                <span class="box moc"><span class="tag moc">製</span>製令</span><span class="box pre"><span class="tag pre">預</span>預排</span>
                <asp:Label ID="lblSummary" runat="server"></asp:Label>
            </td>
        </tr>
    </table>

    <telerik:RadMultiPage ID="RadMultiPage" runat="server" SelectedIndex="0">
        <telerik:RadPageView ID="RadPageView1" runat="server" Selected="true">
            <div style="overflow-x: auto; width: 100%">
                <asp:Literal ID="litCalendar" runat="server"></asp:Literal>
            </div>
        </telerik:RadPageView>
        <telerik:RadPageView ID="RadPageView2" runat="server">
            <div style="overflow-x: auto; width: 100%">
                <Fast:Grid ID="Grid1" runat="server" OnBeforeExport="OnBeforeExport1" AllowPaging="true" AutoGenerateCheckBoxColumn="False" AllowSorting="True" AutoGenerateColumns="False" CustomDropDownListPage="False" DataKeyOnClientWithCheckBox="False" DefaultSortDirection="Ascending" EmptyDataText="No data found" EnhancePager="True" KeepSelectedRows="False" PageSize="1000" SelectedRowColor="" UnSelectedRowColor="" OnPageIndexChanging="grid_PageIndexChanging1">
                    <EnhancePagerSettings FirstImageUrl="" FirstAltImageUrl="" PreviousImageUrl="" NextImageUrl="" LastImageUrl="" LastAltImage="" PageNumberCssClass="" PageNumberCurrentCssClass="" PageInfoCssClass="" PageRedirectCssClass="" NextIAltImageUrl="" PreviousAltImageUrl="" ShowHeaderPager="True"></EnhancePagerSettings>
                    <ExportExcelSettings AllowExportToExcel="true" ExportType="GridContent"></ExportExcelSettings>
                    <Columns>
                        <asp:TemplateField HeaderText="類別" HeaderStyle-HorizontalAlign="Center">
                            <ItemTemplate><%# Convert.ToString(Eval("生產線")) == "預排" ? "<span class='tag pre'>預</span>預排" : "<span class='tag moc'>製</span>製令" %></ItemTemplate>
                            <ItemStyle HorizontalAlign="Center" Width="70px"></ItemStyle>
                        </asp:TemplateField>
                        <asp:BoundField HeaderText="預計開工" DataField="預計開工" HeaderStyle-HorizontalAlign="Center"><ItemStyle HorizontalAlign="Center" Width="100px"></ItemStyle></asp:BoundField>
                        <asp:BoundField HeaderText="生產線" DataField="生產線" HeaderStyle-HorizontalAlign="Center"><ItemStyle HorizontalAlign="Center" Width="80px"></ItemStyle></asp:BoundField>
                        <asp:BoundField HeaderText="生產線別" DataField="生產線別" HeaderStyle-HorizontalAlign="Center"><ItemStyle HorizontalAlign="Left" Width="120px"></ItemStyle></asp:BoundField>
                        <asp:BoundField HeaderText="品號" DataField="品號" HeaderStyle-HorizontalAlign="Center"><ItemStyle HorizontalAlign="Left" Width="140px"></ItemStyle></asp:BoundField>
                        <asp:BoundField HeaderText="品名" DataField="品名" HeaderStyle-HorizontalAlign="Center"><ItemStyle HorizontalAlign="Left" Width="260px"></ItemStyle></asp:BoundField>
                        <asp:BoundField HeaderText="預計產量" DataField="預計產量" DataFormatString="{0:#,0.##}" HeaderStyle-HorizontalAlign="Center"><ItemStyle HorizontalAlign="Right" Width="100px"></ItemStyle></asp:BoundField>
                        <asp:BoundField HeaderText="單位" DataField="單位" HeaderStyle-HorizontalAlign="Center"><ItemStyle HorizontalAlign="Center" Width="60px"></ItemStyle></asp:BoundField>
                    </Columns>
                </Fast:Grid>
            </div>
        </telerik:RadPageView>
    </telerik:RadMultiPage>
</asp:Content>
