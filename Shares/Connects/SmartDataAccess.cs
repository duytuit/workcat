using System;
using System.Data;
using Microsoft.Data.SqlClient;

namespace workcat.Shares.Connects
{
    public class SmartDataAccess : IDisposable
    {
        public static string ConnectionString = "SERVER=192.168.207.6\\SQLEXPRESS; Uid=sa;Pwd=Jtechn@1234;Database=SmartManagement";
        private SqlConnection con;

        public SmartDataAccess()
        {
            con = new SqlConnection(ConnectionString);
        }

        public void OpenConnect()
        {
            if (con.State == ConnectionState.Closed)
            {
                con.Open();
            }
        }

        public void CloseConnect()
        {
            if (con.State != ConnectionState.Closed)
            {
                con.Close();
                SqlConnection.ClearPool(con);
            }
        }

        public DataTable GetDataTable(string sql)
        {
            DataTable dt = new DataTable();

            try
            {
                OpenConnect();

                using (SqlCommand command =
                       new SqlCommand(sql, con))
                using (SqlDataAdapter da =
                       new SqlDataAdapter(command))
                {
                    command.CommandTimeout = 1800;
                    da.Fill(dt);
                }

                return dt;
            }
            finally
            {
                CloseConnect();
            }
        }

        public void Dispose()
        {
            if (con != null)
            {
                if (con.State == ConnectionState.Open)
                {
                    con.Close();
                }

                con.Dispose();
            }
        }
    }
}