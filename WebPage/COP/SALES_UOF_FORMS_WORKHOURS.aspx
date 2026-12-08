<%@ Page Title="" Language="C#" MasterPageFile="~/Master/DefaultMasterPage.master" AutoEventWireup="true" CodeFile="SALES_UOF_FORMS_WORKHOURS.aspx.cs" Inherits="CDS_WebPage_COP_SALES_UOF_FORMS_WORKHOURS" %>

<%@ Register Assembly="Ede.Uof.Utility.Component.Grid" Namespace="Ede.Uof.Utility.Component" TagPrefix="Fast" %>


<asp:Content ID="Content1" ContentPlaceHolderID="ContentPlaceHolder1" runat="Server">
    <style>
        .hours-panel {
            margin-top: 10px;
            padding: 10px;
            border: 1px solid #ccc;
            border-radius: 5px;
            background-color: #f9f9f9;
        }

        .hours-title {
            font-size: 16px;
            font-weight: bold;
            margin-bottom: 8px;
        }

        .msg-ok {
            color: green;
            font-weight: bold;
        }

        .msg-err {
            color: red;
            font-weight: bold;
        }
    </style>

    <asp:UpdatePanel ID="UpdatePanel1" runat="server">
        <ContentTemplate>
            <telerik:RadTabStrip ID="RadTabStrip2" runat="server" MultiPageID="RadMultiPage" SelectedIndex="0">
                <Tabs>
                    <telerik:RadTab Text="明細">
                    </telerik:RadTab>
                </Tabs>
            </telerik:RadTabStrip>
            <telerik:RadMultiPage ID="RadMultiPage" runat="server" SelectedIndex="0">
                <telerik:RadPageView ID="RadPageView1" runat="server" Selected="true">
                    <div id="tabs-1">
                        <%-- ===== 查詢條件 ===== --%>
                        <table class="PopTable">
                            <tr>
                                <td>
                                    <asp:Label ID="Label1" runat="server" Text="表單名稱: "></asp:Label>
                                </td>
                                <td>
                                    <asp:DropDownList ID="DropDownList1" runat="server" Style="width: 320px;"></asp:DropDownList>
                                </td>
                            </tr>
                            <tr>
                                <td>
                                    <asp:Label ID="Label2" runat="server" Text="表單狀態: "></asp:Label>
                                </td>
                                <td>
                                    <asp:DropDownList ID="DropDownList2" runat="server" Style="width: 200px;">
                                        <asp:ListItem Text="全部" Value="ALL" Selected="True"></asp:ListItem>
                                        <asp:ListItem Text="簽核中" Value="RUNNING"></asp:ListItem>
                                    </asp:DropDownList>
                                </td>
                            </tr>
                            <tr>
                                <td>
                                    <asp:Label ID="Label3" runat="server" Text="申請日期(起): "></asp:Label>
                                </td>
                                <td>
                                    <asp:TextBox ID="txtSearchDate" runat="server" TextMode="Date"></asp:TextBox>
                                </td>
                            </tr>
                            <tr>
                                <td>
                                    <asp:Label ID="Label4" runat="server" Text="表單編號/主旨: "></asp:Label>
                                </td>
                                <td>
                                    <asp:TextBox ID="QUERY_TextBox1" runat="server" Text="" Style="width: 200px;"></asp:TextBox>
                                </td>
                            </tr>
                            <tr>
                                <td class="PopTableLeftTD"></td>
                                <td>
                                    <asp:Button ID="Button1" runat="server" Text=" 查詢 " OnClick="Button1_Click" />
                                </td>
                            </tr>
                        </table>

                        <%-- ===== 表單清單 ===== --%>
                        <table class="PopTable">
                            <tr>
                                <td colspan="2" class="PopTableRightTD">
                                    <div style="overflow-x: auto; width: 100%">
                                        <Fast:Grid ID="Grid1" OnRowDataBound="Grid1_RowDataBound" OnRowCommand="Grid1_OnRowCommand" runat="server" OnBeforeExport="OnBeforeExport1" AllowPaging="true" AutoGenerateCheckBoxColumn="False" AllowSorting="True" AutoGenerateColumns="False" CustomDropDownListPage="False" DataKeyOnClientWithCheckBox="False" DefaultSortDirection="Ascending" EmptyDataText="No data found" EnhancePager="True" KeepSelectedRows="False" PageSize="100" SelectedRowColor="" UnSelectedRowColor="" OnPageIndexChanging="grid1_PageIndexChanging">
                                            <EnhancePagerSettings FirstImageUrl="" FirstAltImageUrl="" PreviousImageUrl="" NextImageUrl="" LastImageUrl="" LastAltImage="" PageNumberCssClass="" PageNumberCurrentCssClass="" PageInfoCssClass="" PageRedirectCssClass="" NextIAltImageUrl="" PreviousAltImageUrl="" ShowHeaderPager="True"></EnhancePagerSettings>
                                            <ExportExcelSettings AllowExportToExcel="true" ExportType="DataSource"></ExportExcelSettings>
                                            <Columns>
                                                <asp:TemplateField HeaderText="表單名稱" ItemStyle-Width="20%" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Left">
                                                    <ItemTemplate>
                                                        <asp:Label ID="表單名稱" runat="server" Text='<%# Bind("表單名稱") %>' Style="word-break: break-all; white-space: pre-line;"></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField HeaderText="表單編號" ItemStyle-Width="10%" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Left">
                                                    <ItemTemplate>
                                                        <asp:Label ID="表單編號" runat="server" Text='<%# Bind("表單編號") %>' Style="word-break: break-all; white-space: pre-line;"></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField HeaderText="主旨" ItemStyle-Width="40%" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Left">
                                                    <ItemTemplate>
                                                        <asp:Label ID="主旨" runat="server" Text='<%# Bind("主旨") %>' Style="word-break: break-all; white-space: pre-line;"></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField HeaderText="申請者" ItemStyle-Width="6%" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Left">
                                                    <ItemTemplate>
                                                        <asp:Label ID="申請者" runat="server" Text='<%# Bind("申請者") %>'></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField HeaderText="申請日期" ItemStyle-Width="6%" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Left">
                                                    <ItemTemplate>
                                                        <asp:Label ID="申請日期" runat="server" Text='<%# Bind("申請日期") %>'></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField HeaderText="總工時" ItemStyle-Width="6%" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Right">
                                                    <ItemTemplate>
                                                        <asp:Label ID="總工時" runat="server" Text='<%# Bind("總工時") %>'></asp:Label>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField HeaderText="工時記錄" ItemStyle-Width="6%" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center">
                                                    <ItemTemplate>
                                                        <asp:Button ID="btnHours" runat="server" Text="工時" CommandName="SelectForm"
                                                            CommandArgument='<%# Eval("TASK_ID") %>' />
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField HeaderText="表單連結" ItemStyle-Width="6%" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Left">
                                                    <ItemTemplate>
                                                        <asp:HyperLink ID="hlTask" runat="server" Text='點我開表單' Target="_blank"></asp:HyperLink>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                            </Columns>
                                        </Fast:Grid>
                                    </div>
                                </td>
                            </tr>
                        </table>

                        <%-- ===== 工時記錄 (選取表單後顯示) ===== --%>
                        <asp:Panel ID="PanelHours" runat="server" Visible="false" CssClass="hours-panel">
                            <asp:HiddenField ID="hfDOC_NBR" runat="server" />
                            <asp:HiddenField ID="hfTASK_ID" runat="server" />
                            <asp:HiddenField ID="hfFORM_NAME" runat="server" />

                            <div class="hours-title">
                                工時記錄：<asp:Label ID="lblDOC_NBR" runat="server"></asp:Label>
                                &nbsp;&nbsp;<asp:Label ID="lblSUBJECT" runat="server"></asp:Label>
                            </div>

                            <%-- 新增 --%>
                            <table class="PopTable">
                                <tr>
                                    <td>工作日期: </td>
                                    <td>
                                        <asp:TextBox ID="txtAddDate" runat="server" TextMode="Date"></asp:TextBox>
                                    </td>
                                    <td>工時: </td>
                                    <td>
                                        <asp:TextBox ID="txtAddHours" runat="server" TextMode="Number" step="0.5" min="0" Style="width: 80px;"></asp:TextBox>
                                    </td>
                                    <td>備註: </td>
                                    <td>
                                        <asp:TextBox ID="txtAddMemo" runat="server" Style="width: 300px;"></asp:TextBox>
                                    </td>
                                    <td>
                                        <asp:Button ID="btnAdd" runat="server" Text=" 新增 " OnClick="btnAdd_Click" />
                                    </td>
                                    <td>
                                        <asp:Button ID="btnClose" runat="server" Text=" 關閉 " OnClick="btnClose_Click" />
                                    </td>
                                </tr>
                            </table>
                            <asp:Label ID="lblMsg" runat="server" Text=""></asp:Label>

                            <%-- 明細：修改 / 刪除 --%>
                            <asp:GridView ID="GridView2" runat="server" AutoGenerateColumns="False" DataKeyNames="ID"
                                OnRowEditing="GridView2_RowEditing"
                                OnRowCancelingEdit="GridView2_RowCancelingEdit"
                                OnRowUpdating="GridView2_RowUpdating"
                                OnRowDeleting="GridView2_RowDeleting"
                                EmptyDataText="尚無工時記錄" CellPadding="4" Width="100%">
                                <HeaderStyle BackColor="#E6E6E6" HorizontalAlign="Center" />
                                <Columns>
                                    <asp:TemplateField HeaderText="工作日期" ItemStyle-Width="15%">
                                        <ItemTemplate>
                                            <asp:Label ID="lblWORK_DATE" runat="server" Text='<%# Eval("WORK_DATE", "{0:yyyy/MM/dd}") %>'></asp:Label>
                                        </ItemTemplate>
                                        <EditItemTemplate>
                                            <asp:TextBox ID="txtEditDate" runat="server" TextMode="Date" Text='<%# Eval("WORK_DATE", "{0:yyyy-MM-dd}") %>'></asp:TextBox>
                                        </EditItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="工時" ItemStyle-Width="10%" ItemStyle-HorizontalAlign="Right">
                                        <ItemTemplate>
                                            <asp:Label ID="lblWORK_HOURS" runat="server" Text='<%# Eval("WORK_HOURS", "{0:0.##}") %>'></asp:Label>
                                        </ItemTemplate>
                                        <EditItemTemplate>
                                            <asp:TextBox ID="txtEditHours" runat="server" TextMode="Number" step="0.5" min="0" Style="width: 80px;" Text='<%# Eval("WORK_HOURS", "{0:0.##}") %>'></asp:TextBox>
                                        </EditItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="備註" ItemStyle-Width="35%">
                                        <ItemTemplate>
                                            <asp:Label ID="lblMEMO" runat="server" Text='<%# Eval("MEMO") %>' Style="word-break: break-all; white-space: pre-line;"></asp:Label>
                                        </ItemTemplate>
                                        <EditItemTemplate>
                                            <asp:TextBox ID="txtEditMemo" runat="server" Style="width: 95%;" Text='<%# Eval("MEMO") %>'></asp:TextBox>
                                        </EditItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="記錄者" ItemStyle-Width="10%">
                                        <ItemTemplate>
                                            <asp:Label ID="lblCREATE_NAME" runat="server" Text='<%# Eval("CREATE_NAME") %>'></asp:Label>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="最後修改" ItemStyle-Width="15%">
                                        <ItemTemplate>
                                            <asp:Label ID="lblMODIFY_DATE" runat="server" Text='<%# Eval("LAST_DATE", "{0:yyyy/MM/dd HH:mm}") %>'></asp:Label>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="操作" ItemStyle-Width="15%" ItemStyle-HorizontalAlign="Center">
                                        <ItemTemplate>
                                            <asp:Button ID="btnEdit" runat="server" Text="修改" CommandName="Edit" />
                                            <asp:Button ID="btnDelete" runat="server" Text="刪除" CommandName="Delete"
                                                OnClientClick="return confirm('確定要刪除這筆工時記錄嗎？');" />
                                        </ItemTemplate>
                                        <EditItemTemplate>
                                            <asp:Button ID="btnUpdate" runat="server" Text="儲存" CommandName="Update" />
                                            <asp:Button ID="btnCancel" runat="server" Text="取消" CommandName="Cancel" />
                                        </EditItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                            </asp:GridView>
                            <div style="text-align: right; margin-top: 5px; font-weight: bold;">
                                合計工時：<asp:Label ID="lblTotal" runat="server" Text="0"></asp:Label>
                            </div>
                        </asp:Panel>
                    </div>
                </telerik:RadPageView>
            </telerik:RadMultiPage>
        </ContentTemplate>
    </asp:UpdatePanel>

</asp:Content>
