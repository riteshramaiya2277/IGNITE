using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE
{
    public partial class WebForm1 : System.Web.UI.Page
    {
        // Connection string read from Web.config
        private string connectionString = ConfigurationManager.ConnectionStrings["IGNITEConnection"].ConnectionString;

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);
        }

        protected void btnLoad_Click(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Simple query to test the connection and show the tables
                    string query = "SELECT name FROM sys.tables";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable table = new DataTable();
                        adapter.Fill(table);

                        gvData.DataSource = table;
                        gvData.DataBind();

                        lblStatus.Text = "Connected. Tables found: " + table.Rows.Count;
                    }
                }
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Connection failed: " + ex.Message;
            }
        }
    }
}
