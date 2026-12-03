
using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace BloodConnect
{
    public partial class Admin_Settings : Page
    {
        private const int SettingsId = 1;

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
            if (Session["User"] == null)
            {
                Response.Redirect("Login.aspx");
                return;
            }

            string role = Convert.ToString(Session["Role"]);

            if (!role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                Response.Redirect("Login.aspx");
                return;
            }

            if (!IsPostBack)
            {
                LoadSettings();
            }
        }

        // LOAD SETTINGS FROM DATABASE
        private void LoadSettings()
        {
            try
            {
                EnsureSettingsRecord();

                using (SqlConnection con = new SqlConnection(ConnectionString))
                {
                    string query = @"
                        SELECT *
                        FROM dbo.AdminSettings
                        WHERE SettingId = @SettingId";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.Add("@SettingId", SqlDbType.Int)
                            .Value = SettingsId;

                        con.Open();

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                txtPlatformName.Text =
                                    Convert.ToString(reader["PlatformName"]);

                                txtContactNumber.Text =
                                    Convert.ToString(reader["ContactNumber"]);

                                txtPlatformEmail.Text =
                                    Convert.ToString(reader["PlatformEmail"]);

                                txtSupportEmail.Text =
                                    Convert.ToString(reader["SupportEmail"]);

                                SetDropDownValue(
                                    ddlLocation,
                                    Convert.ToString(reader["Location"]));

                                SetDropDownValue(
                                    ddlTimeZone,
                                    Convert.ToString(reader["TimeZone"]));

                                SetDropDownValue(
                                    ddlDateFormat,
                                    Convert.ToString(reader["DateFormat"]));

                                SetDropDownValue(
                                    ddlLanguage,
                                    Convert.ToString(reader["Language"]));

                                SetDropDownValue(
                                    ddlDefaultPeriod,
                                    Convert.ToString(reader["DefaultPeriod"]));

                                chkEmergencyRequests.Checked =
                                    Convert.ToBoolean(reader["NotifyEmergencyRequests"]);

                                chkNewDonors.Checked =
                                    Convert.ToBoolean(reader["NotifyNewDonors"]);

                                chkBankRegistration.Checked =
                                    Convert.ToBoolean(reader["NotifyBankRegistration"]);

                                chkWeeklyReports.Checked =
                                    Convert.ToBoolean(reader["NotifyWeeklyReports"]);

                                chkTwoFactor.Checked =
                                    Convert.ToBoolean(reader["TwoFactorEnabled"]);

                                chkAutoBackup.Checked =
                                    Convert.ToBoolean(reader["AutoBackupEnabled"]);

                                chkMaintenanceMode.Checked =
                                    Convert.ToBoolean(reader["MaintenanceMode"]);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowMessage(
                    "Unable to load settings: " + ex.Message,
                    false);
            }
        }

        // CREATE DEFAULT DATABASE RECORD IF IT DOES NOT EXIST
        private void EnsureSettingsRecord()
        {
            using (SqlConnection con = new SqlConnection(ConnectionString))
            {
                string query = @"
                    IF NOT EXISTS
                    (
                        SELECT 1
                        FROM dbo.AdminSettings
                        WHERE SettingId = @SettingId
                    )
                    BEGIN
                        INSERT INTO dbo.AdminSettings
                        (
                            SettingId,
                            PlatformName,
                            ContactNumber,
                            PlatformEmail,
                            SupportEmail,
                            Location,
                            TimeZone,
                            DateFormat,
                            Language,
                            DefaultPeriod,
                            NotifyEmergencyRequests,
                            NotifyNewDonors,
                            NotifyBankRegistration,
                            NotifyWeeklyReports,
                            TwoFactorEnabled,
                            AutoBackupEnabled,
                            MaintenanceMode
                        )
                        VALUES
                        (
                            @SettingId,
                            @PlatformName,
                            @ContactNumber,
                            @PlatformEmail,
                            @SupportEmail,
                            @Location,
                            @TimeZone,
                            @DateFormat,
                            @Language,
                            @DefaultPeriod,
                            1, 1, 1, 0, 1, 1, 0
                        )
                    END";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@SettingId", SqlDbType.Int)
                        .Value = SettingsId;

                    cmd.Parameters.Add("@PlatformName", SqlDbType.NVarChar, 100)
                        .Value = "BloodConnect";

                    cmd.Parameters.Add("@ContactNumber", SqlDbType.NVarChar, 50)
                        .Value = "+91 98765 43210";

                    cmd.Parameters.Add("@PlatformEmail", SqlDbType.NVarChar, 150)
                        .Value = "admin@bloodconnect.org";

                    cmd.Parameters.Add("@SupportEmail", SqlDbType.NVarChar, 150)
                        .Value = "support@bloodconnect.org";

                    cmd.Parameters.Add("@Location", SqlDbType.NVarChar, 100)
                        .Value = "Ahmedabad";

                    cmd.Parameters.Add("@TimeZone", SqlDbType.NVarChar, 50)
                        .Value = "IST";

                    cmd.Parameters.Add("@DateFormat", SqlDbType.NVarChar, 30)
                        .Value = "dd/MM/yyyy";

                    cmd.Parameters.Add("@Language", SqlDbType.NVarChar, 50)
                        .Value = "English";

                    cmd.Parameters.Add("@DefaultPeriod", SqlDbType.NVarChar, 20)
                        .Value = "30";

                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // SET DROPDOWN VALUE SAFELY
        private void SetDropDownValue(DropDownList list, string value)
        {
            ListItem item = list.Items.FindByValue(value);

            if (item != null)
            {
                list.SelectedValue = value;
            }
        }

        // SAVE ALL SETTINGS TO DATABASE
        protected void btnSaveChanges_Click(object sender, EventArgs e)
        {
            string platformName = txtPlatformName.Text.Trim();
            string contactNumber = txtContactNumber.Text.Trim();
            string platformEmail = txtPlatformEmail.Text.Trim();
            string supportEmail = txtSupportEmail.Text.Trim();

            if (string.IsNullOrWhiteSpace(platformName))
            {
                ShowMessage("Platform Name is required.", false);
                return;
            }

            if (string.IsNullOrWhiteSpace(contactNumber))
            {
                ShowMessage("Contact Number is required.", false);
                return;
            }

            if (!IsValidEmail(platformEmail) || !IsValidEmail(supportEmail))
            {
                ShowMessage(
                    "Please enter valid platform and support email addresses.",
                    false);
                return;
            }

            try
            {
                SaveSettingsToDatabase();

                ShowMessage(
                    "All settings saved successfully to the database.",
                    true);
            }
            catch (Exception ex)
            {
                ShowMessage(
                    "Unable to save settings: " + ex.Message,
                    false);
            }
        }

        private void SaveSettingsToDatabase()
        {
            using (SqlConnection con = new SqlConnection(ConnectionString))
            {
                string query = @"
                    UPDATE dbo.AdminSettings
                    SET
                        PlatformName = @PlatformName,
                        ContactNumber = @ContactNumber,
                        PlatformEmail = @PlatformEmail,
                        SupportEmail = @SupportEmail,
                        Location = @Location,
                        TimeZone = @TimeZone,
                        DateFormat = @DateFormat,
                        Language = @Language,
                        DefaultPeriod = @DefaultPeriod,
                        NotifyEmergencyRequests = @NotifyEmergencyRequests,
                        NotifyNewDonors = @NotifyNewDonors,
                        NotifyBankRegistration = @NotifyBankRegistration,
                        NotifyWeeklyReports = @NotifyWeeklyReports,
                        TwoFactorEnabled = @TwoFactorEnabled,
                        AutoBackupEnabled = @AutoBackupEnabled,
                        MaintenanceMode = @MaintenanceMode
                    WHERE SettingId = @SettingId;

                    IF @@ROWCOUNT = 0
                    BEGIN
                        INSERT INTO dbo.AdminSettings
                        (
                            SettingId,
                            PlatformName,
                            ContactNumber,
                            PlatformEmail,
                            SupportEmail,
                            Location,
                            TimeZone,
                            DateFormat,
                            Language,
                            DefaultPeriod,
                            NotifyEmergencyRequests,
                            NotifyNewDonors,
                            NotifyBankRegistration,
                            NotifyWeeklyReports,
                            TwoFactorEnabled,
                            AutoBackupEnabled,
                            MaintenanceMode
                        )
                        VALUES
                        (
                            @SettingId,
                            @PlatformName,
                            @ContactNumber,
                            @PlatformEmail,
                            @SupportEmail,
                            @Location,
                            @TimeZone,
                            @DateFormat,
                            @Language,
                            @DefaultPeriod,
                            @NotifyEmergencyRequests,
                            @NotifyNewDonors,
                            @NotifyBankRegistration,
                            @NotifyWeeklyReports,
                            @TwoFactorEnabled,
                            @AutoBackupEnabled,
                            @MaintenanceMode
                        )
                    END";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@SettingId", SqlDbType.Int)
                        .Value = SettingsId;

                    cmd.Parameters.Add("@PlatformName", SqlDbType.NVarChar, 100)
                        .Value = txtPlatformName.Text.Trim();

                    cmd.Parameters.Add("@ContactNumber", SqlDbType.NVarChar, 50)
                        .Value = txtContactNumber.Text.Trim();

                    cmd.Parameters.Add("@PlatformEmail", SqlDbType.NVarChar, 150)
                        .Value = txtPlatformEmail.Text.Trim();

                    cmd.Parameters.Add("@SupportEmail", SqlDbType.NVarChar, 150)
                        .Value = txtSupportEmail.Text.Trim();

                    cmd.Parameters.Add("@Location", SqlDbType.NVarChar, 100)
                        .Value = ddlLocation.SelectedValue;

                    cmd.Parameters.Add("@TimeZone", SqlDbType.NVarChar, 50)
                        .Value = ddlTimeZone.SelectedValue;

                    cmd.Parameters.Add("@DateFormat", SqlDbType.NVarChar, 30)
                        .Value = ddlDateFormat.SelectedValue;

                    cmd.Parameters.Add("@Language", SqlDbType.NVarChar, 50)
                        .Value = ddlLanguage.SelectedValue;

                    cmd.Parameters.Add("@DefaultPeriod", SqlDbType.NVarChar, 20)
                        .Value = ddlDefaultPeriod.SelectedValue;

                    cmd.Parameters.Add("@NotifyEmergencyRequests", SqlDbType.Bit)
                        .Value = chkEmergencyRequests.Checked;

                    cmd.Parameters.Add("@NotifyNewDonors", SqlDbType.Bit)
                        .Value = chkNewDonors.Checked;

                    cmd.Parameters.Add("@NotifyBankRegistration", SqlDbType.Bit)
                        .Value = chkBankRegistration.Checked;

                    cmd.Parameters.Add("@NotifyWeeklyReports", SqlDbType.Bit)
                        .Value = chkWeeklyReports.Checked;

                    cmd.Parameters.Add("@TwoFactorEnabled", SqlDbType.Bit)
                        .Value = chkTwoFactor.Checked;

                    cmd.Parameters.Add("@AutoBackupEnabled", SqlDbType.Bit)
                        .Value = chkAutoBackup.Checked;

                    cmd.Parameters.Add("@MaintenanceMode", SqlDbType.Bit)
                        .Value = chkMaintenanceMode.Checked;

                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // BASIC EMAIL VALIDATION
        private bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            try
            {
                var address = new System.Net.Mail.MailAddress(email);
                return address.Address == email;
            }
            catch
            {
                return false;
            }
        }

        // CANCEL UNSAVED CHANGES
        protected void btnCancel_Click(object sender, EventArgs e)
        {
            LoadSettings();
            ShowMessage("Settings reloaded from the database.", true);
        }

        // RESET ALL SETTINGS TO DEFAULT VALUES
        protected void btnResetPreferences_Click(object sender, EventArgs e)
        {
            txtPlatformName.Text = "BloodConnect";
            txtContactNumber.Text = "+91 98765 43210";
            txtPlatformEmail.Text = "admin@bloodconnect.org";
            txtSupportEmail.Text = "support@bloodconnect.org";

            ddlLocation.SelectedValue = "Ahmedabad";
            ddlTimeZone.SelectedValue = "IST";
            ddlDateFormat.SelectedValue = "dd/MM/yyyy";
            ddlLanguage.SelectedValue = "English";
            ddlDefaultPeriod.SelectedValue = "30";

            chkEmergencyRequests.Checked = true;
            chkNewDonors.Checked = true;
            chkBankRegistration.Checked = true;
            chkWeeklyReports.Checked = false;

            chkTwoFactor.Checked = true;
            chkAutoBackup.Checked = true;
            chkMaintenanceMode.Checked = false;

            try
            {
                SaveSettingsToDatabase();

                ShowMessage(
                    "All settings have been reset to default values in the database.",
                    true);
            }
            catch (Exception ex)
            {
                ShowMessage(
                    "Unable to reset settings: " + ex.Message,
                    false);
            }
        }

        // PROFILE ACTIONS - NOT CONNECTED TO A PROFILE TABLE
        protected void btnEditProfile_Click(object sender, EventArgs e)
        {
            ShowMessage(
                "Profile editing is not connected yet. A separate admin profile workflow is required.",
                false);
        }

        protected void btnChangeEmail_Click(object sender, EventArgs e)
        {
            ShowMessage(
                "Email changes require an email verification workflow before updating the admin account.",
                false);
        }

        protected void btnChangePassword_Click(object sender, EventArgs e)
        {
            ShowMessage(
                "Connect this button to a secure Change Password page with current-password verification.",
                false);
        }

        // ACCOUNT DISABLE - SAFE PLACEHOLDER
        protected void btnDisableAccount_Click(object sender, EventArgs e)
        {
            ShowMessage(
                "Account was not disabled. A verified confirmation workflow is required before deactivation.",
                false);
        }

        // SETTINGS TABS
        protected void tabGeneral_Click(object sender, EventArgs e)
        {
            ShowMessage("General settings are displayed below.", true);
        }

        protected void tabAccount_Click(object sender, EventArgs e)
        {
            ShowMessage("Account settings are not yet implemented.", false);
        }

        protected void tabSecurity_Click(object sender, EventArgs e)
        {
            ShowMessage(
                "Security preferences are available below. Password management needs a separate secure workflow.",
                false);
        }

        protected void tabNotifications_Click(object sender, EventArgs e)
        {
            ShowMessage("Notification preferences are displayed below.", true);
        }

        protected void tabSystem_Click(object sender, EventArgs e)
        {
            ShowMessage("System preferences are displayed below.", true);
        }

        protected void tabPrivacy_Click(object sender, EventArgs e)
        {
            ShowMessage("Privacy & Data settings are not yet implemented.", false);
        }

        // DISPLAY MESSAGE
        private void ShowMessage(string message, bool success)
        {
            lblMessage.Text = Server.HtmlEncode(message);
            lblMessage.Style["color"] =
                success ? "#16824f" : "#b91c1c";
        }
    }
}
