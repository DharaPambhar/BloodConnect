
using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace BloodConnect
{
    public partial class Admin_Hospitals : System.Web.UI.Page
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
                BindHospitals();
            }
        }

        // LOAD HOSPITALS FROM DATABASE
        private void BindHospitals()
        {
            try
            {
                DataTable dt = new DataTable();

                using (SqlConnection con = new SqlConnection(ConnectionString))
                {
                    string query = @"
                        SELECT HospitalID, HospitalName, HospitalType,
                               Location, Contact, Availability,
                               [Connection], Status
                        FROM dbo.AdminHospitals
                        ORDER BY HospitalID DESC";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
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
                        row["HospitalID"].ToString().IndexOf(
                            search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        row["HospitalName"].ToString().IndexOf(
                            search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        row["Location"].ToString().IndexOf(
                            search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        row["Contact"].ToString().IndexOf(
                            search, StringComparison.OrdinalIgnoreCase) >= 0;

                    bool matchesStatus =
                        selectedStatus == "All" ||
                        row["Status"].ToString().Equals(
                            selectedStatus, StringComparison.OrdinalIgnoreCase);

                    bool matchesType =
                        selectedType == "All" ||
                        row["HospitalType"].ToString().Equals(
                            selectedType, StringComparison.OrdinalIgnoreCase);

                    if (matchesSearch && matchesStatus && matchesType)
                    {
                        filtered.ImportRow(row);
                    }
                }

                gvHospitals.DataSource = filtered;
                gvHospitals.DataBind();

                lblRecordCount.Text =
                    "Showing " + filtered.Rows.Count + " hospitals";
            }
            catch (Exception ex)
            {
                lblRecordCount.Text =
                    "Error loading hospitals: " + ex.Message;
            }
        }

        // SEARCH
        protected void btnSearch_Click(object sender, EventArgs e)
        {
            BindHospitals();
        }

        // CLEAR FILTERS
        protected void btnClear_Click(object sender, EventArgs e)
        {
            txtSearch.Text = "";
            ddlStatus.SelectedValue = "All";
            ddlType.SelectedValue = "All";

            BindHospitals();
        }

        // MORE FILTERS
        protected void btnMoreFilters_Click(object sender, EventArgs e)
        {
            BindHospitals();
            lblRecordCount.Text += " • Filters applied";
        }

        // SHOW ADD HOSPITAL FORM
        protected void btnAddHospital_Click(object sender, EventArgs e)
        {
            pnlAddHospital.Visible = true;
            lblFormMessage.Text = "";
        }

        // CANCEL ADD FORM
        protected void btnCancelAdd_Click(object sender, EventArgs e)
        {
            pnlAddHospital.Visible = false;
            ClearHospitalForm();
        }

        // SAVE HOSPITAL TO DATABASE
        protected void btnSaveHospital_Click(object sender, EventArgs e)
        {
            string name = txtHospitalName.Text.Trim();
            string location = txtLocation.Text.Trim();
            string contact = txtContact.Text.Trim();

            if (name == "" || location == "" || contact == "")
            {
                lblFormMessage.Text =
                    "Please enter the hospital name, location and contact number.";
                return;
            }

            if (contact.Length != 10 || !IsDigitsOnly(contact))
            {
                lblFormMessage.Text =
                    "Enter a valid 10-digit contact number.";
                return;
            }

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
                            string idQuery = @"
                                SELECT ISNULL(
                                    MAX(TRY_CONVERT(INT,
                                        SUBSTRING(HospitalID, 5, 16))), 10126
                                ) + 1
                                FROM dbo.AdminHospitals
                                WITH (UPDLOCK, HOLDLOCK)
                                WHERE HospitalID LIKE 'HSP-%'";

                            using (SqlCommand idCmd =
                                new SqlCommand(idQuery, con, transaction))
                            {
                                newID = "HSP-" +
                                    Convert.ToInt32(idCmd.ExecuteScalar()).ToString();
                            }

                            string insertQuery = @"
                                INSERT INTO dbo.AdminHospitals
                                (
                                    HospitalID,
                                    HospitalName,
                                    HospitalType,
                                    Location,
                                    Contact,
                                    Availability,
                                    [Connection],
                                    Status
                                )
                                VALUES
                                (
                                    @HospitalID,
                                    @HospitalName,
                                    @HospitalType,
                                    @Location,
                                    @Contact,
                                    @Availability,
                                    @Connection,
                                    @Status
                                )";

                            using (SqlCommand cmd =
                                new SqlCommand(insertQuery, con, transaction))
                            {
                                cmd.Parameters.Add("@HospitalID", SqlDbType.NVarChar, 20)
                                    .Value = newID;

                                cmd.Parameters.Add("@HospitalName", SqlDbType.NVarChar, 150)
                                    .Value = name;

                                cmd.Parameters.Add("@HospitalType", SqlDbType.NVarChar, 50)
                                    .Value = ddlNewType.SelectedValue;

                                cmd.Parameters.Add("@Location", SqlDbType.NVarChar, 100)
                                    .Value = location;

                                cmd.Parameters.Add("@Contact", SqlDbType.NVarChar, 30)
                                    .Value = contact;

                                cmd.Parameters.Add("@Availability", SqlDbType.NVarChar, 30)
                                    .Value = ddlAvailability.SelectedValue;

                                cmd.Parameters.Add("@Connection", SqlDbType.NVarChar, 30)
                                    .Value = ddlConnection.SelectedValue;

                                cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 30)
                                    .Value = "Pending";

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

                pnlAddHospital.Visible = false;
                ClearHospitalForm();

                txtSearch.Text = "";
                ddlStatus.SelectedValue = "All";
                ddlType.SelectedValue = "All";

                BindHospitals();

                lblRecordCount.Text =
                    "Hospital added successfully. ID: " + newID;
            }
            catch (Exception ex)
            {
                lblFormMessage.Text =
                    "Unable to save hospital: " + ex.Message;

                pnlAddHospital.Visible = true;
            }
        }

        // CHECK ONLY DIGITS
        private bool IsDigitsOnly(string value)
        {
            foreach (char character in value)
            {
                if (character < '0' || character > '9')
                {
                    return false;
                }
            }

            return true;
        }

        // CLEAR FORM
        private void ClearHospitalForm()
        {
            txtHospitalName.Text = "";
            txtLocation.Text = "";
            txtContact.Text = "";

            ddlNewType.SelectedIndex = 0;
            ddlAvailability.SelectedIndex = 0;
            ddlConnection.SelectedIndex = 0;

            lblFormMessage.Text = "";
        }

        // GRIDVIEW STATUS AND LABEL STYLING
        protected void gvHospitals_RowDataBound(
            object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                Label lblStatus =
                    e.Row.FindControl("lblStatus") as Label;

                Label lblAvailability =
                    e.Row.FindControl("lblAvailability") as Label;

                Label lblConnection =
                    e.Row.FindControl("lblConnection") as Label;

                if (lblStatus != null)
                {
                    if (lblStatus.Text == "Active")
                    {
                        lblStatus.CssClass =
                            "status-badge status-active";
                    }
                    else
                    {
                        lblStatus.CssClass =
                            "status-badge status-pending";
                    }
                }

                if (lblAvailability != null)
                {
                    if (lblAvailability.Text == "Available")
                    {
                        lblAvailability.CssClass = "availability-yes";
                        lblAvailability.Text = "● Available";
                    }
                    else
                    {
                        lblAvailability.CssClass = "availability-no";
                        lblAvailability.Text = "● Not Available";
                    }
                }

                if (lblConnection != null)
                {
                    if (lblConnection.Text == "Connected")
                    {
                        lblConnection.CssClass = "connection-yes";
                    }
                    else
                    {
                        lblConnection.CssClass = "connection-no";
                    }
                }
            }
        }

        // VIEW HOSPITAL DETAILS FROM DATABASE
        protected void btnAction_Click(object sender, EventArgs e)
        {
            Button button = sender as Button;

            if (button == null)
                return;

            string hospitalID = button.CommandArgument;

            try
            {
                using (SqlConnection con = new SqlConnection(ConnectionString))
                {
                    string query = @"
                        SELECT HospitalName, HospitalID, Location,
                               Contact, Status, HospitalType,
                               Availability, [Connection]
                        FROM dbo.AdminHospitals
                        WHERE HospitalID = @HospitalID";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.Add("@HospitalID", SqlDbType.NVarChar, 20)
                            .Value = hospitalID;

                        con.Open();

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                lblRecordCount.Text =
                                    "Selected: " + reader["HospitalName"] +
                                    " (" + reader["HospitalID"] + "), " +
                                    reader["Location"] +
                                    ", Contact: " + reader["Contact"] +
                                    ", Type: " + reader["HospitalType"] +
                                    ", Availability: " + reader["Availability"] +
                                    ", Connection: " + reader["Connection"] +
                                    ", Status: " + reader["Status"];
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                lblRecordCount.Text =
                    "Unable to view hospital: " + ex.Message;
            }
        }
    }
}
