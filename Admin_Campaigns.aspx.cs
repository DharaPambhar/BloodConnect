
using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace BloodConnect
{
    public partial class Admin_Campaigns : System.Web.UI.Page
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
            if (Session["User"] == null)
            {
                Response.Redirect("Login.aspx");
                return;
            }

            string role = Convert.ToString(Session["Role"]);

            if (!role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                Response.Redirect("Login.aspx");
                return;
            }

            if (!IsPostBack)
            {
                BindCampaigns();
            }
        }

        // LOAD CAMPAIGNS FROM DATABASE
        private void BindCampaigns()
        {
            try
            {
                DataTable dt = new DataTable();

                using (SqlConnection con = new SqlConnection(ConnectionString))
                {
                    string query = @"
                        SELECT CampaignID, CampaignName, CampaignType,
                               Location, CampaignDate, Donors, Units, Status
                        FROM dbo.AdminCampaigns
                        ORDER BY CampaignID DESC";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            da.Fill(dt);
                        }
                    }
                }

                DataTable filtered = dt.Clone();

                string search = txtSearch.Text.Trim();
                string selectedStatus = ddlStatus.SelectedValue;
                string selectedType = ddlType.SelectedValue;

                foreach (DataRow row in dt.Rows)
                {
                    bool matchesSearch =
                        string.IsNullOrWhiteSpace(search) ||
                        row["CampaignID"].ToString().IndexOf(
                            search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        row["CampaignName"].ToString().IndexOf(
                            search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        row["Location"].ToString().IndexOf(
                            search, StringComparison.OrdinalIgnoreCase) >= 0;

                    bool matchesStatus =
                        selectedStatus == "All" ||
                        row["Status"].ToString().Equals(
                            selectedStatus, StringComparison.OrdinalIgnoreCase);

                    bool matchesType =
                        selectedType == "All" ||
                        row["CampaignType"].ToString().Equals(
                            selectedType, StringComparison.OrdinalIgnoreCase);

                    if (matchesSearch && matchesStatus && matchesType)
                    {
                        filtered.ImportRow(row);
                    }
                }

                gvCampaigns.DataSource = filtered;
                gvCampaigns.DataBind();

                lblRecordCount.Text =
                    "Showing " + filtered.Rows.Count + " campaigns";
            }
            catch (Exception ex)
            {
                lblRecordCount.Text = "Error loading campaigns: " + ex.Message;
            }
        }

        // SEARCH
        protected void btnSearch_Click(object sender, EventArgs e)
        {
            BindCampaigns();
        }

        // CLEAR FILTERS
        protected void btnClear_Click(object sender, EventArgs e)
        {
            txtSearch.Text = "";
            ddlStatus.SelectedValue = "All";
            ddlType.SelectedValue = "All";

            BindCampaigns();
        }

        // SHOW CREATE FORM
        protected void btnCreateCampaign_Click(object sender, EventArgs e)
        {
            pnlCreateCampaign.Visible = true;
            lblFormMessage.Text = "";
        }

        // CANCEL CREATE FORM
        protected void btnCancelCampaign_Click(object sender, EventArgs e)
        {
            pnlCreateCampaign.Visible = false;
            ClearCampaignForm();
        }

        // SAVE CAMPAIGN TO DATABASE
        protected void btnSaveCampaign_Click(object sender, EventArgs e)
        {
            string name = txtCampaignName.Text.Trim();
            string location = txtLocation.Text.Trim();
            string dateText = txtCampaignDate.Text.Trim();

            if (name == "" || location == "" || dateText == "")
            {
                lblFormMessage.Text =
                    "Please enter the campaign name, location and date.";
                return;
            }

            DateTime campaignDate;

            if (!DateTime.TryParseExact(
                dateText,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out campaignDate))
            {
                lblFormMessage.Text = "Please select a valid campaign date.";
                return;
            }

            int donors;
            int units;

            if (!int.TryParse(txtDonors.Text.Trim(), out donors) ||
                !int.TryParse(txtUnits.Text.Trim(), out units) ||
                donors < 0 || units < 0)
            {
                lblFormMessage.Text =
                    "Donors and units must be valid non-negative numbers.";
                return;
            }

            string status;

            if (campaignDate.Date > DateTime.Today)
                status = "Upcoming";
            else if (campaignDate.Date < DateTime.Today)
                status = "Completed";
            else
                status = "Active";

            try
            {
                string newID;

                using (SqlConnection con = new SqlConnection(ConnectionString))
                {
                    con.Open();

                    using (SqlTransaction transaction =
                        con.BeginTransaction(IsolationLevel.Serializable))
                    {
                        try
                        {
                            string year = DateTime.Today.Year.ToString();
                            string prefix = "CMP-" + year + "-";

                            string idQuery = @"
                                SELECT ISNULL(
                                    MAX(TRY_CONVERT(INT, RIGHT(CampaignID, 4))), 0
                                ) + 1
                                FROM dbo.AdminCampaigns WITH (UPDLOCK, HOLDLOCK)
                                WHERE CampaignID LIKE @Prefix + '%'";

                            int nextNumber;

                            using (SqlCommand idCmd =
                                new SqlCommand(idQuery, con, transaction))
                            {
                                idCmd.Parameters.AddWithValue("@Prefix", prefix);

                                nextNumber = Convert.ToInt32(idCmd.ExecuteScalar());
                            }

                            newID = prefix + nextNumber.ToString("D4");

                            string insertQuery = @"
                                INSERT INTO dbo.AdminCampaigns
                                (
                                    CampaignID,
                                    CampaignName,
                                    CampaignType,
                                    Location,
                                    CampaignDate,
                                    Donors,
                                    Units,
                                    Status
                                )
                                VALUES
                                (
                                    @CampaignID,
                                    @CampaignName,
                                    @CampaignType,
                                    @Location,
                                    @CampaignDate,
                                    @Donors,
                                    @Units,
                                    @Status
                                )";

                            using (SqlCommand cmd =
                                new SqlCommand(insertQuery, con, transaction))
                            {
                                cmd.Parameters.Add("@CampaignID", SqlDbType.NVarChar, 30)
                                    .Value = newID;

                                cmd.Parameters.Add("@CampaignName", SqlDbType.NVarChar, 150)
                                    .Value = name;

                                cmd.Parameters.Add("@CampaignType", SqlDbType.NVarChar, 50)
                                    .Value = ddlNewType.SelectedValue;

                                cmd.Parameters.Add("@Location", SqlDbType.NVarChar, 100)
                                    .Value = location;

                                cmd.Parameters.Add("@CampaignDate", SqlDbType.NVarChar, 30)
                                    .Value = campaignDate.ToString(
                                        "dd MMM yyyy",
                                        CultureInfo.InvariantCulture);

                                cmd.Parameters.Add("@Donors", SqlDbType.NVarChar, 20)
                                    .Value = donors.ToString();

                                cmd.Parameters.Add("@Units", SqlDbType.NVarChar, 20)
                                    .Value = units.ToString();

                                cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 30)
                                    .Value = status;

                                cmd.ExecuteNonQuery();
                            }

                            transaction.Commit();
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }

                pnlCreateCampaign.Visible = false;
                ClearCampaignForm();

                txtSearch.Text = "";
                ddlStatus.SelectedValue = "All";
                ddlType.SelectedValue = "All";

                BindCampaigns();

                lblRecordCount.Text =
                    "Campaign created successfully. ID: " + newID;
            }
            catch (Exception ex)
            {
                lblFormMessage.Text =
                    "Unable to save campaign: " + ex.Message;
                pnlCreateCampaign.Visible = true;
            }
        }

        // CLEAR FORM
        private void ClearCampaignForm()
        {
            txtCampaignName.Text = "";
            txtLocation.Text = "";
            txtCampaignDate.Text = "";
            txtDonors.Text = "0";
            txtUnits.Text = "0";
            ddlNewType.SelectedIndex = 0;
            lblFormMessage.Text = "";
        }

        // STATUS BADGES
        protected void gvCampaigns_RowDataBound(
            object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                Label lblStatus =
                    e.Row.FindControl("lblStatus") as Label;

                if (lblStatus != null)
                {
                    switch (lblStatus.Text)
                    {
                        case "Active":
                            lblStatus.CssClass =
                                "status-badge status-active";
                            lblStatus.Text = "● Active";
                            break;

                        case "Upcoming":
                            lblStatus.CssClass =
                                "status-badge status-upcoming";
                            lblStatus.Text = "● Upcoming";
                            break;

                        default:
                            lblStatus.CssClass =
                                "status-badge status-completed";
                            lblStatus.Text = "Completed";
                            break;
                    }
                }
            }
        }

        // VIEW CAMPAIGN DETAILS
        protected void btnAction_Click(object sender, EventArgs e)
        {
            Button button = sender as Button;

            if (button == null)
                return;

            string campaignID = button.CommandArgument;

            try
            {
                using (SqlConnection con = new SqlConnection(ConnectionString))
                {
                    string query = @"
                        SELECT CampaignName, CampaignID, Location,
                               CampaignDate, Status
                        FROM dbo.AdminCampaigns
                        WHERE CampaignID = @CampaignID";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.Add("@CampaignID", SqlDbType.NVarChar, 30)
                            .Value = campaignID;

                        con.Open();

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                lblRecordCount.Text =
                                    "Selected: " + reader["CampaignName"] +
                                    " | ID: " + reader["CampaignID"] +
                                    " | Location: " + reader["Location"] +
                                    " | Date: " + reader["CampaignDate"] +
                                    " | Status: " + reader["Status"];
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                lblRecordCount.Text =
                    "Unable to view campaign: " + ex.Message;
            }
        }
    }
}
