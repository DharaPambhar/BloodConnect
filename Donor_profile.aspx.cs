
using System;
using System.Data.SqlClient;

namespace WebApplication1
{
    public partial class Donor_profile : System.Web.UI.Page
    {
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
                LoadDonorProfile();
            }
        }

        private string GetConnectionString()
        {
            return @"Data Source=(LocalDB)\MSSQLLocalDB;
                     AttachDbFilename=|DataDirectory|\BloodConnect.mdf;
                     Integrated Security=True";
        }

        private void LoadDonorProfile()
        {
            string query = @"
                SELECT TOP 1
                    U.FirstName,
                    U.LastName,
                    U.Email,
                    U.CreatedAt AS MemberSince,
                    D.DateOfBirth,
                    D.Gender,
                    COALESCE(D.Phone, U.Phone) AS Phone,
                    D.BloodGroup,
                    COALESCE(D.City, U.City) AS City,
                    D.State,
                    COALESCE(D.Pincode, U.Pincode) AS Pincode,
                    D.LastDonationDate,

                    (SELECT MAX(DonationDate)
                     FROM Donation
                     WHERE DonorId = D.Id
                     AND DonationStatus = 'Completed') AS LatestDonation,

                    (SELECT COUNT(*)
                     FROM Donation
                     WHERE DonorId = D.Id
                     AND DonationStatus = 'Completed') AS TotalDonations,

                    (SELECT ISNULL(SUM(UnitsDonated), 0) * 3
                     FROM Donation
                     WHERE DonorId = D.Id
                     AND DonationStatus = 'Completed') AS LivesImpacted,

                    (SELECT COUNT(*)
                     FROM RequestResponse
                     WHERE DonorId = D.Id) AS EmergencyResponses

                FROM Donor D
                INNER JOIN Users U ON D.UserId = U.Id
                WHERE U.Email = @Email
                AND U.Role = 'Donor'
                ORDER BY D.Id DESC";

            using (SqlConnection con = new SqlConnection(GetConnectionString()))
            {
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue(
                        "@Email", Session["User"].ToString());

                    con.Open();

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            string firstName = GetValue(dr, "FirstName");
                            string lastName = GetValue(dr, "LastName");

                            string fullName =
                                (firstName + " " + lastName).Trim();

                            lblProfileName.Text = fullName;
                            lblPersonalName.Text = fullName;

                            lblEmail.Text = GetValue(dr, "Email");
                            lblPhone.Text = GetValue(dr, "Phone");
                            lblGender.Text = GetValue(dr, "Gender");
                            lblDOB.Text = FormatDate(dr["DateOfBirth"]);

                            lblCity.Text = GetValue(dr, "City");
                            lblState.Text = GetValue(dr, "State");
                            lblPincode.Text = GetValue(dr, "Pincode");

                            lblProfileCity.Text = GetValue(dr, "City");
                            lblProfileState.Text = GetValue(dr, "State");

                            lblMemberSince.Text =
                                FormatMonthYear(dr["MemberSince"]);

                            string bloodGroup =
                                GetValue(dr, "BloodGroup");

                            lblBloodGroup.Text = bloodGroup;
                            lblHeaderBloodGroup.Text = bloodGroup;

                            int totalDonations =
                                Convert.ToInt32(dr["TotalDonations"]);

                            int livesImpacted =
                                Convert.ToInt32(dr["LivesImpacted"]);

                            int emergencyResponses =
                                Convert.ToInt32(dr["EmergencyResponses"]);

                            lblTotalDonations.Text =
                                totalDonations.ToString();

                            lblLivesImpacted.Text =
                                livesImpacted.ToString();

                            lblEmergencyResponses.Text =
                                emergencyResponses.ToString();

                            lblFrequency.Text = totalDonations > 0
                                ? "Donation History Available"
                                : "New Donor";

                            object lastDonation = dr["LatestDonation"];

                            if (lastDonation == DBNull.Value)
                            {
                                lastDonation = dr["LastDonationDate"];
                            }

                            DateTime? lastDonationDate = null;

                            if (lastDonation != DBNull.Value)
                            {
                                lastDonationDate =
                                    Convert.ToDateTime(lastDonation);

                                lblLastDonation.Text =
                                    lastDonationDate.Value.ToString("dd MMM yyyy");
                            }
                            else
                            {
                                lblLastDonation.Text = "No donation recorded";
                            }

                            if (lastDonationDate.HasValue)
                            {
                                DateTime nextEligible =
                                    lastDonationDate.Value.AddDays(90);

                                lblNextEligible.Text =
                                    nextEligible.ToString("dd MMM yyyy");

                                if (DateTime.Today >= nextEligible.Date)
                                {
                                    lblHeaderEligibility.Text =
                                        "✓ Eligible to Donate";

                                    lblEligibilityTitle.Text =
                                        "✓ Eligible to Donate";

                                    lblEligibilityMessage.Text =
                                        "Your project eligibility date has passed. " +
                                        "Please confirm your eligibility with the blood bank.";
                                }
                                else
                                {
                                    lblHeaderEligibility.Text =
                                        "Not Eligible Yet";

                                    lblEligibilityTitle.Text =
                                        "Not Eligible Yet";

                                    lblEligibilityMessage.Text =
                                        "Your next project eligibility date is " +
                                        nextEligible.ToString("dd MMM yyyy") + ".";
                                }
                            }
                            else
                            {
                                lblNextEligible.Text = "N/A";

                                lblHeaderEligibility.Text = "First Donation";

                                lblEligibilityTitle.Text =
                                    "No Previous Donation";

                                lblEligibilityMessage.Text =
                                    "No completed donation is recorded in your profile.";
                            }
                        }
                        else
                        {
                            Response.Write(
                                "Donor profile not found. Please complete your donor registration.");
                        }
                    }
                }
            }
        }

        private string GetValue(SqlDataReader dr, string column)
        {
            if (dr[column] == DBNull.Value)
            {
                return "Not Available";
            }

            string value = dr[column].ToString();

            return string.IsNullOrWhiteSpace(value)
                ? "Not Available"
                : value;
        }

        private string FormatDate(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return "Not Available";
            }

            return Convert.ToDateTime(value).ToString("dd MMM yyyy");
        }

        private string FormatMonthYear(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return "Not Available";
            }

            return Convert.ToDateTime(value).ToString("MMMM yyyy");
        }
    }
}
