
<%@ Page Language="C#" %>
<%@ Import Namespace="System.Configuration" %>
<%@ Import Namespace="System.Data.SqlClient" %>

<!DOCTYPE html>
<html>
<head runat="server">
    <title>Database Connection Test</title>
</head>
<body>
    <form id="form1" runat="server">
        <h2>BloodConnect Database Test</h2>

        <asp:Label ID="lblResult" runat="server"
            Font-Size="Large"></asp:Label>
    </form>

    <script runat="server">
        protected void Page_Load(object sender, EventArgs e)
        {
            try
            {
                string cs = ConfigurationManager
                    .ConnectionStrings["BloodConnectDB"].ConnectionString;

                using (SqlConnection con = new SqlConnection(cs))
                {
                    con.Open();
                    lblResult.Text = "SUCCESS: Database Connected!";
                    lblResult.ForeColor = System.Drawing.Color.Green;
                }
            }
            catch (Exception ex)
            {
                lblResult.Text = "CONNECTION FAILED: " + ex.Message;
                lblResult.ForeColor = System.Drawing.Color.Red;
            }
        }
    </script>
</body>
</html>
