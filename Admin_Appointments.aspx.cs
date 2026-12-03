
using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;

namespace BloodConnect
{
    public partial class Admin_Appointments : Page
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
            SetActiveMenu();

            if (!IsPostBack)
            {
                BindAppointments();
            }
        }

        private void SetActiveMenu()
        {
            if (Master == null)
                return;

            HtmlAnchor appointmentsLink =
                Master.FindControl("lnkAppointments") as HtmlAnchor;

            if (appointmentsLink != null)
            {
                appointmentsLink.Attributes["class"] = "menu-link active";
            }
        }

        private DataTable GetAppointmentTable()
        {
            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(ConnectionString))
            {
                string query = @"
                    SELECT AppointmentID, DonorName, BloodGroup,
                           DonorDetail, Facility, AppointmentDate,
                           AppointmentTime, Status
                    FROM dbo.AdminAppointments
                    ORDER BY AppointmentDate DESC, AppointmentID DESC";

                using (SqlCommand cmd = new SqlCommand(query, con))
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }

            return dt;
        }

        private void BindAppointments()
        {
            try
            {
                DataTable source = GetAppointmentTable();
                DataTable filtered = source.Clone();

                string searchText = txtSearch.Text.Trim();
                string selectedStatus = ddlStatusFilter.SelectedValue;
                string selectedDate = ddlDateFilter.SelectedValue;
                string selectedFacility = ddlFacilityFilter.SelectedValue;

                DateTime today = DateTime.Today;

                foreach (DataRow row in source.Rows)
                {
                    bool matchesSearch = true;
                    bool matchesStatus = true;
                    bool matchesDate = true;
                    bool matchesFacility = true;

                    if (!string.IsNullOrWhiteSpace(searchText))
                    {
                        string appointmentID =
                            Convert.ToString(row["AppointmentID"]);

                        string donorName =
                            Convert.ToString(row["DonorName"]);

                        string donorDetail =
                            Convert.ToString(row["DonorDetail"]);

                        string facility =
                            Convert.ToString(row["Facility"]);

                        matchesSearch =
                            appointmentID.IndexOf(searchText,
                                StringComparison.OrdinalIgnoreCase) >= 0
                            || donorName.IndexOf(searchText,
                                StringComparison.OrdinalIgnoreCase) >= 0
                            || donorDetail.IndexOf(searchText,
                                StringComparison.OrdinalIgnoreCase) >= 0
                            || facility.IndexOf(searchText,
                                StringComparison.OrdinalIgnoreCase) >= 0;
                    }

                    if (selectedStatus != "All")
                    {
                        matchesStatus =
                            Convert.ToString(row["Status"]) == selectedStatus;
                    }

                    DateTime appointmentDate =
                        Convert.ToDateTime(row["AppointmentDate"]).Date;

                    if (selectedDate == "Today")
                    {
                        matchesDate = appointmentDate == today;
                    }
                    else if (selectedDate == "Yesterday")
                    {
                        matchesDate = appointmentDate == today.AddDays(-1);
                    }
                    else if (selectedDate == "Last7Days")
                    {
                        matchesDate =
                            appointmentDate <= today &&
                            appointmentDate >= today.AddDays(-6);
                    }

                    if (selectedFacility != "All")
                    {
                        matchesFacility =
                            Convert.ToString(row["Facility"]) == selectedFacility;
                    }

                    if (matchesSearch && matchesStatus &&
                        matchesDate && matchesFacility)
                    {
                        filtered.ImportRow(row);
                    }
                }

                gvAppointments.DataSource = filtered;
                gvAppointments.DataBind();

                lblResultCount.Text =
                    filtered.Rows.Count + " appointments shown";

                lblPageMessage.Text = "";
            }
            catch (Exception ex)
            {
                lblPageMessage.Text =
                    "Database error: " + ex.Message;

                lblResultCount.Text = "0 appointments shown";
            }
        }

        protected void txtSearch_TextChanged(object sender, EventArgs e)
        {
            BindAppointments();
        }

        protected void FilterChanged(object sender, EventArgs e)
        {
            BindAppointments();
        }

        protected void btnClearFilters_Click(object sender, EventArgs e)
        {
            txtSearch.Text = "";
            ddlStatusFilter.SelectedValue = "All";
            ddlDateFilter.SelectedValue = "All";
            ddlFacilityFilter.SelectedValue = "All";

            pnlMoreFilters.Visible = false;
            lblPageMessage.Text = "";

            BindAppointments();
        }

        protected void btnMoreFilters_Click(object sender, EventArgs e)
        {
            pnlMoreFilters.Visible = !pnlMoreFilters.Visible;
        }

        protected void btnListView_Click(object sender, EventArgs e)
        {
            lblPageMessage.Text =
                "List view selected. Appointments are displayed in the table below.";
        }

        protected void btnCalendarView_Click(object sender, EventArgs e)
        {
            lblPageMessage.Text =
                "Calendar view selected. The appointment list remains available below.";
        }

        protected void btnViewSchedule_Click(object sender, EventArgs e)
        {
            ddlDateFilter.SelectedValue = "Today";
            ddlStatusFilter.SelectedValue = "All";
            ddlFacilityFilter.SelectedValue = "All";
            txtSearch.Text = "";

            BindAppointments();

            lblPageMessage.Text =
                "Showing today's appointment schedule.";
        }

        protected void btnCreateAppointment_Click(object sender, EventArgs e)
        {
            pnlCreateAppointment.Visible = true;
            lblFormMessage.Text = "";
            lblPageMessage.Text = "";
        }

        protected void btnCancelCreate_Click(object sender, EventArgs e)
        {
            pnlCreateAppointment.Visible = false;
            ClearCreateForm();
        }

        private void ClearCreateForm()
        {
            txtDonorName.Text = "";
            ddlBloodGroup.SelectedIndex = 0;
            ddlFacility.SelectedIndex = 0;
            txtAppointmentDate.Text = "";
            txtAppointmentTime.Text = "";
            ddlNewStatus.SelectedIndex = 0;
            lblFormMessage.Text = "";
        }

        protected void btnSaveAppointment_Click(object sender, EventArgs e)
        {
            string donorName = txtDonorName.Text.Trim();
            string bloodGroup = ddlBloodGroup.SelectedValue.Trim();
            string facility = ddlFacility.SelectedValue.Trim();
            string dateText = txtAppointmentDate.Text.Trim();
            string timeText = txtAppointmentTime.Text.Trim();
            string status = ddlNewStatus.SelectedValue;

            if (donorName == "" || bloodGroup == "" ||
                facility == "" || dateText == "" || timeText == "")
            {
                lblFormMessage.Text =
                    "Please fill in all appointment fields.";
                return;
            }

            DateTime appointmentDate;

            if (!DateTime.TryParse(dateText, out appointmentDate))
            {
                lblFormMessage.Text =
                    "Please enter a valid appointment date.";
                return;
            }

            DateTime parsedTime;

            if (!DateTime.TryParse(timeText, out parsedTime))
            {
                lblFormMessage.Text =
                    "Please enter a valid appointment time.";
                return;
            }

            try
            {
                string newID;

                using (SqlConnection con =
                    new SqlConnection(ConnectionString))
                {
                    con.Open();

                    using (SqlTransaction transaction = con.BeginTransaction())
                    {
                        try
                        {
                            int nextNumber = 1;

                            string idQuery = @"
                                SELECT ISNULL(
                                    MAX(TRY_CONVERT(INT,
                                        RIGHT(AppointmentID, 5))), 0) + 1
                                FROM dbo.AdminAppointments
                                WHERE AppointmentID LIKE 'APT-%'";

                            using (SqlCommand idCmd =
                                new SqlCommand(idQuery, con, transaction))
                            {
                                nextNumber =
                                    Convert.ToInt32(idCmd.ExecuteScalar());
                            }

                            newID = "APT-" +
                                DateTime.Today.Year.ToString() + "-" +
                                nextNumber.ToString("D5");

                            string insertQuery = @"
                                INSERT INTO dbo.AdminAppointments
                                (AppointmentID, DonorName, BloodGroup,
                                 DonorDetail, Facility, AppointmentDate,
                                 AppointmentTime, Status)
                                VALUES
                                (@AppointmentID, @DonorName, @BloodGroup,
                                 @DonorDetail, @Facility, @AppointmentDate,
                                 @AppointmentTime, @Status)";

                            using (SqlCommand cmd =
                                new SqlCommand(insertQuery, con, transaction))
                            {
                                cmd.Parameters.AddWithValue(
                                    "@AppointmentID", newID);

                                cmd.Parameters.AddWithValue(
                                    "@DonorName", donorName);

                                cmd.Parameters.AddWithValue(
                                    "@BloodGroup", bloodGroup);

                                cmd.Parameters.AddWithValue(
                                    "@DonorDetail", "New Donor");

                                cmd.Parameters.AddWithValue(
                                    "@Facility", facility);

                                cmd.Parameters.AddWithValue(
                                    "@AppointmentDate", appointmentDate.Date);

                                cmd.Parameters.AddWithValue(
                                    "@AppointmentTime",
                                    parsedTime.ToString("hh:mm tt"));

                                cmd.Parameters.AddWithValue(
                                    "@Status", status);

                                cmd.ExecuteNonQuery();
                            }

                            transaction.Commit();
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }

                pnlCreateAppointment.Visible = false;
                ClearCreateForm();

                ddlStatusFilter.SelectedValue = "All";
                ddlDateFilter.SelectedValue = "All";
                ddlFacilityFilter.SelectedValue = "All";
                txtSearch.Text = "";

                BindAppointments();

                lblPageMessage.Text =
                    "Appointment " + newID +
                    " was saved successfully in database.";
            }
            catch (Exception ex)
            {
                lblFormMessage.Text =
                    "Database error: " + ex.Message;
            }
        }

        protected void gvAppointments_RowCommand(
            object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ViewAppointment")
            {
                string appointmentID = Convert.ToString(e.CommandArgument);

                try
                {
                    using (SqlConnection con =
                        new SqlConnection(ConnectionString))
                    {
                        string query = @"
                            SELECT AppointmentID, DonorName, BloodGroup,
                                   Facility, AppointmentDate,
                                   AppointmentTime, Status
                            FROM dbo.AdminAppointments
                            WHERE AppointmentID = @AppointmentID";

                        using (SqlCommand cmd = new SqlCommand(query, con))
                        {
                            cmd.Parameters.AddWithValue(
                                "@AppointmentID", appointmentID);

                            con.Open();

                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    lblPageMessage.Text =
                                        "Appointment: " +
                                        Convert.ToString(reader["AppointmentID"]) +
                                        " | Donor: " +
                                        Convert.ToString(reader["DonorName"]) +
                                        " | Blood Group: " +
                                        Convert.ToString(reader["BloodGroup"]) +
                                        " | Facility: " +
                                        Convert.ToString(reader["Facility"]) +
                                        " | Date: " +
                                        Convert.ToDateTime(
                                            reader["AppointmentDate"])
                                            .ToString("dd MMM yyyy") +
                                        " | Time: " +
                                        Convert.ToString(reader["AppointmentTime"]) +
                                        " | Status: " +
                                        Convert.ToString(reader["Status"]);
                                }
                                else
                                {
                                    lblPageMessage.Text =
                                        "Appointment details could not be found.";
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    lblPageMessage.Text =
                        "Database error: " + ex.Message;
                }
            }
        }

        protected void gvAppointments_RowDataBound(
            object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                Label lblStatus =
                    e.Row.FindControl("lblStatus") as Label;

                if (lblStatus == null)
                    return;

                string status = lblStatus.Text.Trim();

                switch (status)
                {
                    case "Confirmed":
                        lblStatus.CssClass =
                            "status-badge status-confirmed";
                        break;

                    case "Scheduled":
                        lblStatus.CssClass =
                            "status-badge status-scheduled";
                        break;

                    case "Checked In":
                        lblStatus.CssClass =
                            "status-badge status-checked-in";
                        break;

                    case "Completed":
                        lblStatus.CssClass =
                            "status-badge status-completed";
                        break;

                    case "Cancelled":
                        lblStatus.CssClass =
                            "status-badge status-cancelled";
                        break;

                    case "No Show":
                        lblStatus.CssClass =
                            "status-badge status-no-show";
                        break;

                    default:
                        lblStatus.CssClass = "status-badge";
                        break;
                }
            }
        }
    }
}
