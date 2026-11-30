
using System;
using System.Data.SqlClient;

namespace WebApplication1
{
    public partial class EmergencyDetails : System.Web.UI.Page
    {
        string connectionString =
            @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\BloodConnect.mdf;Integrated Security=True";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadRequestDetails();
            }
        }

        private void LoadRequestDetails()
        {
            int requestId;

            if (!int.TryParse(Request.QueryString["RequestId"], out requestId))
            {
                lblMessage.Text = "Invalid Request ID.";
                return;
            }

            try
            {
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    string query = @"
                        SELECT
                            RequestId,
                            BloodGroup,
                            UnitsRequired,
                            HospitalName,
                            City,
                            Address,
                            RequiredDate,
                            ContactNumber,
                            UrgencyLevel,
                            RequestType
                        FROM BloodRequest
                        WHERE RequestId = @RequestId";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@RequestId", requestId);

                        con.Open();

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string bloodGroup =
                                    reader["BloodGroup"].ToString();

                                string units =
                                    reader["UnitsRequired"].ToString();

                                string hospitalName =
                                    reader["HospitalName"].ToString();

                                string city =
                                    reader["City"].ToString();

                                string address =
                                    reader["Address"].ToString();

                                string contactNumber =
                                    reader["ContactNumber"].ToString();

                                string urgency =
                                    reader["UrgencyLevel"].ToString();

                                string requestType =
                                    reader["RequestType"].ToString();

                                DateTime requiredDate =
                                    Convert.ToDateTime(reader["RequiredDate"]);

                                string fullAddress = address + ", " + city;

                                // Blood Group
                                lblBloodGroupCircle.Text = bloodGroup;
                                lblBloodGroup.Text = bloodGroup;

                                // Request Information
                                lblBloodGroupInfo.Text = bloodGroup; lblUnits.Text = units;
                                lblRequestType.Text = requestType;
                                lblUrgency.Text = urgency;
                                lblRequiredDate.Text =
                                    requiredDate.ToString("dd MMM yyyy");

                                // Hospital Information
                                lblHospitalName.Text = hospitalName;
                                lblAddress.Text = fullAddress;
                                lblContactNumber.Text = contactNumber;

                                // Hospital Location
                                lblLocationHospitalName.Text = hospitalName;
                                lblLocationAddress.Text = fullAddress;
                                lblLocationContactNumber.Text = contactNumber;

                                // Hero Section
                                lblHeroHospitalName.Text = hospitalName;

                                // Metrics
                                lblMetricUnits.Text = units;
                                lblMetricRequiredDate.Text =
                                    requiredDate.ToString("dd MMM yyyy");
                            }
                            else
                            {
                                lblMessage.Text =
                                    "No emergency request found for this Request ID.";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                lblMessage.Text =
                    "Error loading request details: " + ex.Message;
            }
        }

        protected void btnRespond_Click(object sender, EventArgs e)
        {
            lblMessage.Text =
                "Your response has been recorded. The hospital will contact you for final confirmation.";
        }

        protected void btnNotAvailable_Click(object sender, EventArgs e)
        {
            lblMessage.Text =
                "Thank you for responding. Your availability has been marked as unavailable.";
        }
    }
}
