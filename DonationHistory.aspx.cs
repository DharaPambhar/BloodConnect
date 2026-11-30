
using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;

namespace WebApplication1
{
    public partial class DonationHistory : System.Web.UI.Page
    {
        string connectionString =
            @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\BloodConnect.mdf;Integrated Security=True";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadDonationHistoryPage();
            }
        }

        // Load all page information
        private void LoadDonationHistoryPage()
        {
            if (Session["UserId"] == null)
            {
                lblBookingMessage.Text = "Please login as a donor first.";
                return;
            }

            int donorId = GetDonorId();

            if (donorId == 0)
            {
                lblBookingMessage.Text = "Donor record not found.";
                return;
            }

            LoadStatistics(donorId);
            LoadUpcomingAppointment(donorId);
            LoadDonationRecords(donorId);
        }

        // Get Donor ID using logged-in User ID
        private int GetDonorId()
        {
            int userId = Convert.ToInt32(Session["UserId"]);

            using (SqlConnection con =
                   new SqlConnection(connectionString))
            {
                string query =
                    "SELECT Id FROM Donor WHERE UserId = @UserId";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@UserId", SqlDbType.Int).Value =
                        userId;

                    con.Open();

                    object result = cmd.ExecuteScalar();

                    if (result != null && result != DBNull.Value)
                    {
                        return Convert.ToInt32(result);
                    }
                }
            }

            return 0;
        }

        // Dynamic Statistics
        private void LoadStatistics(int donorId)
        {
            using (SqlConnection con =
                   new SqlConnection(connectionString))
            {
                string query = @"
                    SELECT
                        COUNT(*) AS TotalDonations,

                        SUM(CASE
                            WHEN YEAR(DonationDate) = YEAR(GETDATE())
                            THEN 1 ELSE 0
                        END) AS ThisYear,

                        MAX(DonationDate) AS LastDonation

                    FROM Donation
                    WHERE DonorId = @DonorId
                    AND DonationStatus = 'Completed'";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@DonorId", SqlDbType.Int).Value =
                        donorId;

                    con.Open();

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            int total = Convert.ToInt32(dr["TotalDonations"]);

                            int thisYear = dr["ThisYear"] == DBNull.Value
                                ? 0
                                : Convert.ToInt32(dr["ThisYear"]);

                            lblTotalDonations.Text = total.ToString();

                            lblThisYear.Text = thisYear.ToString();

                            lblLivesImpacted.Text = (total * 3).ToString();

                            if (dr["LastDonation"] != DBNull.Value)
                            {
                                DateTime lastDate =
                                    Convert.ToDateTime(dr["LastDonation"]);

                                lblLastDonation.Text =
                                    lastDate.ToString("dd MMM yyyy");
                            }
                            else
                            {
                                lblLastDonation.Text = "N/A";
                            }
                        }
                    }
                }
            }
        }

        // Dynamic Upcoming Appointment
        private void LoadUpcomingAppointment(int donorId)
        {
            using (SqlConnection con =
                   new SqlConnection(connectionString))
            {
                string query = @"
                    SELECT TOP 1
                        A.AppointmentId,
                        A.CampId,
                        A.AppointmentDate,
                        A.AppointmentTime,
                        A.AppointmentStatus,
                        C.CampName,
                        C.Address,
                        C.City

                    FROM Appointment A

                    LEFT JOIN DonationCamp C
                        ON A.CampId = C.CampId

                    WHERE A.DonorId = @DonorId
                    AND A.AppointmentStatus IN ('Pending', 'Scheduled')
                    AND A.AppointmentDate >= CAST(GETDATE() AS DATE)

                    ORDER BY A.AppointmentDate, A.AppointmentTime";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@DonorId", SqlDbType.Int).Value =
                        donorId;

                    con.Open();

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            lblUpcomingCamp.Text =
                                dr["CampName"] == DBNull.Value
                                ? "Hospital / Blood Bank Appointment"
                                : dr["CampName"].ToString();

                            lblUpcomingStatus.Text =
                                dr["AppointmentStatus"].ToString().ToUpper();

                            lblUpcomingStatus.Visible = true;

                            DateTime appointmentDate =
                                Convert.ToDateTime(dr["AppointmentDate"]);

                            lblUpcomingDate.Text =
                                appointmentDate.ToString("dd MMMM yyyy");

                            if (dr["AppointmentTime"] != DBNull.Value)
                            {
                                TimeSpan time =
                                    (TimeSpan)dr["AppointmentTime"];

                                lblUpcomingTime.Text =
                                    DateTime.Today.Add(time).ToString("hh:mm tt");
                            }
                            else
                            {
                                lblUpcomingTime.Text = "Time not available";
                            }

                            string address =
                                dr["Address"] == DBNull.Value
                                ? ""
                                : dr["Address"].ToString();

                            string city =
                                dr["City"] == DBNull.Value
                                ? ""
                                : dr["City"].ToString();

                            lblUpcomingLocation.Text =
                                !string.IsNullOrWhiteSpace(address)
                                ? address + ", " + city
                                : (!string.IsNullOrWhiteSpace(city)
                                    ? city
                                    : "Location not available");

                            ViewState["UpcomingAppointmentId"] =
                                Convert.ToInt32(dr["AppointmentId"]);

                            ViewState["UpcomingCampId"] =
                                dr["CampId"] == DBNull.Value
                                ? 0
                                : Convert.ToInt32(dr["CampId"]);

                            btnCancelBooking.Enabled = true;
                            btnUpcomingDetails.Enabled = true;
                        }
                        else
                        {
                            lblUpcomingCamp.Text =
                                "No Upcoming Appointment";

                            lblUpcomingStatus.Visible = false;

                            lblUpcomingDate.Text = "";
                            lblUpcomingTime.Text = "";
                            lblUpcomingLocation.Text = "";

                            btnCancelBooking.Enabled = false;
                            btnUpcomingDetails.Enabled = false;

                            ViewState["UpcomingAppointmentId"] = null;
                            ViewState["UpcomingCampId"] = null;
                        }
                    }
                }
            }
        }

        // Dynamic Donation History with Search and Year Filter
        private void LoadDonationRecords(int donorId)
        {
            using (SqlConnection con =
                   new SqlConnection(connectionString))
            {
                string query = @"
                    SELECT
                        DonationId,
                        DonationDate,
                        UnitsDonated,
                        HospitalName,
                        City,
                        BloodGroup,
                        DonationStatus

                    FROM Donation

                    WHERE DonorId = @DonorId
                    AND DonationStatus = 'Completed'";

                if (!string.IsNullOrWhiteSpace(txtSearch.Text))
                {
                    query += @"
                        AND (
                            HospitalName LIKE @Search
                            OR City LIKE @Search
                            OR BloodGroup LIKE @Search
                            OR CAST(DonationId AS NVARCHAR(20)) LIKE @Search
                        )";
                }

                if (!string.IsNullOrWhiteSpace(ddlYear.SelectedValue))
                {
                    query +=
                        " AND YEAR(DonationDate) = @Year";
                }

                query += " ORDER BY DonationDate DESC";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@DonorId", SqlDbType.Int).Value =
                        donorId;

                    if (!string.IsNullOrWhiteSpace(txtSearch.Text))
                    {
                        cmd.Parameters.Add("@Search", SqlDbType.NVarChar)
                            .Value = "%" + txtSearch.Text.Trim() + "%";
                    }

                    if (!string.IsNullOrWhiteSpace(ddlYear.SelectedValue))
                    {
                        cmd.Parameters.Add("@Year", SqlDbType.Int).Value =
                            Convert.ToInt32(ddlYear.SelectedValue);
                    }

                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();

                        da.Fill(dt);

                        rptDonationHistory.DataSource = dt;
                        rptDonationHistory.DataBind();
                    }
                }
            }
        }

        protected void btnFilter_Click(object sender, EventArgs e)
        {
            if (Session["UserId"] == null)
            {
                lblBookingMessage.Text = "Please login first.";
                return;
            }

            int donorId = GetDonorId();

            if (donorId != 0)
            {
                LoadDonationRecords(donorId);
            }
        }

        // Cancel Upcoming Appointment
        protected void btnCancelBooking_Click(object sender, EventArgs e)
        {
            if (Session["UserId"] == null ||
                ViewState["UpcomingAppointmentId"] == null)
            {
                lblBookingMessage.Text =
                    "No upcoming appointment found.";

                return;
            }

            int donorId = GetDonorId();

            int appointmentId =
                Convert.ToInt32(ViewState["UpcomingAppointmentId"]);

            using (SqlConnection con =
                   new SqlConnection(connectionString))
            {
                string query = @"
                    UPDATE Appointment

                    SET AppointmentStatus = 'Cancelled'

                    WHERE AppointmentId = @AppointmentId
                    AND DonorId = @DonorId
                    AND AppointmentStatus IN ('Pending', 'Scheduled')";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@AppointmentId", SqlDbType.Int)
                        .Value = appointmentId;

                    cmd.Parameters.Add("@DonorId", SqlDbType.Int)
                        .Value = donorId;

                    con.Open();

                    int rows = cmd.ExecuteNonQuery();

                    if (rows > 0)
                    {
                        lblBookingMessage.Text =
                            "Your upcoming donation booking has been cancelled.";
                    }
                    else
                    {
                        lblBookingMessage.Text =
                            "Unable to cancel this appointment.";
                    }
                }
            }

            LoadUpcomingAppointment(donorId);
        }

        // View Upcoming Appointment Details
        protected void btnUpcomingDetails_Click(object sender, EventArgs e)
        {
            if (ViewState["UpcomingCampId"] != null &&
                Convert.ToInt32(ViewState["UpcomingCampId"]) > 0)
            {
                Response.Redirect(
                    "CampDetails.aspx?CampId=" +
                    ViewState["UpcomingCampId"]);
            }
            else
            {
                lblBookingMessage.Text =
                    "Camp details are not available for this appointment.";
            }
        }
    }
}
