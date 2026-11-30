
using System;
using System.Data;
using System.Data.SqlClient;

namespace WebApplication1
{
    public partial class CampDetails : System.Web.UI.Page
    {
        string connectionString =
            @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\BloodConnect.mdf;Integrated Security=True";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                int campId;

                if (int.TryParse(Request.QueryString["CampId"], out campId))
                {
                    LoadCampDetails(campId);
                }
                else
                {
                    lblMessage.Text = "Invalid Camp ID.";
                    btnBookTop.Enabled = false;
                    btnBookBottom.Enabled = false;
                }
            }
        }

        private void LoadCampDetails(int campId)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    string query = @"
                        SELECT CampId, CampName, Description,
                               OrganizerName, HospitalName,
                               Address, City, State,
                               CampDate, StartTime, EndTime,
                               ContactNumber, CampStatus
                        FROM DonationCamp
                        WHERE CampId = @CampId";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@CampId", campId);

                        con.Open();

                        using (SqlDataReader dr = cmd.ExecuteReader())
                        {
                            if (dr.Read())
                            {
                                lblCampName.Text = dr["CampName"].ToString();

                                lblCampStatus.Text = dr["CampStatus"].ToString();



                                lblDescription.Text = dr["Description"] == DBNull.Value
    ? "No description available."
    : dr["Description"].ToString();

                                lblOrganizer.Text =
                                    dr["OrganizerName"].ToString();

                                lblCampDate.Text =
                                    Convert.ToDateTime(dr["CampDate"])
                                    .ToString("dd MMM yyyy");

                                string startTime = "";
                                string endTime = "";

                                if (dr["StartTime"] != DBNull.Value)
                                {
                                    startTime =
                                        DateTime.Today.Add(
                                            (TimeSpan)dr["StartTime"])
                                        .ToString("hh:mm tt");
                                }

                                if (dr["EndTime"] != DBNull.Value)
                                {
                                    endTime =
                                        DateTime.Today.Add(
                                            (TimeSpan)dr["EndTime"])
                                        .ToString("hh:mm tt");
                                }

                                lblCampTime.Text =
                                    startTime + " - " + endTime;
                                lblCampLocation.Text =
                                    dr["Address"].ToString() + ", " +
                                    dr["City"].ToString() + ", " +
                                    dr["State"].ToString();

                                // Dynamic Map
                                string fullAddress = lblCampLocation.Text;

                                string mapLocation = Uri.EscapeDataString(fullAddress);

                                lnkDirections.NavigateUrl =
                                    "https://www.google.com/maps/dir/?api=1&destination=" + mapLocation;

                                lnkOpenMap.NavigateUrl =
                                    "https://www.google.com/maps/search/?api=1&query=" + mapLocation;

                                campMap.Attributes["src"] =
                                    "https://www.google.com/maps?q=" + mapLocation + "&output=embed";

                                // Organizer Box
                                lblOrganizerBox.Text = dr["OrganizerName"].ToString();

                                // Hospital Name
                                lblHospitalName.Text = dr["HospitalName"] == DBNull.Value
                                    ? "Hospital information not available"
                                    : dr["HospitalName"].ToString();

                                // Contact Number
                                lblContactNumber.Text = dr["ContactNumber"] == DBNull.Value
                                    ? "Contact number not available"
                                    : dr["ContactNumber"].ToString();

                            }
                            else
                            {
                                lblMessage.Text = "Camp not found.";
                                btnBookTop.Enabled = false;
                                btnBookBottom.Enabled = false;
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

        protected void btnBookTop_Click(object sender, EventArgs e)
        {
            Response.Redirect("BookDonationSlot.aspx?CampId=" + Request.QueryString["CampId"]);
        }

        protected void btnBookBottom_Click(object sender, EventArgs e)
        {
            Response.Redirect("BookDonationSlot.aspx?CampId=" + Request.QueryString["CampId"]);
        }

        protected void btnShare_Click(object sender, EventArgs e)
        {
            lblMessage.Text = "Camp details are ready to share.";
        }
    }
}
