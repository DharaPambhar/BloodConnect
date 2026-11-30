
using System;
using System.Data;
using System.Data.SqlClient;

namespace WebApplication1
{
    public partial class FindCamps : System.Web.UI.Page
    {
        string connectionString =
            @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\BloodConnect.mdf;Integrated Security=True";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                ddlDistance.SelectedValue = "0";
                ddlAvailability.SelectedValue = "All";

                LoadCamps();
            }
        }

        private void LoadCamps()
        {
            try
            {
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    string query = @"
                        SELECT
                            CampId,
                            CampName,
                            Description,
                            OrganizerName,
                            HospitalName,
                            Address,
                            City,
                            State,
                            CampDate,
                            StartTime,
                            EndTime,
                            ContactNumber,
                            CampStatus
                        FROM DonationCamp
                        WHERE 1 = 1";

                    using (SqlCommand cmd = new SqlCommand())
                    {
                        cmd.Connection = con;

                        // Search Filter

                        if (!string.IsNullOrWhiteSpace(txtSearch.Text))
                        {
                            query += @"
                                AND (
                                    CampName LIKE @Search
                                    OR OrganizerName LIKE @Search
                                    OR HospitalName LIKE @Search
                                    OR Address LIKE @Search
                                    OR City LIKE @Search
                                )";

                            cmd.Parameters.AddWithValue(
                                "@Search",
                                "%" + txtSearch.Text.Trim() + "%"
                            );
                        }

                        // Date Filter

                        if (ddlDate.SelectedValue == "Today")
                        {
                            query += " AND CampDate = @Today";

                            cmd.Parameters.AddWithValue(
                                "@Today",
                                DateTime.Today
                            );
                        }
                        else if (ddlDate.SelectedValue == "Tomorrow")
                        {
                            query += " AND CampDate = @Tomorrow";

                            cmd.Parameters.AddWithValue(
                                "@Tomorrow",
                                DateTime.Today.AddDays(1)
                            );
                        }
                        else if (ddlDate.SelectedValue == "This Week")
                        {
                            query += @"
                                AND CampDate >= @Today
                                AND CampDate < @NextWeek";

                            cmd.Parameters.AddWithValue(
                                "@Today",
                                DateTime.Today
                            );

                            cmd.Parameters.AddWithValue(
                                "@NextWeek",
                                DateTime.Today.AddDays(7)
                            );
                        }

                        query += " ORDER BY CampDate ASC";

                        cmd.CommandText = query;

                        DataTable dt = new DataTable();

                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            con.Open();

                            da.Fill(dt);
                        }

                        rptCamps.DataSource = dt;
                        rptCamps.DataBind();

                        lblFoundCount.Text =
                            dt.Rows.Count + " FOUND";

                        if (dt.Rows.Count == 0)
                        {
                            lblCampMessage.Text =
                                "No donation camps found.";
                        }
                        else
                        {
                            lblCampMessage.Text = "";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                lblCampMessage.Text =
                    "Error loading camps: " + ex.Message;

                lblFoundCount.Text = "0 FOUND";
            }
        }

        // Convert Database Time into AM / PM Format

        protected string FormatCampTime(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return "";
            }

            TimeSpan time;

            if (TimeSpan.TryParse(value.ToString(), out time))
            {
                return DateTime.Today.Add(time).ToString("hh:mm tt");
            }

            return "";
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            txtSearch.Text = "";

            ddlDate.SelectedIndex = 0;
            ddlDistance.SelectedValue = "0";
            ddlCampType.SelectedIndex = 0;
            ddlBloodGroup.SelectedIndex = 0;
            ddlAvailability.SelectedValue = "All";

            LoadCamps();
        }

        protected void btnApply_Click(object sender, EventArgs e)
        {
            LoadCamps();
        }
    }
}
