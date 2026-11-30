
using System;
using System.Data;
using System.Data.SqlClient;

namespace WebApplication1
{
    public partial class NearbyEmergency : System.Web.UI.Page
    {
        string connectionString =
            @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\BloodConnect.mdf;Integrated Security=True";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindRequests();
            }
        }

        private void BindRequests()
        {
            try
            {
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    string query = @"
                        SELECT
                            B.RequestId,
                            B.BloodGroup,
                            B.UnitsRequired,
                            B.HospitalName,
                            B.City,
                            B.Address,
                            B.RequiredDate,
                            B.UrgencyLevel,
                            B.RequestType,
                            ISNULL(U.FirstName, '') + ' ' +
                            ISNULL(U.LastName, '') AS RequesterName
                        FROM BloodRequest B
                        LEFT JOIN Users U ON B.UserId = U.Id
                        WHERE B.RequestStatus = 'Open'
                        AND (
                            @Search = ''
                            OR ISNULL(B.HospitalName, '') LIKE @Search
                            OR ISNULL(B.City, '') LIKE @Search
                            OR ISNULL(B.Address, '') LIKE @Search
                        )
                        AND (@BloodGroup = '' OR B.BloodGroup = @BloodGroup)
                        AND (@Urgency = '' OR B.UrgencyLevel = @Urgency)
                        AND (@RequestType = '' OR B.RequestType = @RequestType)
                        ORDER BY B.CreatedAt DESC, B.RequestId DESC";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue(
                            "@Search", "%" + txtSearch.Text.Trim() + "%");

                        cmd.Parameters.AddWithValue(
                            "@BloodGroup", ddlBloodGroup.SelectedValue);

                        cmd.Parameters.AddWithValue(
                            "@Urgency", ddlUrgency.SelectedValue);

                        cmd.Parameters.AddWithValue(
                            "@RequestType", ddlRequestType.SelectedValue);

                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            da.Fill(dt);

                            rptRequests.DataSource = dt;
                            rptRequests.DataBind();

                            lblRequestCount.Text =
                                dt.Rows.Count + " ACTIVE REQUESTS";

                            lblNoRequests.Visible = dt.Rows.Count == 0;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                rptRequests.DataSource = null;
                rptRequests.DataBind();

                lblRequestCount.Text = "0 ACTIVE REQUESTS";
                lblNoRequests.Visible = true;
                lblNoRequests.Text = "Error loading requests: " + ex.Message;
            }
        }

        protected void btnApply_Click(object sender, EventArgs e)
        {
            BindRequests();
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            txtSearch.Text = "";

            ddlBloodGroup.SelectedIndex = 0;
            ddlDistance.SelectedIndex = 0;
            ddlUrgency.SelectedIndex = 0;
            ddlRequestType.SelectedIndex = 0;

            BindRequests();
        }
    }
}
