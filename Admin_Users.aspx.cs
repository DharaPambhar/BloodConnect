
using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace BloodConnect
{
    public partial class Admin_Users : Page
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
            if (!IsPostBack)
            {
                BindUsers();
            }
        }

        // LOAD USERS FROM SQL DATABASE
        private void BindUsers()
        {
            DataTable source = new DataTable();

            using (SqlConnection con = new SqlConnection(ConnectionString))
            {
                string query = @"SELECT UserID, Name, Email, Phone,
                                 Role, BloodGroup, Location, Status, Initials
                                 FROM dbo.AdminUsers
                                 ORDER BY CreatedAt DESC";

                using (SqlDataAdapter da = new SqlDataAdapter(query, con))
                {
                    da.Fill(source);
                }
            }

            DataTable filtered = source.Clone();

            string search = txtSearch.Text.Trim().ToLower();
            string role = ddlRole.SelectedValue;
            string status = ddlStatus.SelectedValue;

            foreach (DataRow row in source.Rows)
            {
                bool matchesSearch =
                    search == "" ||
                    row["Name"].ToString().ToLower().Contains(search) ||
                    row["Email"].ToString().ToLower().Contains(search) ||
                    row["Phone"].ToString().ToLower().Contains(search) ||
                    row["UserID"].ToString().ToLower().Contains(search);

                bool matchesRole =
                    role == "ALL" || row["Role"].ToString() == role;

                bool matchesStatus =
                    status == "ALL" || row["Status"].ToString() == status;

                if (matchesSearch && matchesRole && matchesStatus)
                {
                    filtered.ImportRow(row);
                }
            }

            gvUsers.DataSource = filtered;
            gvUsers.DataBind();

            lblUserCount.Text = filtered.Rows.Count.ToString();

            UpdateSelectedCount();
        }

        // SEARCH AND FILTER
        protected void Filter_Changed(object sender, EventArgs e)
        {
            lblMessage.Text = "";
            BindUsers();
        }

        // REFRESH
        protected void btnRefresh_Click(object sender, EventArgs e)
        {
            txtSearch.Text = "";
            ddlRole.SelectedValue = "ALL";
            ddlStatus.SelectedValue = "ALL";

            lblMessage.Text = "";

            BindUsers();
        }

        // CHECKBOX SELECTION
        protected void chkSelect_CheckedChanged(object sender, EventArgs e)
        {
            UpdateSelectedCount();
        }

        private void UpdateSelectedCount()
        {
            int selected = 0;

            foreach (GridViewRow row in gvUsers.Rows)
            {
                CheckBox checkBox =
                    row.FindControl("chkSelect") as CheckBox;

                if (checkBox != null && checkBox.Checked)
                {
                    selected++;
                }
            }

            lblSelected.Text = selected + " selected";
        }

        // VERIFY BUTTON
        protected void btnVerify_Click(object sender, EventArgs e)
        {
            UpdateSelectedUsers("Verify");
        }

        // SUSPEND BUTTON
        protected void btnSuspend_Click(object sender, EventArgs e)
        {
            UpdateSelectedUsers("Suspend");
        }

        // BULK UPDATE IN DATABASE
        private void UpdateSelectedUsers(string action)
        {
            int updated = 0;

            using (SqlConnection con = new SqlConnection(ConnectionString))
            {
                con.Open();

                foreach (GridViewRow row in gvUsers.Rows)
                {
                    CheckBox checkBox =
                        row.FindControl("chkSelect") as CheckBox;

                    if (checkBox != null && checkBox.Checked)
                    {
                        string userID =
                            gvUsers.DataKeys[row.RowIndex].Value.ToString();

                        string query = "";

                        if (action == "Verify")
                        {
                            query = @"UPDATE dbo.AdminUsers
                                      SET Status = 'Active'
                                      WHERE UserID = @UserID
                                      AND Status = 'Pending'";
                        }
                        else if (action == "Suspend")
                        {
                            query = @"UPDATE dbo.AdminUsers
                                      SET Status = 'Suspended'
                                      WHERE UserID = @UserID
                                      AND Status <> 'Suspended'";
                        }

                        using (SqlCommand cmd = new SqlCommand(query, con))
                        {
                            cmd.Parameters.AddWithValue("@UserID", userID);

                            updated += cmd.ExecuteNonQuery();
                        }
                    }
                }
            }

            lblMessage.Text = updated > 0
                ? updated + " user(s) updated successfully."
                : "Select applicable users to perform this action.";

            BindUsers();
        }

        // INDIVIDUAL USER ACTION
        protected void ddlAction_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddl = sender as DropDownList;

            if (ddl == null || ddl.SelectedValue == "")
                return;

            GridViewRow row = ddl.NamingContainer as GridViewRow;

            if (row == null)
                return;

            string userID =
                gvUsers.DataKeys[row.RowIndex].Value.ToString();

            string query = "";

            switch (ddl.SelectedValue)
            {
                case "Verify":
                    query = @"UPDATE dbo.AdminUsers
                              SET Status = 'Active'
                              WHERE UserID = @UserID
                              AND Status = 'Pending'";
                    break;

                case "Suspend":
                    query = @"UPDATE dbo.AdminUsers
                              SET Status = 'Suspended'
                              WHERE UserID = @UserID";
                    break;

                case "Activate":
                    query = @"UPDATE dbo.AdminUsers
                              SET Status = 'Active'
                              WHERE UserID = @UserID";
                    break;
            }

            if (query != "")
            {
                using (SqlConnection con = new SqlConnection(ConnectionString))
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@UserID", userID);

                    con.Open();

                    int result = cmd.ExecuteNonQuery();

                    lblMessage.Text = result > 0
                        ? "User status updated successfully."
                        : "User status was not changed.";
                }
            }

            BindUsers();
        }

        // ROLE AND STATUS DESIGN
        protected void gvUsers_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                Label roleLabel =
                    e.Row.FindControl("lblRoleBadge") as Label;

                Label statusLabel =
                    e.Row.FindControl("lblStatus") as Label;

                if (roleLabel != null)
                {
                    roleLabel.CssClass =
                        roleLabel.Text == "DONOR"
                        ? "role-badge role-donor"
                        : "role-badge role-seeker";
                }

                if (statusLabel != null)
                {
                    switch (statusLabel.Text)
                    {
                        case "Active":
                            statusLabel.CssClass =
                                "status-badge status-active";
                            break;

                        case "Pending":
                            statusLabel.CssClass =
                                "status-badge status-pending";
                            break;

                        case "Suspended":
                            statusLabel.CssClass =
                                "status-badge status-suspended";
                            break;
                    }
                }
            }
        }

        // SHOW ADD USER PANEL
        protected void btnAddUser_Click(object sender, EventArgs e)
        {
            pnlAddUser.Visible = true;
            lblFormMessage.Text = "";
        }

        // CANCEL ADD USER
        protected void btnCancelAdd_Click(object sender, EventArgs e)
        {
            pnlAddUser.Visible = false;
            lblFormMessage.Text = "";
        }

        // SAVE NEW USER IN SQL DATABASE
        protected void btnSaveUser_Click(object sender, EventArgs e)
        {
            string name = txtName.Text.Trim();
            string email = txtEmail.Text.Trim();
            string phone = txtPhone.Text.Trim();
            string location = txtLocation.Text.Trim();

            if (name == "" || email == "" ||
                phone == "" || location == "")
            {
                lblFormMessage.ForeColor =
                    System.Drawing.Color.Firebrick;

                lblFormMessage.Text =
                    "Please fill in all user fields.";

                return;
            }

            if (name.Length > 100 || email.Length > 150 ||
                phone.Length > 30 || location.Length > 100)
            {
                lblFormMessage.ForeColor =
                    System.Drawing.Color.Firebrick;

                lblFormMessage.Text =
                    "One or more fields exceed the allowed length.";

                return;
            }

            string initials = string.Join("", name
                .Split(new[] { ' ' },
                StringSplitOptions.RemoveEmptyEntries)
                .Take(2)
                .Select(part => part.Substring(0, 1).ToUpper()));

            if (initials == "")
            {
                lblFormMessage.ForeColor =
                    System.Drawing.Color.Firebrick;

                lblFormMessage.Text = "Enter a valid name.";

                return;
            }

            try
            {
                using (SqlConnection con =
                    new SqlConnection(ConnectionString))
                {
                    con.Open();

                    // CHECK DUPLICATE EMAIL
                    string checkQuery =
                        "SELECT COUNT(*) FROM dbo.AdminUsers WHERE Email = @Email";

                    using (SqlCommand checkCmd =
                        new SqlCommand(checkQuery, con))
                    {
                        checkCmd.Parameters.AddWithValue("@Email", email);

                        int exists =
                            Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (exists > 0)
                        {
                            lblFormMessage.ForeColor =
                                System.Drawing.Color.Firebrick;

                            lblFormMessage.Text =
                                "This email already exists.";

                            return;
                        }
                    }

                    // GENERATE USER ID
                    string idQuery = @"
                        SELECT ISNULL(
                            MAX(TRY_CONVERT(INT,
                            SUBSTRING(UserID, 4, 20))), 8891) + 1
                        FROM dbo.AdminUsers
                        WHERE UserID LIKE 'BC-%'";

                    int nextNumber;

                    using (SqlCommand idCmd =
                        new SqlCommand(idQuery, con))
                    {
                        nextNumber =
                            Convert.ToInt32(idCmd.ExecuteScalar());
                    }

                    string userID = "BC-" + nextNumber;

                    // INSERT USER INTO DATABASE
                    string insertQuery = @"
                        INSERT INTO dbo.AdminUsers
                        (UserID, Name, Email, Phone, Role,
                         BloodGroup, Location, Status, Initials)
                        VALUES
                        (@UserID, @Name, @Email, @Phone, @Role,
                         @BloodGroup, @Location, @Status, @Initials)";

                    using (SqlCommand cmd =
                        new SqlCommand(insertQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@UserID", userID);
                        cmd.Parameters.AddWithValue("@Name", name);
                        cmd.Parameters.AddWithValue("@Email", email);
                        cmd.Parameters.AddWithValue("@Phone", phone);
                        cmd.Parameters.AddWithValue(
                            "@Role", ddlNewRole.SelectedValue);

                        cmd.Parameters.AddWithValue(
                            "@BloodGroup", ddlNewBloodGroup.SelectedValue);

                        cmd.Parameters.AddWithValue("@Location", location);
                        cmd.Parameters.AddWithValue("@Status", "Pending");
                        cmd.Parameters.AddWithValue("@Initials", initials);

                        cmd.ExecuteNonQuery();
                    }
                }

                // CLEAR FORM
                txtName.Text = "";
                txtEmail.Text = "";
                txtPhone.Text = "";
                txtLocation.Text = "";

                pnlAddUser.Visible = false;

                lblMessage.Text =
                    "User added successfully with Pending status.";

                lblFormMessage.Text = "";

                BindUsers();
            }
            catch (SqlException ex)
            {
                lblFormMessage.ForeColor =
                    System.Drawing.Color.Firebrick;

                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    lblFormMessage.Text =
                        "This email or User ID already exists.";
                }
                else
                {
                    lblFormMessage.Text =
                        "Database error: " + ex.Message;
                }
            }
            catch (Exception ex)
            {
                lblFormMessage.ForeColor =
                    System.Drawing.Color.Firebrick;

                lblFormMessage.Text =
                    "Error: " + ex.Message;
            }
        }
    }
}
