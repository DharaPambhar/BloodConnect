
using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Web.UI.HtmlControls;

namespace BloodConnect
{
    public partial class Admin_Donors : Page
    {
        private string ConnectionString =
            @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\BloodConnect.mdf;Integrated Security=True";

        protected void Page_Load(object sender, EventArgs e)
        {
            HtmlAnchor donorLink =
                Master.FindControl("lnkDonors") as HtmlAnchor;

            if (donorLink != null)
                donorLink.Attributes["class"] = "menu-link active";

            if (!IsPostBack)
                BindDonors();
        }

        // LOAD DONORS
        private void BindDonors()
        {
            DataTable source = new DataTable();

            using (SqlConnection con = new SqlConnection(ConnectionString))
            {
                string query = @"
                    SELECT
                        D.Id AS DonorID,
                        U.FirstName + ' ' + U.LastName AS Name,
                        U.Email AS Email,
                        D.BloodGroup AS BloodGroup,
                        ISNULL(D.City, '') AS Location,
                        CASE
                            WHEN D.IsAvailable = 1 THEN 'Available'
                            ELSE 'Unavailable'
                        END AS Availability,
                        'Registered' AS Verification,
                        UPPER(LEFT(U.FirstName, 1) +
                              LEFT(U.LastName, 1)) AS Initials
                    FROM dbo.Donor D
                    INNER JOIN dbo.Users U ON D.UserId = U.Id
                    ORDER BY D.CreatedAt DESC";

                using (SqlDataAdapter da = new SqlDataAdapter(query, con))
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
                    verification == "Registered";

                if (matchSearch && matchBlood &&
                    matchAvailability && matchLocation &&
                    matchVerification)
                {
                    filtered.ImportRow(row);
                }
            }

            gvDonors.DataSource = filtered;
            gvDonors.DataBind();

            lblDonorBadge.Text = filtered.Rows.Count + " donors";
            lblShowingDonors.Text =
                "Showing " + filtered.Rows.Count + " donors";
        }

        protected void FilterDonors_Changed(object sender, EventArgs e)
        {
            lblDonorMessage.Text = "";
            BindDonors();
        }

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

        // ROW DESIGN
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
                        "donor-status verify-pending";
                }
            }
        }

        // DONOR ACTION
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
                case "Available":
                    query = @"
                        UPDATE dbo.Donor
                        SET IsAvailable = 1
                        WHERE Id = @DonorID";
                    break;

                case "Unavailable":
                    query = @"
                        UPDATE dbo.Donor
                        SET IsAvailable = 0
                        WHERE Id = @DonorID";
                    break;

                case "Verify":
                    lblDonorMessage.Text =
                        "Verification cannot be updated because the database does not have a Verification column.";
                    action.SelectedIndex = 0;
                    return;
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
                        ? "Donor availability updated successfully."
                        : "Donor details were not updated.";
                }
            }

            action.SelectedIndex = 0;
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

        // ADD EXISTING USER AS DONOR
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

            try
            {
                using (SqlConnection con =
                    new SqlConnection(ConnectionString))
                {
                    con.Open();

                    // FIND EXISTING USER
                    string userQuery = @"
                        SELECT Id, FirstName, LastName
                        FROM dbo.Users
                        WHERE Email = @Email";

                    int userId = 0;
                    string existingName = "";

                    using (SqlCommand cmd =
                        new SqlCommand(userQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@Email", email);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                userId = Convert.ToInt32(reader["Id"]);

                                existingName =
                                    (reader["FirstName"].ToString() + " " +
                                     reader["LastName"].ToString()).Trim();
                            }
                        }
                    }

                    if (userId == 0)
                    {
                        lblAddMessage.ForeColor =
                            System.Drawing.Color.Firebrick;

                        lblAddMessage.Text =
                            "User not found. Please register this user first.";

                        return;
                    }

                    if (!string.Equals(
                        name, existingName,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        lblAddMessage.ForeColor =
                            System.Drawing.Color.Firebrick;

                        lblAddMessage.Text =
                            "Name does not match the registered user's name.";

                        return;
                    }

                    // CHECK IF USER IS ALREADY A DONOR
                    string checkQuery = @"
                        SELECT COUNT(*)
                        FROM dbo.Donor
                        WHERE UserId = @UserId";

                    using (SqlCommand checkCmd =
                        new SqlCommand(checkQuery, con))
                    {
                        checkCmd.Parameters.AddWithValue("@UserId", userId);

                        int exists =
                            Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (exists > 0)
                        {
                            lblAddMessage.ForeColor =
                                System.Drawing.Color.Firebrick;

                            lblAddMessage.Text =
                                "This user is already registered as a donor.";

                            return;
                        }
                    }

                    // INSERT DONOR PROFILE
                    string insertQuery = @"
                        INSERT INTO dbo.Donor
                        (
                            UserId,
                            BloodGroup,
                            City,
                            IsAvailable,
                            CreatedAt
                        )
                        VALUES
                        (
                            @UserId,
                            @BloodGroup,
                            @City,
                            @IsAvailable,
                            @CreatedAt
                        )";

                    using (SqlCommand cmd =
                        new SqlCommand(insertQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);

                        cmd.Parameters.AddWithValue(
                            "@BloodGroup", ddlNewBlood.SelectedValue);

                        cmd.Parameters.AddWithValue("@City", location);

                        cmd.Parameters.AddWithValue(
                            "@IsAvailable",
                            ddlNewAvailability.SelectedValue == "Available");

                        cmd.Parameters.AddWithValue(
                            "@CreatedAt", DateTime.Now);

                        cmd.ExecuteNonQuery();
                    }
                }

                txtDonorName.Text = "";
                txtDonorEmail.Text = "";
                txtDonorLocation.Text = "";

                pnlAddDonor.Visible = false;

                lblDonorMessage.Text =
                    "Donor added successfully.";

                lblAddMessage.Text = "";

                BindDonors();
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
