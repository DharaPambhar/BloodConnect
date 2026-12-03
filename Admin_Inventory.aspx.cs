
using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Web.UI.HtmlControls;
using System.Drawing;

namespace BloodConnect
{
    public partial class Admin_Inventory : Page
    {
        private string ConnectionString
        {
            get
            {
                return ConfigurationManager
                    .ConnectionStrings["BloodConnectDB"].ConnectionString;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            SetActiveMenu();

            if (!IsPostBack)
            {
                ViewState["EditingInventoryID"] = null;
                BindInventory();
            }
        }

        private void SetActiveMenu()
        {
            HtmlAnchor inventoryLink =
                Master.FindControl("lnkInventory") as HtmlAnchor;

            if (inventoryLink != null)
            {
                inventoryLink.Attributes["class"] = "menu-link active";
            }
        }

        private string GetStockStatus(int available)
        {
            if (available < 50)
                return "Critical";

            if (available < 150)
                return "Low";

            if (available < 400)
                return "Moderate";

            return "Healthy";
        }

        private DataTable GetInventoryTable()
        {
            DataTable dt = new DataTable();

            using (SqlConnection con =
                new SqlConnection(ConnectionString))
            {
                string query = @"
                    SELECT InventoryID, BloodGroup, BloodBank,
                           Location, Available, Reserved,
                           Status, LastUpdated
                    FROM dbo.AdminInventory
                    ORDER BY InventoryID DESC";

                using (SqlDataAdapter da =
                    new SqlDataAdapter(query, con))
                {
                    da.Fill(dt);
                }
            }

            return dt;
        }

        private void BindInventory()
        {
            try
            {
                DataTable source = GetInventoryTable();
                DataTable filtered = source.Clone();

                string search =
                    txtInventorySearch.Text.Trim().ToLower();

                string bloodGroup =
                    ddlFilterGroup.SelectedValue;

                string status =
                    ddlFilterStatus.SelectedValue;

                foreach (DataRow row in source.Rows)
                {
                    string group =
                        Convert.ToString(row["BloodGroup"]);

                    string bank =
                        Convert.ToString(row["BloodBank"]).ToLower();

                    string location =
                        Convert.ToString(row["Location"]).ToLower();

                    string currentStatus =
                        Convert.ToString(row["Status"]);

                    bool matchesSearch =
                        search == "" ||
                        group.ToLower().Contains(search) ||
                        bank.Contains(search) ||
                        location.Contains(search);

                    bool matchesGroup =
                        bloodGroup == "" || group == bloodGroup;

                    bool matchesStatus =
                        status == "" || currentStatus == status;

                    if (matchesSearch && matchesGroup && matchesStatus)
                    {
                        filtered.ImportRow(row);
                    }
                }

                gvInventory.DataSource = filtered;
                gvInventory.DataBind();

                lblInventoryCount.Text =
                    filtered.Rows.Count + " records";

                lblInventoryMessage.Text = "";
            }
            catch (Exception ex)
            {
                lblInventoryMessage.ForeColor = Color.DarkRed;
                lblInventoryMessage.Text =
                    "Unable to load inventory: " + ex.Message;
            }
        }

        protected void InventoryFilter_Changed(object sender, EventArgs e)
        {
            BindInventory();
        }

        protected void lnkClearInventoryFilters_Click(
            object sender, EventArgs e)
        {
            txtInventorySearch.Text = "";
            ddlFilterGroup.SelectedIndex = 0;
            ddlFilterStatus.SelectedIndex = 0;

            BindInventory();
        }

        protected void btnUpdateStock_Click(object sender, EventArgs e)
        {
            ViewState["EditingInventoryID"] = null;

            pnlUpdateStock.Visible = true;
            lblStockMessage.Text = "";
        }

        protected void btnResolve_Click(object sender, EventArgs e)
        {
            try
            {
                using (SqlConnection con =
                    new SqlConnection(ConnectionString))
                {
                    string query = @"
                        SELECT TOP 1 InventoryID, BloodBank,
                               BloodGroup, Available, Reserved
                        FROM dbo.AdminInventory
                        WHERE BloodBank = @Bank
                        AND BloodGroup = @Group
                        ORDER BY InventoryID";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue(
                            "@Bank", "Hope Blood Center");

                        cmd.Parameters.AddWithValue("@Group", "AB-");

                        con.Open();

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                ViewState["EditingInventoryID"] =
                                    Convert.ToInt32(reader["InventoryID"]);

                                ddlEditBank.SelectedValue =
                                    Convert.ToString(reader["BloodBank"]);

                                ddlEditGroup.SelectedValue =
                                    Convert.ToString(reader["BloodGroup"]);

                                txtAvailableUnits.Text =
                                    Convert.ToString(reader["Available"]);

                                txtReservedUnits.Text =
                                    Convert.ToString(reader["Reserved"]);

                                pnlUpdateStock.Visible = true;

                                lblStockMessage.ForeColor = Color.DarkRed;
                                lblStockMessage.Text =
                                    "Critical stock record loaded. Update the stock and save.";
                            }
                            else
                            {
                                ViewState["EditingInventoryID"] = null;

                                pnlUpdateStock.Visible = true;

                                lblStockMessage.ForeColor = Color.DarkRed;
                                lblStockMessage.Text =
                                    "Hope Blood Center AB- record was not found in the database.";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                lblStockMessage.ForeColor = Color.DarkRed;
                lblStockMessage.Text =
                    "Error loading critical stock: " + ex.Message;
            }
        }

        protected void gvInventory_RowCommand(
            object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "EditStock")
            {
                int inventoryID;

                if (!int.TryParse(
                    Convert.ToString(e.CommandArgument),
                    out inventoryID))
                {
                    return;
                }

                try
                {
                    using (SqlConnection con =
                        new SqlConnection(ConnectionString))
                    {
                        string query = @"
                            SELECT InventoryID, BloodBank,
                                   BloodGroup, Available, Reserved
                            FROM dbo.AdminInventory
                            WHERE InventoryID = @InventoryID";

                        using (SqlCommand cmd = new SqlCommand(query, con))
                        {
                            cmd.Parameters.AddWithValue(
                                "@InventoryID", inventoryID);

                            con.Open();

                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    ViewState["EditingInventoryID"] =
                                        Convert.ToInt32(reader["InventoryID"]);

                                    ddlEditBank.SelectedValue =
                                        Convert.ToString(reader["BloodBank"]);

                                    ddlEditGroup.SelectedValue =
                                        Convert.ToString(reader["BloodGroup"]);

                                    txtAvailableUnits.Text =
                                        Convert.ToString(reader["Available"]);

                                    txtReservedUnits.Text =
                                        Convert.ToString(reader["Reserved"]);

                                    pnlUpdateStock.Visible = true;
                                    lblStockMessage.Text = "";
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    lblInventoryMessage.ForeColor = Color.DarkRed;
                    lblInventoryMessage.Text =
                        "Error loading stock record: " + ex.Message;
                }
            }
        }

        protected void btnSaveStock_Click(object sender, EventArgs e)
        {
            int available;
            int reserved;

            if (!int.TryParse(txtAvailableUnits.Text.Trim(), out available) ||
                !int.TryParse(txtReservedUnits.Text.Trim(), out reserved) ||
                available < 0 || reserved < 0)
            {
                lblStockMessage.ForeColor = Color.DarkRed;
                lblStockMessage.Text =
                    "Enter valid non-negative numbers for available and reserved units.";
                return;
            }

            string bank = ddlEditBank.SelectedValue;
            string group = ddlEditGroup.SelectedValue;
            string status = GetStockStatus(available);

            try
            {
                using (SqlConnection con =
                    new SqlConnection(ConnectionString))
                {
                    con.Open();

                    int affectedRows = 0;

                    if (ViewState["EditingInventoryID"] != null)
                    {
                        string updateQuery = @"
                            UPDATE dbo.AdminInventory
                            SET Available = @Available,
                                Reserved = @Reserved,
                                Status = @Status,
                                LastUpdated = @LastUpdated
                            WHERE InventoryID = @InventoryID
                            AND BloodBank = @BloodBank
                            AND BloodGroup = @BloodGroup";

                        using (SqlCommand cmd =
                            new SqlCommand(updateQuery, con))
                        {
                            cmd.Parameters.AddWithValue(
                                "@Available", available);

                            cmd.Parameters.AddWithValue(
                                "@Reserved", reserved);

                            cmd.Parameters.AddWithValue(
                                "@Status", status);

                            cmd.Parameters.AddWithValue(
                                "@LastUpdated", DateTime.Today);

                            cmd.Parameters.AddWithValue(
                                "@InventoryID",
                                Convert.ToInt32(
                                    ViewState["EditingInventoryID"]));

                            cmd.Parameters.AddWithValue(
                                "@BloodBank", bank);

                            cmd.Parameters.AddWithValue(
                                "@BloodGroup", group);

                            affectedRows = cmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        string updateQuery = @"
                            UPDATE dbo.AdminInventory
                            SET Available = @Available,
                                Reserved = @Reserved,
                                Status = @Status,
                                LastUpdated = @LastUpdated
                            WHERE InventoryID = (
                                SELECT TOP 1 InventoryID
                                FROM dbo.AdminInventory
                                WHERE BloodBank = @BloodBank
                                AND BloodGroup = @BloodGroup
                                ORDER BY InventoryID
                            )";

                        using (SqlCommand cmd =
                            new SqlCommand(updateQuery, con))
                        {
                            cmd.Parameters.AddWithValue(
                                "@Available", available);

                            cmd.Parameters.AddWithValue(
                                "@Reserved", reserved);

                            cmd.Parameters.AddWithValue(
                                "@Status", status);

                            cmd.Parameters.AddWithValue(
                                "@LastUpdated", DateTime.Today);

                            cmd.Parameters.AddWithValue(
                                "@BloodBank", bank);

                            cmd.Parameters.AddWithValue(
                                "@BloodGroup", group);

                            affectedRows = cmd.ExecuteNonQuery();
                        }
                    }

                    if (affectedRows > 0)
                    {
                        ViewState["EditingInventoryID"] = null;

                        pnlUpdateStock.Visible = false;

                        lblInventoryMessage.ForeColor = Color.DarkGreen;
                        lblInventoryMessage.Text =
                            "Stock updated successfully for " +
                            group + " at " + bank + ".";

                        BindInventory();
                    }
                    else
                    {
                        lblStockMessage.ForeColor = Color.DarkRed;
                        lblStockMessage.Text =
                            "No matching inventory record found. Please check the selected blood bank and blood group.";
                    }
                }
            }
            catch (Exception ex)
            {
                lblStockMessage.ForeColor = Color.DarkRed;
                lblStockMessage.Text =
                    "Error updating stock: " + ex.Message;
            }
        }

        protected void btnCancelStock_Click(object sender, EventArgs e)
        {
            ViewState["EditingInventoryID"] = null;

            pnlUpdateStock.Visible = false;
            lblStockMessage.Text = "";
        }

        protected void gvInventory_RowDataBound(
            object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
                return;

            Label groupLabel =
                e.Row.FindControl("lblGroup") as Label;

            Label availableLabel =
                e.Row.FindControl("lblAvailable") as Label;

            Label statusLabel =
                e.Row.FindControl("lblStockStatus") as Label;

            if (groupLabel != null)
            {
                groupLabel.CssClass = "table-group";

                if (groupLabel.Text.Trim() == "AB-")
                {
                    groupLabel.CssClass += " table-group-critical";
                }
            }

            if (statusLabel != null)
            {
                string status = statusLabel.Text.Trim();

                statusLabel.CssClass = "status-badge";

                switch (status)
                {
                    case "Healthy":
                        statusLabel.CssClass += " status-healthy";
                        break;

                    case "Moderate":
                        statusLabel.CssClass += " status-moderate";
                        break;

                    case "Low":
                        statusLabel.CssClass += " status-low";
                        break;

                    default:
                        statusLabel.CssClass += " status-critical";
                        break;
                }
            }

            if (availableLabel != null)
            {
                int available;

                if (int.TryParse(availableLabel.Text, out available))
                {
                    availableLabel.CssClass = "available-normal";

                    if (available < 50)
                    {
                        availableLabel.CssClass = "available-critical";
                    }
                    else if (available < 150)
                    {
                        availableLabel.CssClass = "available-low";
                    }
                }
            }
        }
    }
}
