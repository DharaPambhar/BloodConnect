
using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI.WebControls;

namespace WebApplication1
{
    public partial class EditProfile : System.Web.UI.Page
    {
        private string connectionString =
            @"Data Source=(LocalDB)\MSSQLLocalDB;
              AttachDbFilename=|DataDirectory|\BloodConnect.mdf;
              Integrated Security=True";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["User"] == null ||
                Session["Role"] == null ||
                Session["Role"].ToString() != "Donor")
            {
                Response.Redirect("Login.aspx");
                return;
            }

            if (!IsPostBack)
            {
                LoadProfile();
            }
        }

        // LOAD EXISTING DONOR PROFILE
        private void LoadProfile()
        {
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                string query = @"
                    SELECT
                        U.FirstName,
                        U.LastName,
                        U.Email,
                        D.DateOfBirth,
                        D.Gender,
                        D.Phone,
                        D.BloodGroup,
                        D.City,
                        D.State,
                        D.Pincode
                    FROM Users U
                    INNER JOIN Donor D ON U.Id = D.UserId
                    WHERE U.Email = @Email
                    AND U.Role = 'Donor'";

                SqlCommand cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue(
                    "@Email", Session["User"].ToString());

                con.Open();

                SqlDataReader reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    txtFullName.Text =
                        (reader["FirstName"].ToString() + " " +
                         reader["LastName"].ToString()).Trim();

                    txtEmail.Text = reader["Email"].ToString();
                    txtPhone.Text = reader["Phone"].ToString();
                    txtCity.Text = reader["City"].ToString();
                    txtState.Text = reader["State"].ToString();
                    txtPincode.Text = reader["Pincode"].ToString();

                    if (reader["DateOfBirth"] != DBNull.Value)
                    {
                        txtDOB.Text = Convert.ToDateTime(
                            reader["DateOfBirth"]).ToString("yyyy-MM-dd");
                    }

                    SetDropdownValue(
                        ddlGender, reader["Gender"].ToString());

                    SetDropdownValue(
                        ddlBloodGroup, reader["BloodGroup"].ToString());
                }
                else
                {
                    lblMessage.Text = "Donor profile not found.";
                }

                reader.Close();
            }
        }

        // SET DROPDOWN VALUE
        private void SetDropdownValue(
            DropDownList ddl, string value)
        {
            ListItem item = ddl.Items.FindByValue(value);

            if (item != null)
            {
                ddl.SelectedValue = value;
            }
        }

        // SAVE UPDATED PROFILE
        protected void btnSave_Click(object sender, EventArgs e)
        {
            lblMessage.Text = "";

            string fullName = txtFullName.Text.Trim();
            string phone = txtPhone.Text.Trim();
            string city = txtCity.Text.Trim();
            string state = txtState.Text.Trim();
            string pincode = txtPincode.Text.Trim();

            // BASIC VALIDATION
            if (fullName == "" || phone == "" ||
                city == "" || state == "" || pincode == "")
            {
                lblMessage.Text = "Please fill all required fields.";
                return;
            }

            if (fullName.Length < 2)
            {
                lblMessage.Text = "Please enter a valid full name.";
                return;
            }

            if (phone.Length != 10 ||
                !long.TryParse(phone, out _))
            {
                lblMessage.Text = "Please enter a valid 10 digit phone number.";
                return;
            }

            if (pincode.Length != 6 ||
                !int.TryParse(pincode, out _))
            {
                lblMessage.Text = "Please enter a valid 6 digit pincode.";
                return;
            }

            // DATE VALIDATION
            DateTime dob;

            if (!DateTime.TryParseExact(
                txtDOB.Text,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out dob))
            {
                lblMessage.Text = "Please select a valid date of birth.";
                return;
            }

            if (dob.Date >= DateTime.Today)
            {
                lblMessage.Text = "Date of birth must be in the past.";
                return;
            }

            // SPLIT FULL NAME
            string[] nameParts = fullName.Split(
                new char[] { ' ' },
                StringSplitOptions.RemoveEmptyEntries);

            string firstName = nameParts[0];
            string lastName = "";

            if (nameParts.Length > 1)
            {
                lastName = string.Join(
                    " ", nameParts, 1, nameParts.Length - 1);
            }

            using (SqlConnection con =
                new SqlConnection(connectionString))
            {
                con.Open();

                SqlTransaction transaction = con.BeginTransaction();

                try
                {
                    // GET DONOR USER ID
                    string idQuery = @"
                        SELECT Id
                        FROM Users
                        WHERE Email = @Email
                        AND Role = 'Donor'";

                    SqlCommand idCmd =
                        new SqlCommand(idQuery, con, transaction);

                    idCmd.Parameters.AddWithValue(
                        "@Email", Session["User"].ToString());

                    object userIdResult = idCmd.ExecuteScalar();

                    if (userIdResult == null)
                    {
                        throw new Exception("Donor user not found.");
                    }

                    int donorUserId =
                        Convert.ToInt32(userIdResult);

                    // UPDATE USERS TABLE
                    string userQuery = @"
                        UPDATE Users
                        SET FirstName = @FirstName,
                            LastName = @LastName,
                            Phone = @Phone,
                            City = @City,
                            Pincode = @Pincode
                        WHERE Id = @UserId
                        AND Role = 'Donor'";

                    SqlCommand userCmd =
                        new SqlCommand(userQuery, con, transaction);

                    userCmd.Parameters.AddWithValue(
                        "@FirstName", firstName);

                    userCmd.Parameters.AddWithValue(
                        "@LastName", lastName);

                    userCmd.Parameters.AddWithValue(
                        "@Phone", phone);

                    userCmd.Parameters.AddWithValue(
                        "@City", city);

                    userCmd.Parameters.AddWithValue(
                        "@Pincode", pincode);

                    userCmd.Parameters.AddWithValue(
                        "@UserId", donorUserId);

                    int userRows = userCmd.ExecuteNonQuery();

                    if (userRows == 0)
                    {
                        throw new Exception("User account not found.");
                    }

                    // UPDATE DONOR TABLE
                    string donorQuery = @"
                        UPDATE Donor
                        SET DateOfBirth = @DOB,
                            Gender = @Gender,
                            Phone = @Phone,
                            BloodGroup = @BloodGroup,
                            City = @City,
                            State = @State,
                            Pincode = @Pincode
                        WHERE UserId = @UserId";

                    SqlCommand donorCmd =
                        new SqlCommand(donorQuery, con, transaction);

                    donorCmd.Parameters.Add(
                        "@DOB", SqlDbType.Date).Value = dob;

                    donorCmd.Parameters.AddWithValue(
                        "@Gender", ddlGender.SelectedValue);

                    donorCmd.Parameters.AddWithValue(
                        "@Phone", phone);

                    donorCmd.Parameters.AddWithValue(
                        "@BloodGroup", ddlBloodGroup.SelectedValue);

                    donorCmd.Parameters.AddWithValue(
                        "@City", city);

                    donorCmd.Parameters.AddWithValue(
                        "@State", state);

                    donorCmd.Parameters.AddWithValue(
                        "@Pincode", pincode);

                    donorCmd.Parameters.AddWithValue(
                        "@UserId", donorUserId);

                    int donorRows = donorCmd.ExecuteNonQuery();

                    if (donorRows == 0)
                    {
                        throw new Exception("Donor record not found.");
                    }

                    // SAVE BOTH TABLES
                    transaction.Commit();

                    lblMessage.Text =
                        "Profile updated successfully.";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();

                    lblMessage.Text =
                        "Profile update failed: " + ex.Message;
                }
            }
        }
    }
}
