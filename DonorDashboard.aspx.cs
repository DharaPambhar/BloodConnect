
using System;
using System.Data;
using System.Data.SqlClient;

namespace WebApplication1
{
    public partial class DonorDashboard : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["User"] == null || Session["Role"] == null ||
                Session["Role"].ToString() != "Donor")
            {
                Response.Redirect("Login.aspx");
                return;
            }

            if (!IsPostBack)
            {
                lblDonorName.Text = Session["FirstName"] != null
                    ? Session["FirstName"].ToString()
                    : "Donor";

                LoadDashboardData();
                LoadDonationEligibility();
                LoadEmergencyRequests();
                LoadYourImpact();
                LoadRecentActivity();
            }
        }

        // DATABASE CONNECTION
        private string GetConnectionString()
        {
            return @"Data Source=(LocalDB)\MSSQLLocalDB;
                     AttachDbFilename=|DataDirectory|\BloodConnect.mdf;
                     Integrated Security=True";
        }

        // LOAD DASHBOARD STATISTICS
        private void LoadDashboardData()
        {
            string query = @"
                SELECT TOP 1
                    D.Id AS DonorId,

                    (SELECT COUNT(*)
                     FROM Donation
                     WHERE DonorId = D.Id
                     AND DonationStatus = 'Completed')
                    AS TotalDonations,

                    (SELECT ISNULL(SUM(UnitsDonated), 0) * 3
                     FROM Donation
                     WHERE DonorId = D.Id
                     AND DonationStatus = 'Completed')
                    AS LivesImpacted,

                    (SELECT COUNT(*)
                     FROM RequestResponse
                     WHERE DonorId = D.Id)
                    AS EmergencyResponses,

                    COALESCE(
                        (SELECT MAX(DonationDate)
                         FROM Donation
                         WHERE DonorId = D.Id
                         AND DonationStatus = 'Completed'),
                        D.LastDonationDate
                    ) AS LastDonationDate

                FROM Donor D
                INNER JOIN Users U ON D.UserId = U.Id

                WHERE U.Email = @Email
                AND U.Role = 'Donor'

                ORDER BY D.Id DESC";

            using (SqlConnection con =
                new SqlConnection(GetConnectionString()))
            {
                using (SqlCommand cmd =
                    new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue(
                        "@Email", Session["User"].ToString());

                    con.Open();

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            lblTotalDonations.Text =
                                dr["TotalDonations"].ToString();

                            lblLivesImpacted.Text =
                                dr["LivesImpacted"].ToString();

                            lblEmergencyResponses.Text =
                                dr["EmergencyResponses"].ToString();

                            if (dr["LastDonationDate"] != DBNull.Value)
                            {
                                DateTime lastDonation =
                                    Convert.ToDateTime(
                                        dr["LastDonationDate"]);

                                DateTime nextEligible =
                                    lastDonation.AddDays(90);

                                lblNextEligibleDate.Text =
                                    nextEligible.ToString("dd MMM yyyy");
                            }
                            else
                            {
                                lblNextEligibleDate.Text = "N/A";
                            }
                        }
                        else
                        {
                            lblTotalDonations.Text = "0";
                            lblLivesImpacted.Text = "0";
                            lblEmergencyResponses.Text = "0";
                            lblNextEligibleDate.Text = "N/A";
                        }
                    }
                }
            }
        }

        // LOAD DONATION ELIGIBILITY
        private void LoadDonationEligibility()
        {
            string query = @"
                SELECT TOP 1
                    COALESCE(
                        (SELECT MAX(DonationDate)
                         FROM Donation
                         WHERE DonorId = D.Id
                         AND DonationStatus = 'Completed'),
                        D.LastDonationDate
                    ) AS LastDonationDate

                FROM Donor D
                INNER JOIN Users U ON D.UserId = U.Id

                WHERE U.Email = @Email
                AND U.Role = 'Donor'

                ORDER BY D.Id DESC";

            using (SqlConnection con =
                new SqlConnection(GetConnectionString()))
            {
                using (SqlCommand cmd =
                    new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue(
                        "@Email", Session["User"].ToString());

                    con.Open();

                    object result = cmd.ExecuteScalar();

                    if (result != null && result != DBNull.Value)
                    {
                        DateTime lastDonation =
                            Convert.ToDateTime(result);

                        DateTime nextEligible =
                            lastDonation.AddDays(90);

                        lblLastDonationDate.Text =
                            lastDonation.ToString("dd MMM yyyy");

                        lblEligibilityNextDate.Text =
                            nextEligible.ToString("dd MMM yyyy");

                        if (DateTime.Today >= nextEligible.Date)
                        {
                            lblEligibilityStatus.Text =
                                "Eligible to Donate";
                        }
                        else
                        {
                            lblEligibilityStatus.Text =
                                "Not Eligible Yet";
                        }
                    }
                    else
                    {
                        lblLastDonationDate.Text =
                            "No donation recorded";

                        lblEligibilityNextDate.Text = "N/A";

                        lblEligibilityStatus.Text =
                            "Eligible for first donation";
                    }
                }
            }
        }

        // LOAD EMERGENCY REQUESTS
        private void LoadEmergencyRequests()
        {
            string query = @"
                SELECT
                    BR.RequestId,
                    BR.HospitalName,
                    BR.BloodGroup,
                    BR.UnitsRequired,
                    BR.City,
                    BR.RequiredDate,
                    BR.UrgencyLevel

                FROM BloodRequest BR

                INNER JOIN Donor D
                    ON LTRIM(RTRIM(BR.City)) =
                       LTRIM(RTRIM(D.City))

                INNER JOIN Users U
                    ON D.UserId = U.Id

                WHERE U.Email = @Email
                  AND U.Role = 'Donor'
                  AND BR.RequestStatus = 'Open'

                ORDER BY BR.RequiredDate ASC";

            using (SqlConnection con =
                new SqlConnection(GetConnectionString()))
            {
                using (SqlCommand cmd =
                    new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue(
                        "@Email", Session["User"].ToString());

                    using (SqlDataAdapter da =
                        new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();

                        da.Fill(dt);

                        rptEmergencyRequests.DataSource = dt;
                        rptEmergencyRequests.DataBind();

                        lblNoRequests.Visible =
                            (dt.Rows.Count == 0);
                    }
                }
            }
        }

        // LOAD YOUR IMPACT
        private void LoadYourImpact()
        {
            string query = @"
                SELECT
                    ISNULL(SUM(UnitsDonated), 0) AS TotalUnits,
                    COUNT(*) AS TotalDonations

                FROM Donation

                WHERE DonationStatus = 'Completed'

                AND DonorId IN
                (
                    SELECT D.Id
                    FROM Donor D

                    INNER JOIN Users U
                        ON D.UserId = U.Id

                    WHERE U.Email = @Email
                    AND U.Role = 'Donor'
                )";

            using (SqlConnection con =
                new SqlConnection(GetConnectionString()))
            {
                using (SqlCommand cmd =
                    new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue(
                        "@Email", Session["User"].ToString());

                    con.Open();

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            lblImpactUnits.Text =
                                dr["TotalUnits"].ToString();

                            lblImpactDonationCount.Text =
                                dr["TotalDonations"].ToString();
                        }
                    }
                }
            }
        }

        // LOAD RECENT ACTIVITY
        private void LoadRecentActivity()
        {
            string query = @"
                SELECT
                    'Donated Whole Blood' AS ActivityTitle,

                    CONVERT(VARCHAR(11), DonationDate, 106)
                    + ' • ' +
                    ISNULL(
                        NULLIF(HospitalName, ''),
                        'Hospital not specified'
                    ) AS ActivityInfo,

                    CAST(DonationDate AS DATETIME) AS ActivityDate

                FROM Donation

                WHERE DonorId IN
                (
                    SELECT D.Id
                    FROM Donor D
                    INNER JOIN Users U ON D.UserId = U.Id
                    WHERE U.Email = @Email
                    AND U.Role = 'Donor'
                )
                AND DonationStatus = 'Completed'

                UNION ALL

                SELECT
                    'Responded to Emergency' AS ActivityTitle,

                    CONVERT(VARCHAR(11), RR.ResponseDate, 106)
                    + ' • ' +
                    BR.BloodGroup
                    + ' needed urgently' AS ActivityInfo,

                    RR.ResponseDate AS ActivityDate

                FROM RequestResponse RR

                INNER JOIN BloodRequest BR
                    ON RR.RequestId = BR.RequestId

                WHERE RR.DonorId IN
                (
                    SELECT D.Id
                    FROM Donor D
                    INNER JOIN Users U ON D.UserId = U.Id
                    WHERE U.Email = @Email
                    AND U.Role = 'Donor'
                )
                AND RR.ResponseDate IS NOT NULL

                UNION ALL

                SELECT
                    'Profile Created' AS ActivityTitle,

                    CONVERT(VARCHAR(11), U.CreatedAt, 106)
                    AS ActivityInfo,

                    U.CreatedAt AS ActivityDate

                FROM Users U

                WHERE U.Email = @Email
                AND U.Role = 'Donor'
                AND U.CreatedAt IS NOT NULL

                ORDER BY ActivityDate DESC";

            using (SqlConnection con =
                new SqlConnection(GetConnectionString()))
            {
                using (SqlCommand cmd =
                    new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue(
                        "@Email", Session["User"].ToString());

                    using (SqlDataAdapter da =
                        new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();

                        da.Fill(dt);

                        rptRecentActivity.DataSource = dt;
                        rptRecentActivity.DataBind();

                        lblNoActivity.Visible =
                            (dt.Rows.Count == 0);
                    }
                }
            }
        }
    }
}
