<%@ Page Title="" Language="C#" MasterPageFile="~/Master/DefaultMasterPage.master" AutoEventWireup="true" CodeFile="SALES_UOF_FORMS_WORKHOURS.aspx.cs" Inherits="CDS_WebPage_COWORK_SALES_UOF_FORMS_WORKHOURS" %>

<%@ Register Assembly="Ede.Uof.Utility.Component.Grid" Namespace="Ede.Uof.Utility.Component" TagPrefix="Fast" %>


<asp:Content ID="Content1" ContentPlaceHolderID="ContentPlaceHolder1" runat="Server">
    <style>
        .hours-overlay {
            position: fixed;
            top: 0;
            left: 0;
            right: 0;
            bottom: 0;
            background: rgba(0, 0, 0, 0.35);
            z-index: 3000;
            display: flex;
            align-items: center;
            justify-content: center;
        }

        .total-input {
            width: 70px;
            height: 24px;
            text-align: right;
            padding: 0 4px;
            box-sizing: border-box;
        }

            .total-input:focus {
                background-color: #fffbe6;
            }

        .hours-panel {
            width: 90%;
            max-height: 85vh;
            overflow: auto;
            box-shadow: 0 6px 24px rgba(0, 0, 0, 0.25);
            margin: 0;
            padding: 12px 16px;
            border: 1px solid #b7cbe0;
            border-left: 4px solid #007bff;
            border-radius: 5px;
            background-color: #f7fbff;
            max-width: 1000px;
        }

        .hours-title {
            font-size: 16px;
            font-weight: bold;
            margin-bottom: 10px;
        }

        .hours-form {
            display: flex;
            flex-wrap: wrap;
            align-items: flex-end;
            gap: 12px;
            margin-bottom: 6px;
        }

        .hours-field {
            display: flex;
            flex-direction: column;
            gap: 3px;
        }

            .hours-field label {
                font-weight: bold;
                color: #333;
            }

            .hours-field input {
                height: 26px;
                padding: 0 4px;
                box-sizing: border-box;
            }

        .hours-field-memo {
            flex: 1 1 260px;
        }

        .hours-buttons {
            flex-direction: row;
            gap: 6px;
        }

        .hours-btn {
            height: 28px;
            min-width: 64px;
            cursor: pointer;
        }

        .hours-btn-primary {
            background-color: #007bff;
            color: #fff;
            border: none;
            border-radius: 3px;
        }

            .hours-btn-primary:hover {
                background-color: #0056b3;
            }

        .hours-grid {
            width: 100%;
            margin-top: 8px;
            border-collapse: collapse;
            background-color: #fff;
        }

            .hours-grid th, .hours-grid td {
                border: 1px solid #ccc;
                padding: 4px 6px;
            }

        .hours-total {
            text-align: right;
            margin-top: 6px;
            font-weight: bold;
        }

        .row-selected td {
            background-color: #fff3c4 !important;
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
                                    <asp:Label ID="Label3" runat="server" Text="申請日期: "></asp:Label>
                                </td>
                                <td>
                                    <asp:TextBox ID="txtDateStart" runat="server" TextMode="Date"></asp:TextBox>
                                    ~
                                    <asp:TextBox ID="txtDateEnd" runat="server" TextMode="Date"></asp:TextBox>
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
                        <asp:Label ID="lblGridMsg" runat="server" Text=""></asp:Label>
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
                                                <asp:TemplateField HeaderText="總工時(小時)" ItemStyle-Width="8%" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center">
                                                    <ItemTemplate>
                                                        <asp:TextBox ID="txtTotal" runat="server" CssClass="total-input"
                                                            Text='<%# FormatHours(Eval("總工時")) %>'
                                                            AutoPostBack="true" OnTextChanged="txtTotal_TextChanged"
                                                            inputmode="decimal" autocomplete="off"
                                                            onkeydown="if(event.keyCode==13){this.blur();return false;}"></asp:TextBox>
                                                        <asp:HiddenField ID="hfRowTaskId" runat="server" Value='<%# Eval("TASK_ID") %>' />
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                                <asp:TemplateField HeaderText="工時明細" ItemStyle-Width="6%" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center">
                                                    <ItemTemplate>
                                                        <asp:Button ID="btnHours" runat="server" Text="明細" CommandName="SelectForm"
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


                        <%-- ===== 工時明細 (彈出視窗) ===== --%>
                        <asp:Panel ID="PanelHours" runat="server" Visible="false" CssClass="hours-overlay">
                        <div class="hours-panel">
                            <asp:HiddenField ID="hfDOC_NBR" runat="server" />
                            <asp:HiddenField ID="hfTASK_ID" runat="server" />
                            <asp:HiddenField ID="hfFORM_NAME" runat="server" />

                            <div class="hours-title">
                                工時明細：<asp:Label ID="lblDOC_NBR" runat="server"></asp:Label>
                                &nbsp;&nbsp;<asp:Label ID="lblSUBJECT" runat="server"></asp:Label>
                            </div>

                            <%-- 新增 --%>
                            <div class="hours-form">
                                <div class="hours-field">
                                    <label>工作日期</label>
                                    <asp:TextBox ID="txtAddDate" runat="server" TextMode="Date"></asp:TextBox>
                                </div>
                                <div class="hours-field">
                                    <label>工時(小時) <span style="color:red">*</span></label>
                                    <asp:TextBox ID="txtAddHours" runat="server" TextMode="Number" step="0.5" min="0" Style="width: 90px;" placeholder="例如 1.5"></asp:TextBox>
                                </div>
                                <div class="hours-field hours-field-memo">
                                    <label>備註</label>
                                    <asp:TextBox ID="txtAddMemo" runat="server" Style="width: 100%;" MaxLength="500"></asp:TextBox>
                                </div>
                                <div class="hours-field hours-buttons">
                                    <asp:Button ID="btnAdd" runat="server" Text="新增" OnClick="btnAdd_Click" CssClass="hours-btn hours-btn-primary" />
                                    <asp:Button ID="btnClose" runat="server" Text="關閉" OnClick="btnClose_Click" CssClass="hours-btn" />
                                </div>
                            </div>
                            <asp:Label ID="lblMsg" runat="server" Text=""></asp:Label>

                            <%-- 明細：修改 / 刪除 --%>
                            <asp:GridView ID="GridView2" runat="server" AutoGenerateColumns="False" DataKeyNames="ID"
                                OnRowEditing="GridView2_RowEditing"
                                OnRowCancelingEdit="GridView2_RowCancelingEdit"
                                OnRowUpdating="GridView2_RowUpdating"
                                OnRowDeleting="GridView2_RowDeleting"
                                EmptyDataText="尚無工時記錄" CellPadding="4" CssClass="hours-grid">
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
                            <div class="hours-total">
                                合計工時：<asp:Label ID="lblTotal" runat="server" Text="0"></asp:Label>
                            </div>
                        </div>
                        </asp:Panel>
                    </div>
                </telerik:RadPageView>
            </telerik:RadMultiPage>
        </ContentTemplate>
    </asp:UpdatePanel>

</asp:Content>
