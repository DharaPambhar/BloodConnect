
using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Web.UI.HtmlControls;

namespace BloodConnect
{
    public partial class Admin_Donors : Page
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
            // Keep Donors active in Admin sidebar
            HtmlAnchor donorLink =
                Master.FindControl("lnkDonors") as HtmlAnchor;

            if (donorLink != null)
                donorLink.Attributes["class"] = "menu-link active";

            if (!IsPostBack)
            {
                BindDonors();
            }
        }

        // LOAD DONORS FROM SQL DATABASE
        private void BindDonors()
        {
            DataTable source = new DataTable();

            using (SqlConnection con =
                new SqlConnection(ConnectionString))
            {
                string query = @"
                    SELECT DonorID, Name, Email, BloodGroup,
                           Location, Availability, Verification, Initials
                    FROM dbo.AdminDonors
                    ORDER BY CreatedAt DESC";

                using (SqlDataAdapter da =
                    new SqlDataAdapter(query, con))
                {
                    da.Fill(source);
                }
            }

            DataTable filtered = source.Clone();

            string search = txtDonorSearch.Text.Trim().ToLower();
            string blood = ddlBloodFilter.SelectedValue;
            string availability = ddlAvailabilityFilter.SelectedValue;
            string location = ddlLocationFilter.SelectedValue;
            string verification = ddlVerificationFilter.SelectedValue;

            foreach (DataRow row in source.Rows)
            {
                bool matchSearch =
                    search == "" ||
                    row["Name"].ToString().ToLower().Contains(search) ||
                    row["Email"].ToString().ToLower().Contains(search) ||
                    row["DonorID"].ToString().ToLower().Contains(search);

                bool matchBlood =
                    blood == "ALL" ||
                    row["BloodGroup"].ToString() == blood;

                bool matchAvailability =
                    availability == "ALL" ||
                    row["Availability"].ToString() == availability;

                bool matchLocation =
                    location == "ALL" ||
                    row["Location"].ToString() == location;

                bool matchVerification =
                    verification == "ALL" ||
                    row["Verification"].ToString() == verification;

                if (matchSearch && matchBlood &&
                    matchAvailability && matchLocation &&
                    matchVerification)
                {
                    filtered.ImportRow(row);
                }
            }

            gvDonors.DataSource = filtered;
            gvDonors.DataBind();

            lblDonorBadge.Text =
                filtered.Rows.Count + " donors";

            lblShowingDonors.Text =
                "Showing " + filtered.Rows.Count + " donors";
        }

        // SEARCH AND FILTER
        protected void FilterDonors_Changed(object sender, EventArgs e)
        {
            lblDonorMessage.Text = "";
            BindDonors();
        }

        // CLEAR ALL FILTERS
        private void ClearFilters()
        {
            txtDonorSearch.Text = "";

            ddlBloodFilter.SelectedValue = "ALL";
            ddlAvailabilityFilter.SelectedValue = "ALL";
            ddlLocationFilter.SelectedValue = "ALL";
            ddlVerificationFilter.SelectedValue = "ALL";
        }

        protected void btnRefreshDonors_Click(object sender, EventArgs e)
        {
            ClearFilters();

            lblDonorMessage.Text = "";

            BindDonors();
        }

        protected void btnClearFilters_Click(object sender, EventArgs e)
        {
            ClearFilters();
            BindDonors();
        }

        protected void btnMoreFilters_Click(object sender, EventArgs e)
        {
            pnlMoreFilters.Visible = !pnlMoreFilters.Visible;
        }

        // DONOR ROW DESIGN
        protected void gvDonors_RowDataBound(
            object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                Label availability =
                    e.Row.FindControl("lblAvailability") as Label;

                Label verification =
                    e.Row.FindControl("lblVerification") as Label;

                if (availability != null)
                {
                    availability.CssClass =
                        availability.Text == "Available"
                        ? "donor-status availability-yes"
                        : "donor-status availability-no";
                }

                if (verification != null)
                {
                    verification.CssClass =
                        verification.Text == "Verified"
                        ? "donor-status verify-yes"
                        : "donor-status verify-pending";
                }
            }
        }

        // INDIVIDUAL DONOR ACTION
        protected void ddlDonorAction_SelectedIndexChanged(
            object sender, EventArgs e)
        {
            DropDownList action = sender as DropDownList;

            if (action == null || action.SelectedValue == "")
                return;

            GridViewRow gridRow =
                action.NamingContainer as GridViewRow;

            if (gridRow == null)
                return;

            string donorID =
                gvDonors.DataKeys[gridRow.RowIndex].Value.ToString();

            string query = "";

            switch (action.SelectedValue)
            {
                case "Verify":
                    query = @"
                        UPDATE dbo.AdminDonors
                        SET Verification = 'Verified'
                        WHERE DonorID = @DonorID";
                    break;

                case "Available":
                    query = @"
                        UPDATE dbo.AdminDonors
                        SET Availability = 'Available'
                        WHERE DonorID = @DonorID";
                    break;

                case "Unavailable":
                    query = @"
                        UPDATE dbo.AdminDonors
                        SET Availability = 'Unavailable'
                        WHERE DonorID = @DonorID";
                    break;
            }

            if (query != "")
            {
                using (SqlConnection con =
                    new SqlConnection(ConnectionString))
                using (SqlCommand cmd =
                    new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@DonorID", donorID);

                    con.Open();

                    int result = cmd.ExecuteNonQuery();

                    lblDonorMessage.Text = result > 0
                        ? "Donor details updated successfully."
                        : "Donor details were not updated.";
                }
            }

            BindDonors();
        }

        // SHOW ADD DONOR PANEL
        protected void btnAddDonor_Click(object sender, EventArgs e)
        {
            pnlAddDonor.Visible = true;
            lblAddMessage.Text = "";
        }

        // CANCEL ADD DONOR
        protected void btnCancelDonor_Click(object sender, EventArgs e)
        {
            pnlAddDonor.Visible = false;
            lblAddMessage.Text = "";
        }

        // SAVE NEW DONOR IN SQL DATABASE
        protected void btnSaveDonor_Click(object sender, EventArgs e)
        {
            string name = txtDonorName.Text.Trim();
            string email = txtDonorEmail.Text.Trim();
            string location = txtDonorLocation.Text.Trim();

            if (name == "" || email == "" || location == "")
            {
                lblAddMessage.ForeColor =
                    System.Drawing.Color.Firebrick;

                lblAddMessage.Text =
                    "Please fill in the name, email and location.";

                return;
            }

            if (name.Length > 100 ||
                email.Length > 150 ||
                location.Length > 100)
            {
                lblAddMessage.ForeColor =
                    System.Drawing.Color.Firebrick;

                lblAddMessage.Text =
                    "One or more fields exceed the allowed length.";

                return;
            }

            string initials = string.Join("",
                name.Split(
                    new[] { ' ' },
                    StringSplitOptions.RemoveEmptyEntries)
                    .Take(2)
                    .Select(part => part.Substring(0, 1).ToUpper()));

            if (initials == "")
            {
                lblAddMessage.ForeColor =
                    System.Drawing.Color.Firebrick;

                lblAddMessage.Text = "Enter a valid donor name.";

                return;
            }

            try
            {
                using (SqlConnection con =
                    new SqlConnection(ConnectionString))
                {
                    con.Open();

                    // CHECK EMAIL ALREADY EXISTS
                    string checkQuery = @"
                        SELECT COUNT(*)
                        FROM dbo.AdminDonors
                        WHERE Email = @Email";

                    using (SqlCommand checkCmd =
                        new SqlCommand(checkQuery, con))
                    {
                        checkCmd.Parameters.AddWithValue("@Email", email);

                        int exists =
                            Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (exists > 0)
                        {
                            lblAddMessage.ForeColor =
                                System.Drawing.Color.Firebrick;

                            lblAddMessage.Text =
                                "This email already exists.";

                            return;
                        }
                    }

                    // GENERATE DONOR ID
                    string idQuery = @"
                        SELECT ISNULL(
                            MAX(TRY_CONVERT(INT,
                            SUBSTRING(DonorID, 5, 20))), 8822) + 1
                        FROM dbo.AdminDonors
                        WHERE DonorID LIKE 'DON-%'";

                    int nextNumber;

                    using (SqlCommand idCmd =
                        new SqlCommand(idQuery, con))
                    {
                        nextNumber =
                            Convert.ToInt32(idCmd.ExecuteScalar());
                    }

                    string donorID = "DON-" + nextNumber;

                    // INSERT DONOR
                    string insertQuery = @"
                        INSERT INTO dbo.AdminDonors
                        (
                            DonorID,
                            Name,
                            Email,
                            BloodGroup,
                            Location,
                            Availability,
                            Verification,
                            Initials
                        )
                        VALUES
                        (
                            @DonorID,
                            @Name,
                            @Email,
                            @BloodGroup,
                            @Location,
                            @Availability,
                            @Verification,
                            @Initials
                        )";

                    using (SqlCommand cmd =
                        new SqlCommand(insertQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@DonorID", donorID);
                        cmd.Parameters.AddWithValue("@Name", name);
                        cmd.Parameters.AddWithValue("@Email", email);

                        cmd.Parameters.AddWithValue(
                            "@BloodGroup", ddlNewBlood.SelectedValue);

                        cmd.Parameters.AddWithValue("@Location", location);

                        cmd.Parameters.AddWithValue(
                            "@Availability",
                            ddlNewAvailability.SelectedValue);

                        cmd.Parameters.AddWithValue(
                            "@Verification", "Pending");

                        cmd.Parameters.AddWithValue("@Initials", initials);

                        cmd.ExecuteNonQuery();
                    }
                }

                // CLEAR FORM
                txtDonorName.Text = "";
                txtDonorEmail.Text = "";
                txtDonorLocation.Text = "";

                pnlAddDonor.Visible = false;

                lblDonorMessage.Text =
                    "Donor added successfully. Verification is pending.";

                lblAddMessage.Text = "";

                BindDonors();
            }
            catch (SqlException ex)
            {
                lblAddMessage.ForeColor =
                    System.Drawing.Color.Firebrick;

                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    lblAddMessage.Text =
                        "This donor email or ID already exists.";
                }
                else
                {
                    lblAddMessage.Text =
                        "Database error: " + ex.Message;
                }
            }
            catch (Exception ex)
            {
                lblAddMessage.ForeColor =
                    System.Drawing.Color.Firebrick;

                lblAddMessage.Text =
                    "Error: " + ex.Message;
            }
        }
    }
}
