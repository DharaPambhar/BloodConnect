
using BloodConnect;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI.WebControls;

namespace WebApplication1
{
    public delegate void BookingSuccessHandler(string message);
    public partial class BookDonationSlot : System.Web.UI.Page
    {
        string connectionString =
            @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\BloodConnect.mdf;Integrated Security=True";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                // Load Donor Information
                LoadDonorInformation();

                // Load Selected Camp Details
                int campId;

                if (int.TryParse(Request.QueryString["CampId"], out campId))
                {
                    LoadCampDetails(campId);
                }
                else
                {
                    lblMessage.Text = "Invalid Camp ID.";
                }
            }
        }

        // =========================================
        // LOAD LOGGED-IN DONOR INFORMATION
        // =========================================

        private void LoadDonorInformation()
        {
            try
            {
                if (Session["UserId"] == null)
                {
                    lblMessage.Text = "Please login first.";
                    return;
                }

                // Get Logged-in User ID
                int userId = Convert.ToInt32(Session["UserId"]);

                using (SqlConnection con =
                    new SqlConnection(connectionString))
                {
                    string query = @"
                        SELECT
                            U.FirstName,
                            U.LastName,
                            U.Email,
                            D.Id AS DonorId,
                            D.BloodGroup
                        FROM Users U
                        INNER JOIN Donor D
                            ON U.Id = D.UserId
                        WHERE U.Id = @UserId";

                    using (SqlCommand cmd =
                        new SqlCommand(query, con))
                    {
                        cmd.Parameters.Add("@UserId",
                            SqlDbType.Int).Value = userId;

                        con.Open();

                        using (SqlDataReader dr = cmd.ExecuteReader())
                        {
                            if (dr.Read())
                            {
                                string firstName =
                                    dr["FirstName"].ToString();

                                string lastName =
                                    dr["LastName"].ToString();

                                // Donor Name
                                lblDonorName.Text =
                                    (firstName + " " + lastName).Trim();

                                // Donor Email
                                lblDonorEmail.Text =
                                    dr["Email"].ToString();

                                // Blood Group
                                lblDonorBloodGroup.Text =
                                    dr["BloodGroup"] == DBNull.Value
                                    ? "N/A"
                                    : dr["BloodGroup"].ToString();

                                // Donor ID
                                lblDonorId.Text =
                                    "#BC-" + dr["DonorId"].ToString();

                                // Donor Initial
                                lblDonorInitial.Text =
                                    !string.IsNullOrEmpty(firstName)
                                    ? firstName.Substring(0, 1).ToUpper()
                                    : "D";
                            }
                            else
                            {
                                lblDonorName.Text =
                                    "Donor Profile Not Found";

                                lblDonorEmail.Text = "";
                                lblDonorBloodGroup.Text = "N/A";
                                lblDonorId.Text = "N/A";
                                lblDonorInitial.Text = "D";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                lblMessage.Text =
                    "Error loading donor information: " + ex.Message;
            }
        }

        // =========================================
        // LOAD SELECTED CAMP DETAILS
        // =========================================

        private void LoadCampDetails(int campId)
        {
            try
            {
                using (SqlConnection con =
                    new SqlConnection(connectionString))
                {
                    string query = @"
                        SELECT CampName, CampDate, Address,
                               City, State, CampStatus
                        FROM DonationCamp
                        WHERE CampId = @CampId";

                    using (SqlCommand cmd =
                        new SqlCommand(query, con))
                    {
                        cmd.Parameters.Add("@CampId",
                            SqlDbType.Int).Value = campId;

                        con.Open();

                        using (SqlDataReader dr = cmd.ExecuteReader())
                        {
                            if (dr.Read())
                            {
                                // Camp Name
                                lblSelectedCampName.Text =
                                    dr["CampName"].ToString();

                                lblSummaryCampName.Text =
                                    dr["CampName"].ToString();

                                // Camp Status
                                lblBookingCampStatus.Text =
                                    dr["CampStatus"].ToString();

                                // Camp Location
                                lblSelectedCampLocation.Text =
                                    dr["Address"].ToString() + ", " +
                                    dr["City"].ToString() + ", " +
                                    dr["State"].ToString();

                                lblSummaryCampLocation.Text =
                                    lblSelectedCampLocation.Text;

                                // Camp Date
                                DateTime selectedDate =
                                    Convert.ToDateTime(dr["CampDate"]);

                                calDonation.VisibleDate =
                                    new DateTime(
                                        selectedDate.Year,
                                        selectedDate.Month, 1);

                                calDonation.SelectedDate = selectedDate;

                                lblSelectedCampDate.Text =
                                    selectedDate.ToString("dd MMM yyyy");

                                lblSelectedDate.Text =
                                    "Selected Date: " +
                                    selectedDate.ToString(
                                        "dddd, MMMM dd, yyyy");

                                lblSummaryDate.Text =
                                    selectedDate.ToString(
                                        "dddd, MMMM dd, yyyy");
                            }
                            else
                            {
                                lblMessage.Text = "Camp not found.";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                lblMessage.Text =
                    "Error loading camp details: " + ex.Message;
            }
        }

        // =========================================
        // GET LOGGED-IN DONOR ID
        // =========================================

        private int GetDonorId()
        {
            if (Session["UserId"] == null)
            {
                throw new Exception("Please login first.");
            }

            int userId =
                Convert.ToInt32(Session["UserId"]);

            using (SqlConnection con =
                new SqlConnection(connectionString))
            {
                string query =
                    "SELECT Id FROM Donor WHERE UserId = @UserId";

                using (SqlCommand cmd =
                    new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@UserId",
                        SqlDbType.Int).Value = userId;

                    con.Open();

                    object result = cmd.ExecuteScalar();

                    if (result == null ||
                        result == DBNull.Value)
                    {
                        throw new Exception(
                            "Donor profile not found.");
                    }

                    return Convert.ToInt32(result);
                }
            }
        }

        // =========================================
        // CALENDAR DATE SELECTION
        // =========================================

        protected void calDonation_SelectionChanged(
            object sender, EventArgs e)
        {
            DateTime selectedDate =
                calDonation.SelectedDate;

            lblSelectedDate.Text =
                "Selected Date: " +
                selectedDate.ToString(
                    "dddd, MMMM dd, yyyy");

            lblSummaryDate.Text =
                selectedDate.ToString(
                    "dddd, MMMM dd, yyyy");
        }

        // =========================================
        // TIME SLOT SELECTION
        // =========================================

        protected void Slot_Click(
            object sender, EventArgs e)
        {
            Button clickedButton = sender as Button;

            if (clickedButton == null)
                return;

            string selectedSlot =
                clickedButton.CommandArgument;

            btnSlot1.CssClass = "slot-btn";
            btnSlot2.CssClass = "slot-btn";
            btnSlot3.CssClass = "slot-btn";
            btnSlot4.CssClass = "slot-btn";
            btnSlot7.CssClass = "slot-btn";
            btnSlot8.CssClass = "slot-btn";
            btnSlot9.CssClass = "slot-btn";
            btnSlot10.CssClass = "slot-btn";

            clickedButton.CssClass =
                "slot-btn slot-selected";

            lblSelectedSlot.Text =
                "Selected: " + selectedSlot;

            lblSummaryTime.Text = selectedSlot;
        }

        private void HandleBookingSuccess(string message)
        {
            BookingSuccessHandler bookingHandler = ShowBookingMessage;

            bookingHandler += UpdateBookingButton;

            bookingHandler(message);
        }

        private void ShowBookingMessage(string message)
        {
            lblMessage.Text = message;
        }

        private void UpdateBookingButton(string message)
        {
            btnConfirmBooking.Enabled = false;
            btnConfirmBooking.Text = "Booking Confirmed";
        }

        // =========================================
        // CONFIRM BOOKING
        // =========================================

        protected void btnConfirmBooking_Click(
            object sender, EventArgs e)
        {
            try
            {
                // Get Camp ID
                int campId;

                if (!int.TryParse(
                    Request.QueryString["CampId"], out campId))
                {
                    lblMessage.Text = "Invalid Camp ID.";
                    return;
                }

                // Get Donor ID
                int donorId = GetDonorId();

                // Get Selected Date
                DateTime selectedDate =
                    calDonation.SelectedDate;

                if (selectedDate == DateTime.MinValue)
                {
                    lblMessage.Text =
                        "Please select a donation date.";
                    return;
                }

                // Get Selected Time Slot
                string selectedSlot =
                    lblSelectedSlot.Text.Replace(
                        "Selected:", "").Trim();

                string[] slotParts =
                    selectedSlot.Split(
                        new char[] { '-' }, 2);

                if (slotParts.Length != 2)
                {
                    lblMessage.Text =
                        "Please select a time slot.";
                    return;
                }

                // Convert Starting Time
                DateTime startTime =
                    DateTime.ParseExact(
                        slotParts[0].Trim(),
                        "hh:mm tt",
                        CultureInfo.InvariantCulture);

                // Save Appointment
                using (SqlConnection con =
                    new SqlConnection(connectionString))
                {
                    string query = @"
                        INSERT INTO Appointment
                        (
                            DonorId,
                            CampId,
                            AppointmentDate,
                            AppointmentTime,
                            AppointmentType,
                            AppointmentStatus,
                            CreatedAt
                        )
                        VALUES
                        (
                            @DonorId,
                            @CampId,
                            @AppointmentDate,
                            @AppointmentTime,
                            @AppointmentType,
                            @AppointmentStatus,
                            @CreatedAt
                        )";

                    using (SqlCommand cmd =
                        new SqlCommand(query, con))
                    {
                        cmd.Parameters.Add("@DonorId",
                            SqlDbType.Int).Value = donorId;

                        cmd.Parameters.Add("@CampId",
                            SqlDbType.Int).Value = campId;

                        cmd.Parameters.Add("@AppointmentDate",
                            SqlDbType.Date).Value = selectedDate.Date;

                        cmd.Parameters.Add("@AppointmentTime",
                            SqlDbType.Time).Value =
                            startTime.TimeOfDay;

                        cmd.Parameters.Add("@AppointmentType",
                            SqlDbType.NVarChar, 50).Value =
                            "Whole Blood";

                        cmd.Parameters.Add("@AppointmentStatus",
                            SqlDbType.NVarChar, 30).Value =
                            "Pending";

                        cmd.Parameters.Add("@CreatedAt",
                            SqlDbType.DateTime).Value =
                            DateTime.Now;

                        con.Open();

                        cmd.ExecuteNonQuery();
                    }
                }

                HandleBookingSuccess(
     "Your donation appointment has been booked successfully!"
 );
            }
            catch (Exception ex)
            {
                lblMessage.Text =
                    "Booking Error: " + ex.Message;
            }
        }
    }
}
