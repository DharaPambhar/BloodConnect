
using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Web.UI.HtmlControls;

namespace BloodConnect
{
    public partial class Admin_Requests : Page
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
                BindRequests();
            }
        }

        private void SetActiveMenu()
        {
            HtmlAnchor requestsLink =
                Master.FindControl("lnkRequests") as HtmlAnchor;

            if (requestsLink != null)
            {
                requestsLink.Attributes["class"] = "menu-link active";
            }
        }

        private DataTable GetRequestsTable()
        {
            DataTable dt = new DataTable();

            using (SqlConnection con =
                new SqlConnection(ConnectionString))
            {
                string query = @"
                    SELECT RequestID, Patient, BloodGroup, Units,
                           Hospital, Location, Urgency, Status, RequestDate
                    FROM dbo.AdminRequests
                    ORDER BY RequestDate DESC";

                using (SqlDataAdapter da =
                    new SqlDataAdapter(query, con))
                {
                    da.Fill(dt);
                }
            }

            return dt;
        }

        private void BindRequests()
        {
            try
            {
                DataTable source = GetRequestsTable();
                DataTable filtered = source.Clone();

                string search = txtSearch.Text.Trim().ToLower();
                string bloodGroup = ddlBloodGroup.SelectedValue.Trim();
                string status = ddlStatus.SelectedValue.Trim();
                string urgency = ddlUrgency.SelectedValue.Trim();

                foreach (DataRow row in source.Rows)
                {
                    string requestId =
                        Convert.ToString(row["RequestID"]).ToLower();

                    string patient =
                        Convert.ToString(row["Patient"]).ToLower();

                    string hospital =
                        Convert.ToString(row["Hospital"]).ToLower();

                    string location =
                        Convert.ToString(row["Location"]).ToLower();

                    bool matchesSearch =
                        search == "" ||
                        requestId.Contains(search) ||
                        patient.Contains(search) ||
                        hospital.Contains(search) ||
                        location.Contains(search);

                    bool matchesBloodGroup =
                        bloodGroup == "" ||
                        Convert.ToString(row["BloodGroup"]) == bloodGroup;

                    bool matchesStatus =
                        status == "" ||
                        Convert.ToString(row["Status"]) == status;

                    bool matchesUrgency =
                        urgency == "" ||
                        Convert.ToString(row["Urgency"]) == urgency;

                    if (matchesSearch && matchesBloodGroup &&
                        matchesStatus && matchesUrgency)
                    {
                        filtered.ImportRow(row);
                    }
                }

                gvRequests.DataSource = filtered;
                gvRequests.DataBind();

                lblRequestCount.Text =
                    filtered.Rows.Count + " requests";
            }
            catch (Exception ex)
            {
                lblActionMessage.ForeColor =
                    System.Drawing.Color.DarkRed;

                lblActionMessage.Text =
                    "Unable to load requests: " + ex.Message;
            }
        }

        protected void Filter_Changed(object sender, EventArgs e)
        {
            BindRequests();
        }

        protected void lnkClearFilters_Click(object sender, EventArgs e)
        {
            txtSearch.Text = "";
            ddlBloodGroup.SelectedIndex = 0;
            ddlStatus.SelectedIndex = 0;
            ddlUrgency.SelectedIndex = 0;

            lblActionMessage.Text = "";

            BindRequests();
        }

        protected void btnShowCreate_Click(object sender, EventArgs e)
        {
            pnlCreateRequest.Visible = true;
            lblCreateMessage.Text = "";
        }

        protected void btnCancelCreate_Click(object sender, EventArgs e)
        {
            ClearCreateForm();
            pnlCreateRequest.Visible = false;
        }

        protected void btnSaveRequest_Click(object sender, EventArgs e)
        {
            string patient = txtPatient.Text.Trim();
            string bloodGroup = ddlNewBloodGroup.SelectedValue.Trim();
            string hospital = txtHospital.Text.Trim();
            string location = txtLocation.Text.Trim();
            string urgency = ddlNewUrgency.SelectedValue.Trim();

            int units;

            if (patient == "" || bloodGroup == "" ||
                hospital == "" || location == "" || urgency == "" ||
                !int.TryParse(txtUnits.Text.Trim(), out units) ||
                units <= 0)
            {
                lblCreateMessage.ForeColor =
                    System.Drawing.Color.DarkRed;

                lblCreateMessage.Text =
                    "Please enter all details and a valid number of units.";

                return;
            }

            try
            {
                using (SqlConnection con =
                    new SqlConnection(ConnectionString))
                {
                    con.Open();

                    string idQuery = @"
                        SELECT ISNULL(
                            MAX(TRY_CONVERT(INT, SUBSTRING(RequestID, 9, 20))),
                            0
                        ) + 1
                        FROM dbo.AdminRequests
                        WHERE RequestID LIKE @Prefix";

                    int nextNumber;

                    using (SqlCommand idCmd =
                        new SqlCommand(idQuery, con))
                    {
                        idCmd.Parameters.AddWithValue(
                            "@Prefix", "BR-" + DateTime.Now.Year + "-%");

                        nextNumber = Convert.ToInt32(idCmd.ExecuteScalar());
                    }

                    string newRequestID =
                        "BR-" + DateTime.Now.Year + "-" +
                        nextNumber.ToString("D6");

                    string insertQuery = @"
                        INSERT INTO dbo.AdminRequests
                        (RequestID, Patient, BloodGroup, Units,
                         Hospital, Location, Urgency, Status, RequestDate)
                        VALUES
                        (@RequestID, @Patient, @BloodGroup, @Units,
                         @Hospital, @Location, @Urgency, @Status, @RequestDate)";

                    using (SqlCommand cmd =
                        new SqlCommand(insertQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@RequestID", newRequestID);
                        cmd.Parameters.AddWithValue("@Patient", patient);
                        cmd.Parameters.AddWithValue("@BloodGroup", bloodGroup);
                        cmd.Parameters.AddWithValue("@Units", units);
                        cmd.Parameters.AddWithValue("@Hospital", hospital);
                        cmd.Parameters.AddWithValue("@Location", location);
                        cmd.Parameters.AddWithValue("@Urgency", urgency);
                        cmd.Parameters.AddWithValue("@Status", "Pending");
                        cmd.Parameters.AddWithValue("@RequestDate", DateTime.Today);

                        cmd.ExecuteNonQuery();
                    }

                    ClearCreateForm();
                    pnlCreateRequest.Visible = false;

                    lblActionMessage.ForeColor =
                        System.Drawing.Color.DarkGreen;

                    lblActionMessage.Text =
                        "Request " + newRequestID +
                        " created successfully.";
                }

                BindRequests();
            }
            catch (Exception ex)
            {
                lblCreateMessage.ForeColor =
                    System.Drawing.Color.DarkRed;

                lblCreateMessage.Text =
                    "Error creating request: " + ex.Message;
            }
        }

        private void ClearCreateForm()
        {
            txtPatient.Text = "";
            ddlNewBloodGroup.SelectedIndex = 0;
            txtUnits.Text = "";
            txtHospital.Text = "";
            txtLocation.Text = "";
            ddlNewUrgency.SelectedIndex = 0;
            lblCreateMessage.Text = "";
        }

        protected void gvRequests_RowDataBound(
            object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                Label urgencyLabel =
                    e.Row.FindControl("lblUrgency") as Label;

                Label statusLabel =
                    e.Row.FindControl("lblStatus") as Label;

                if (urgencyLabel != null)
                {
                    string urgency = urgencyLabel.Text.Trim();

                    urgencyLabel.CssClass = "urgency-badge";

                    if (urgency == "Critical")
                        urgencyLabel.CssClass += " urgency-critical";
                    else if (urgency == "High")
                        urgencyLabel.CssClass += " urgency-high";
                    else
                        urgencyLabel.CssClass += " urgency-medium";
                }

                if (statusLabel != null)
                {
                    string status = statusLabel.Text.Trim();

                    statusLabel.CssClass = "status-badge";

                    if (status == "Active")
                        statusLabel.CssClass += " status-active";
                    else if (status == "Pending")
                        statusLabel.CssClass += " status-pending";
                    else if (status == "Fulfilled")
                        statusLabel.CssClass += " status-fulfilled";
                    else
                        statusLabel.CssClass += " status-cancelled";
                }
            }
        }

        protected void gvRequests_RowCommand(
            object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "FulfillRequest")
            {
                string requestID = Convert.ToString(e.CommandArgument);

                try
                {
                    using (SqlConnection con =
                        new SqlConnection(ConnectionString))
                    {
                        string query = @"
                            UPDATE dbo.AdminRequests
                            SET Status = 'Fulfilled'
                            WHERE RequestID = @RequestID
                            AND Status <> 'Cancelled'
                            AND Status <> 'Fulfilled'";

                        using (SqlCommand cmd =
                            new SqlCommand(query, con))
                        {
                            cmd.Parameters.AddWithValue(
                                "@RequestID", requestID);

                            con.Open();

                            int affectedRows = cmd.ExecuteNonQuery();

                            if (affectedRows > 0)
                            {
                                lblActionMessage.ForeColor =
                                    System.Drawing.Color.DarkGreen;

                                lblActionMessage.Text =
                                    requestID + " marked as Fulfilled.";
                            }
                            else
                            {
                                lblActionMessage.ForeColor =
                                    System.Drawing.Color.DarkRed;

                                lblActionMessage.Text =
                                    "Request could not be updated. It may already be fulfilled or cancelled.";
                            }
                        }
                    }

                    BindRequests();
                }
                catch (Exception ex)
                {
                    lblActionMessage.ForeColor =
                        System.Drawing.Color.DarkRed;

                    lblActionMessage.Text =
                        "Error updating request: " + ex.Message;
                }
            }
        }
    }
}
