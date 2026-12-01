
using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;

namespace WebApplication1
{
    public partial class DonorNotifications : System.Web.UI.Page
    {
        string connectionString =
            @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\BloodConnect.mdf;Integrated Security=True";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["UserId"] == null)
            {
                Response.Redirect("Login.aspx");
                return;
            }

            if (!IsPostBack)
            {
                LoadNotifications();
            }
        }

        // LOAD NOTIFICATIONS FROM DATABASE

        private void LoadNotifications()
        {
            try
            {
                int userId = Convert.ToInt32(Session["UserId"]);

                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    string query = @"
                        SELECT NotificationId, Title, Message,
                               NotificationType, IsRead, CreatedAt
                        FROM Notification
                        WHERE UserId = @UserId";

                    if (!string.IsNullOrWhiteSpace(txtSearch.Text))
                    {
                        query += @" AND (Title LIKE @Search
                                    OR Message LIKE @Search)";
                    }

                    if (ddlDate.SelectedValue == "Today")
                    {
                        query += " AND CAST(CreatedAt AS DATE) = CAST(GETDATE() AS DATE)";
                    }
                    else if (ddlDate.SelectedValue == "Yesterday")
                    {
                        query += " AND CAST(CreatedAt AS DATE) = CAST(DATEADD(DAY, -1, GETDATE()) AS DATE)";
                    }

                    if (ddlSort.SelectedValue == "Oldest")
                    {
                        query += " ORDER BY CreatedAt ASC";
                    }
                    else
                    {
                        query += " ORDER BY CreatedAt DESC";
                    }

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);

                        if (!string.IsNullOrWhiteSpace(txtSearch.Text))
                        {
                            cmd.Parameters.AddWithValue(
                                "@Search", "%" + txtSearch.Text.Trim() + "%");
                        }

                        DataTable dt = new DataTable();

                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            da.Fill(dt);
                        }

                        dt.Columns.Add("DateHeading", typeof(string));

                        foreach (DataRow row in dt.Rows)
                        {
                            if (row["CreatedAt"] == DBNull.Value)
                            {
                                row["DateHeading"] = "Date not available";
                            }
                            else
                            {
                                DateTime date = Convert.ToDateTime(row["CreatedAt"]);

                                if (date.Date == DateTime.Today)
                                {
                                    row["DateHeading"] = "Today";
                                }
                                else if (date.Date == DateTime.Today.AddDays(-1))
                                {
                                    row["DateHeading"] = "Yesterday";
                                }
                                else
                                {
                                    row["DateHeading"] = date.ToString("dd MMM yyyy");
                                }
                            }
                        }

                        rptNotifications.DataSource = dt;
                        rptNotifications.DataBind();

                        lblTotalCount.Text =
                            dt.Rows.Count + " total notifications";

                        lblNoNotifications.Visible = dt.Rows.Count == 0;
                    }
                }
            }
            catch (Exception ex)
            {
                lblMessage.Text = "Error loading notifications: " + ex.Message;
            }
        }

        // MARK ALL NOTIFICATIONS AS READ

        protected void btnMarkAllRead_Click(object sender, EventArgs e)
        {
            try
            {
                int userId = Convert.ToInt32(Session["UserId"]);

                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    string query = @"
                        UPDATE Notification
                        SET IsRead = 1
                        WHERE UserId = @UserId AND IsRead = 0";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);

                        con.Open();
                        cmd.ExecuteNonQuery();
                    }
                }

                lblMessage.Text =
                    "All notifications have been marked as read.";

                LoadNotifications();
            }
            catch (Exception ex)
            {
                lblMessage.Text = "Error: " + ex.Message;
            }
        }

        // SEARCH AND FILTER EVENTS

        protected void txtSearch_TextChanged(object sender, EventArgs e)
        {
            LoadNotifications();
        }

        protected void ddlDate_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadNotifications();
        }

        protected void ddlSort_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadNotifications();
        }

        // READ / UNREAD CSS CLASS

        protected string GetReadClass(object isRead)
        {
            return Convert.ToBoolean(isRead) ? "read" : "unread";
        }

        // NOTIFICATION ICON CSS CLASS

        protected string GetIconClass(object type)
        {
            string notificationType = Convert.ToString(type);

            switch (notificationType)
            {
                case "Emergency":
                    return "emergency-icon";

                case "Donations":
                    return "confirmed-icon";

                case "Camps":
                    return "camp-icon";

                case "Account":
                    return "eligibility-icon";

                default:
                    return "eligibility-icon";
            }
        }

        // NOTIFICATION ICON

        protected string GetNotificationIcon(object type)
        {
            string notificationType = Convert.ToString(type);

            switch (notificationType)
            {
                case "Emergency":
                    return "🛑";

                case "Donations":
                    return "🟢";

                case "Camps":
                    return "🔵";

                case "Account":
                    return "🛡️";

                default:
                    return "🔔";
            }
        }

        // NOTIFICATION BADGE

        protected string GetNotificationBadge(object type)
        {
            string notificationType = Convert.ToString(type);

            if (notificationType == "Emergency")
            {
                return "<span class='badge urgent-badge'>URGENT</span>";
            }
            else if (notificationType == "Donations")
            {
                return "<span class='badge confirmed-badge'>DONATION</span>";
            }

            return "";
        }

        // UNREAD MARKER

        protected string GetUnreadMarker(object isRead)
        {
            if (!Convert.ToBoolean(isRead))
            {
                return "<div class='unread-marker'></div>";
            }

            return "";
        }
    }
}
