
using System;
using System.Data.SqlClient;
using System.Web.UI;

namespace WebApplication1
{
    public partial class Donation_Eligibility : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                // Check donor login
                if (Session["User"] == null ||
                    Session["Role"] == null ||
                    Session["Role"].ToString() != "Donor")
                {
                    Response.Redirect("~/Login.aspx", false);
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }

                LoadEligibilityDetails();
            }
        }

        private void LoadEligibilityDetails()
        {
            string connectionString =
                @"Data Source=(LocalDB)\MSSQLLocalDB;
                  AttachDbFilename=|DataDirectory|\BloodConnect.mdf;
                  Integrated Security=True";

            string email = Session["User"].ToString();

            try
            {
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // STEP 1: Get logged-in donor details
                    int donorId = 0;
                    DateTime? profileLastDonationDate = null;
                    DateTime? dateOfBirth = null;

                    string donorQuery = @"
                        SELECT TOP 1
                            D.Id,
                            D.LastDonationDate,
                            D.DateOfBirth
                        FROM Donor D
                        INNER JOIN Users U ON D.UserId = U.Id
                        WHERE U.Email = @Email
                        AND U.Role = 'Donor'
                        ORDER BY D.Id DESC";

                    using (SqlCommand cmd = new SqlCommand(donorQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@Email", email);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                donorId = Convert.ToInt32(reader["Id"]);

                                if (reader["LastDonationDate"] != DBNull.Value)
                                {
                                    profileLastDonationDate =
                                        Convert.ToDateTime(reader["LastDonationDate"]);
                                }

                                if (reader["DateOfBirth"] != DBNull.Value)
                                {
                                    dateOfBirth =
                                        Convert.ToDateTime(reader["DateOfBirth"]);
                                }
                            }
                        }
                    }

                    // STEP 1.5: Calculate donor age
                    if (dateOfBirth != null)
                    {
                        DateTime dob = dateOfBirth.Value;
                        DateTime today = DateTime.Today;

                        int age = today.Year - dob.Year;

                        if (dob.Date > today.AddYears(-age))
                        {
                            age--;
                        }

                        if (age >= 18)
                        {
                            lblAgeStatus.Text =
                                "Age requirement met (" + age + " years old).";
                        }
                        else
                        {
                            lblAgeStatus.Text =
                                "Minimum age requirement not met (" +
                                age + " years old).";
                        }
                    }
                    else
                    {
                        lblAgeStatus.Text =
                            "Date of birth not available. Please update your profile.";
                    }

                    // Donor profile not found
                    if (donorId == 0)
                    {
                        lblEligibilityStatus.Text = "Donor profile not found";
                        lblLastDonation.Text = "--";
                        lblNextEligible.Text = "--";
                        lblDaysUntilEligible.Text = "--";

                        lblTotalDonations.Text = "0";
                        lblLivesImpacted.Text = "0";
                        lblEmergencyResponses.Text = "0";

                        lblJourneyDonation.Text =
                            "Donor profile not found.";

                        lblJourneyRecovery.Text =
                            "Recovery period cannot be calculated.";

                        lblJourneyEligibility.Text =
                            "Please consult donation center staff.";

                        lblCtaMessage.Text =
                            "No donation record found. Please contact donation center staff to confirm your eligibility.";

                        lblWaitIntervalStatus.Text =
                            "No donor donation record available. Please consult staff.";

                        lblAgeStatus.Text = "Donor profile not found.";

                        return;
                    }

                    // STEP 2: Get completed donation count and latest date
                    int totalDonations = 0;
                    DateTime? lastDonationDate = null;

                    string donationQuery = @"
                        SELECT
                            COUNT(*) AS TotalDonations,
                            MAX(DonationDate) AS LastDonationDate
                        FROM Donation
                        WHERE DonorId = @DonorId
                        AND DonationStatus = 'Complete'";

                    using (SqlCommand cmd = new SqlCommand(donationQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@DonorId", donorId);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                totalDonations =
                                    Convert.ToInt32(reader["TotalDonations"]);

                                if (reader["LastDonationDate"] != DBNull.Value)
                                {
                                    lastDonationDate =
                                        Convert.ToDateTime(reader["LastDonationDate"]);
                                }
                            }
                        }
                    }

                    // Use Donor table date if no completed donation
                    // is available in Donation history.
                    if (lastDonationDate == null)
                    {
                        lastDonationDate = profileLastDonationDate;
                    }

                    // STEP 3: Display total donations
                    lblTotalDonations.Text = totalDonations.ToString();

                    // Project estimate: 3 lives impacted per donation
                    int livesImpacted = totalDonations * 3;
                    lblLivesImpacted.Text = livesImpacted.ToString();

                    // STEP 4: Count emergency responses by this donor
                    string responseQuery = @"
                        SELECT COUNT(*)
                        FROM RequestResponse
                        WHERE DonorId = @DonorId";

                    using (SqlCommand cmd = new SqlCommand(responseQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@DonorId", donorId);

                        int emergencyResponses =
                            Convert.ToInt32(cmd.ExecuteScalar());

                        lblEmergencyResponses.Text =
                            emergencyResponses.ToString();
                    }

                    // STEP 5: Calculate eligibility dates
                    if (lastDonationDate == null)
                    {
                        lblLastDonation.Text = "No record";
                        lblNextEligible.Text = "Not available";
                        lblDaysUntilEligible.Text = "--";
                        lblEligibilityStatus.Text = "No donation record";

                        lblJourneyDonation.Text =
                            "No completed donation record found.";

                        lblJourneyRecovery.Text =
                            "Recovery period cannot be calculated.";

                        lblJourneyEligibility.Text =
                            "Please consult donation center staff for eligibility.";

                        lblCtaMessage.Text =
                            "No donation record found. Please contact donation center staff to confirm your eligibility.";

                        lblWaitIntervalStatus.Text =
                            "No donation date recorded. Please confirm with donation center staff.";
                    }
                    else
                    {
                        DateTime lastDate = lastDonationDate.Value.Date;

                        // Project estimate: 90 days
                        DateTime nextEligibleDate = lastDate.AddDays(90);

                        DateTime today = DateTime.Today;

                        lblLastDonation.Text =
                            lastDate.ToString("dd MMM yyyy");

                        lblNextEligible.Text =
                            nextEligibleDate.ToString("dd MMM yyyy");

                        int daysRemaining =
                            (nextEligibleDate - today).Days;

                        // Journey: Last Donation
                        lblJourneyDonation.Text =
                            "Your last recorded donation was on " +
                            lastDate.ToString("dd MMM yyyy") + ".";

                        if (daysRemaining > 0)
                        {
                            // Waiting period is not over
                            lblDaysUntilEligible.Text =
                                daysRemaining.ToString();

                            lblEligibilityStatus.Text =
                                "WAITING PERIOD";

                            // Journey: Recovery
                            lblJourneyRecovery.Text =
                                "Estimated recovery period: " +
                                daysRemaining + " days remaining.";

                            // Journey: Eligibility
                            lblJourneyEligibility.Text =
                                "Estimated waiting period ends on " +
                                nextEligibleDate.ToString("dd MMM yyyy") + ".";

                            // CTA Message
                            lblCtaMessage.Text =
                                "Your estimated waiting period is not over yet. You can explore donation camps and check again after " +
                                nextEligibleDate.ToString("dd MMM yyyy") + ".";

                            // Readiness Checklist
                            lblWaitIntervalStatus.Text =
                                "Estimated waiting period: " +
                                daysRemaining + " days remaining.";
                        }
                        else
                        {
                            // Estimated waiting period has passed
                            lblDaysUntilEligible.Text = "0";

                            lblEligibilityStatus.Text =
                                "WAITING PERIOD PASSED";

                            // Journey: Recovery
                            lblJourneyRecovery.Text =
                                "The project's estimated 90-day waiting period has passed.";

                            // Journey: Eligibility
                            lblJourneyEligibility.Text =
                                "You may check donation opportunities; medical staff will confirm eligibility.";

                            // CTA Message
                            lblCtaMessage.Text =
                                "Your project's estimated waiting period has passed. Explore donation camps; medical staff will confirm your final eligibility.";

                            // Readiness Checklist
                            lblWaitIntervalStatus.Text =
                                "Estimated 90-day interval has passed. Medical staff must confirm eligibility.";
                        }
                    }
                }
            }
            catch (Exception)
            {
                lblEligibilityStatus.Text = "Unable to load data";
                lblLastDonation.Text = "--";
                lblNextEligible.Text = "--";
                lblDaysUntilEligible.Text = "--";

                lblTotalDonations.Text = "0";
                lblLivesImpacted.Text = "0";
                lblEmergencyResponses.Text = "0";

                lblJourneyDonation.Text =
                    "Unable to load donation information.";

                lblJourneyRecovery.Text =
                    "Unable to calculate recovery period.";

                lblJourneyEligibility.Text =
                    "Please try again later.";

                lblCtaMessage.Text =
                    "Unable to check eligibility right now. Please try again later.";

                lblWaitIntervalStatus.Text =
                    "Unable to check donation interval. Please try again later.";

                lblAgeStatus.Text =
                    "Unable to check age requirement.";
            }
        }
    }
}
