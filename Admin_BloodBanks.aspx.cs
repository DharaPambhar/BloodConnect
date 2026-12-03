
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
    public partial class Admin_BloodBanks : Page
    {
        private string ConnectionString
        {
            get
            {
                return ConfigurationManager
                    .ConnectionStrings["BloodConnectDB"]
                    .ConnectionString;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            SetActiveMenu();

            if (!IsPostBack)
            {
                BindBloodBanks();
            }
        }

        private void SetActiveMenu()
        {
            HtmlAnchor link =
                Master.FindControl("lnkBloodBanks") as HtmlAnchor;

            if (link != null)
                link.Attributes["class"] = "menu-link active";
        }

        private DataTable GetBloodBanksTable()
        {
            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(ConnectionString))
            {
                string query = @"
                    SELECT BankID, BankName, Phone, Type,
                           Location, Units, StockStatus, Status
                    FROM dbo.AdminBloodBanks
                    ORDER BY BankName";

                using (SqlCommand cmd = new SqlCommand(query, con))
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }

            return dt;
        }

        private string GetStockStatus(int units)
        {
            if (units < 200)
                return "Critical";

            if (units < 600)
                return "Low";

            return "Healthy";
        }

        private void BindBloodBanks()
        {
            try
            {
                DataTable source = GetBloodBanksTable();
                DataTable filtered = source.Clone();

                string search = txtBankSearch.Text.Trim().ToLower();
                string status = ddlStatusFilter.SelectedValue;
                string type = ddlTypeFilter.SelectedValue;
                string location = ddlLocationFilter.SelectedValue;

                foreach (DataRow row in source.Rows)
                {
                    string name = Convert.ToString(row["BankName"]).ToLower();
                    string bankID = Convert.ToString(row["BankID"]).ToLower();
                    string city = Convert.ToString(row["Location"]).ToLower();
                    string phone = Convert.ToString(row["Phone"]).ToLower();

                    bool matchesSearch =
                        search == "" ||
                        name.Contains(search) ||
                        bankID.Contains(search) ||
                        city.Contains(search) ||
                        phone.Contains(search);

                    bool matchesStatus =
                        status == "" ||
                        Convert.ToString(row["Status"]) == status;

                    bool matchesType =
                        type == "" ||
                        Convert.ToString(row["Type"]) == type;

                    bool matchesLocation =
                        location == "" ||
                        Convert.ToString(row["Location"]) == location;

                    if (matchesSearch && matchesStatus &&
                        matchesType && matchesLocation)
                    {
                        filtered.ImportRow(row);
                    }
                }

                gvBloodBanks.DataSource = filtered;
                gvBloodBanks.DataBind();

                lblBankCount.Text = filtered.Rows.Count + " records";
                lblBankMessage.Text = "";
            }
            catch (Exception ex)
            {
                lblBankMessage.ForeColor = Color.DarkRed;
                lblBankMessage.Text =
                    "Error loading blood banks: " + ex.Message;
            }
        }

        protected void BankFilter_Changed(object sender, EventArgs e)
        {
            BindBloodBanks();
        }

        protected void lnkClearFilters_Click(object sender, EventArgs e)
        {
            txtBankSearch.Text = "";
            ddlStatusFilter.SelectedIndex = 0;
            ddlTypeFilter.SelectedIndex = 0;
            ddlLocationFilter.SelectedIndex = 0;

            BindBloodBanks();
        }

        protected void btnAddBloodBank_Click(object sender, EventArgs e)
        {
            pnlAddBloodBank.Visible = true;
            lblFormMessage.Text = "";
        }

        protected void btnCancelBank_Click(object sender, EventArgs e)
        {
            pnlAddBloodBank.Visible = false;
            lblFormMessage.Text = "";
        }

        protected void btnSaveBank_Click(object sender, EventArgs e)
        {
            string name = txtBankName.Text.Trim();
            string phone = txtBankPhone.Text.Trim();
            string bankID = txtBankID.Text.Trim();
            string location = txtBankLocation.Text.Trim();

            int units;

            if (name == "" || phone == "" ||
                bankID == "" || location == "")
            {
                lblFormMessage.ForeColor = Color.DarkRed;
                lblFormMessage.Text =
                    "Please fill in all blood bank details.";
                return;
            }

            if (!int.TryParse(txtBankUnits.Text.Trim(), out units) ||
                units < 0)
            {
                lblFormMessage.ForeColor = Color.DarkRed;
                lblFormMessage.Text =
                    "Enter a valid non-negative number of blood units.";
                return;
            }

            string stockStatus = GetStockStatus(units);

            try
            {
                using (SqlConnection con =
                    new SqlConnection(ConnectionString))
                {
                    string query = @"
                        INSERT INTO dbo.AdminBloodBanks
                        (BankID, BankName, Phone, Type, Location,
                         Units, StockStatus, Status)
                        VALUES
                        (@BankID, @BankName, @Phone, @Type, @Location,
                         @Units, @StockStatus, @Status)";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@BankID", bankID);
                        cmd.Parameters.AddWithValue("@BankName", name);
                        cmd.Parameters.AddWithValue("@Phone", phone);
                        cmd.Parameters.AddWithValue("@Type",
                            ddlNewType.SelectedValue);
                        cmd.Parameters.AddWithValue("@Location", location);
                        cmd.Parameters.AddWithValue("@Units", units);
                        cmd.Parameters.AddWithValue("@StockStatus",
                            stockStatus);
                        cmd.Parameters.AddWithValue("@Status",
                            ddlNewStatus.SelectedValue);

                        con.Open();
                        cmd.ExecuteNonQuery();
                    }
                }

                txtBankName.Text = "";
                txtBankPhone.Text = "";
                txtBankID.Text = "";
                txtBankLocation.Text = "";
                txtBankUnits.Text = "";

                pnlAddBloodBank.Visible = false;

                lblBankMessage.ForeColor = Color.DarkGreen;
                lblBankMessage.Text =
                    "Blood bank " + name +
                    " was added successfully.";

                BindBloodBanks();
            }
            catch (SqlException ex)
            {
                lblFormMessage.ForeColor = Color.DarkRed;

                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    lblFormMessage.Text =
                        "This Bank ID already exists.";
                }
                else
                {
                    lblFormMessage.Text =
                        "Database error: " + ex.Message;
                }
            }
            catch (Exception ex)
            {
                lblFormMessage.ForeColor = Color.DarkRed;
                lblFormMessage.Text = ex.Message;
            }
        }

        protected void gvBloodBanks_RowCommand(
            object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ViewBank")
            {
                string bankID = Convert.ToString(e.CommandArgument);

                try
                {
                    using (SqlConnection con =
                        new SqlConnection(ConnectionString))
                    {
                        string query = @"
                            SELECT BankName, Location, Status
                            FROM dbo.AdminBloodBanks
                            WHERE BankID = @BankID";

                        using (SqlCommand cmd =
                            new SqlCommand(query, con))
                        {
                            cmd.Parameters.AddWithValue("@BankID", bankID);

                            con.Open();

                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    lblBankMessage.ForeColor =
                                        Color.DarkSlateBlue;

                                    lblBankMessage.Text =
                                        "Selected: " +
                                        Convert.ToString(reader["BankName"]) +
                                        " | ID: " + bankID +
                                        " | Location: " +
                                        Convert.ToString(reader["Location"]) +
                                        " | Status: " +
                                        Convert.ToString(reader["Status"]);
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    lblBankMessage.ForeColor = Color.DarkRed;
                    lblBankMessage.Text = ex.Message;
                }
            }
        }

        protected void gvBloodBanks_RowDataBound(
            object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
                return;

            Label stockLabel =
                e.Row.FindControl("lblStockStatus") as Label;

            Label statusLabel =
                e.Row.FindControl("lblStatus") as Label;

            if (stockLabel != null)
            {
                string stock = stockLabel.Text.Trim();
                stockLabel.CssClass = "stock-badge";

                switch (stock)
                {
                    case "Healthy":
                        stockLabel.CssClass += " stock-healthy";
                        break;

                    case "Low":
                        stockLabel.CssClass += " stock-low";
                        break;

                    default:
                        stockLabel.CssClass += " stock-critical";
                        break;
                }
            }

            if (statusLabel != null)
            {
                string status = statusLabel.Text.Trim();

                switch (status)
                {
                    case "Active":
                        statusLabel.CssClass =
                            "status-badge bank-active";
                        break;

                    case "Pending":
                        statusLabel.CssClass =
                            "status-badge bank-pending";
                        break;

                    default:
                        statusLabel.CssClass =
                            "status-badge bank-inactive";
                        break;
                }
            }
        }
    }
}
