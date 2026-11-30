
using System;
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
            }
        }

        private void LoadDashboardData()
        {
            string connectionString =
                @"Data Source=(LocalDB)\MSSQLLocalDB;
                  AttachDbFilename=|DataDirectory|\BloodConnect.mdf;
                  Integrated Security=True";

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
                new SqlConnection(connectionString))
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
    }
}
