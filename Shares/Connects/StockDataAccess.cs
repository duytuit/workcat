using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Microsoft.Data.SqlClient;

namespace workcat.Shares.Connects
{
    public class StockDataAccess : IDisposable
    {
        public static string ConnectionString = "SERVER=192.168.207.3\\CAPUTTINO; Uid=do;Pwd=Abc123456;Database=STOCKMANAGEMENT";

        private SqlConnection con;

        public StockDataAccess()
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

        public DataTable RunQuery(string query)
        {
            DataTable dt = new DataTable();

            try
            {
                OpenConnect();

                using (SqlCommand cmd = new SqlCommand(query, con))
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    cmd.CommandTimeout = 1800;
                    da.Fill(dt);
                }

                return dt;
            }
            finally
            {
                CloseConnect();
            }
        }

        public void ExecuteQuery(string query)
        {
            try
            {
                OpenConnect();

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.CommandTimeout = 1800;
                    cmd.ExecuteNonQuery();
                }
            }
            finally
            {
                CloseConnect();
            }
        }

        public int ExecuteNonQuery(
            string sql,
            params object[] parameters)
        {
            try
            {
                OpenConnect();

                using (SqlCommand command =
                       new SqlCommand(sql, con))
                {
                    command.CommandTimeout = 1800;

                    for (int i = 0;
                         i < parameters.Length;
                         i += 2)
                    {
                        command.Parameters.AddWithValue(
                            parameters[i].ToString(),
                            parameters[i + 1] ?? DBNull.Value);
                    }

                    return command.ExecuteNonQuery();
                }
            }
            finally
            {
                CloseConnect();
            }
        }

        public object ExecuteScalar(string sql)
        {
            try
            {
                OpenConnect();

                using (SqlCommand command =
                       new SqlCommand(sql, con))
                {
                    command.CommandTimeout = 1800;

                    return command.ExecuteScalar();
                }
            }
            finally
            {
                CloseConnect();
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

        public void SqlBulkCopy(
            DataTable dataTable,
            string destination)
        {
            try
            {
                OpenConnect();

                using (SqlBulkCopy bulkCopy =
                       new SqlBulkCopy(con))
                {
                    bulkCopy.DestinationTableName =
                        destination;

                    bulkCopy.WriteToServer(dataTable);
                }
            }
            finally
            {
                CloseConnect();
            }
        }

        public int UpsertFromObject<T>(
            string tableName,
            T obj,
            string keyProperty = "Id",
            bool returnInsertedId = false)
        {
            var type = typeof(T);

            var props = type.GetProperties();

            var keyProp =
                props.FirstOrDefault(p =>
                    p.Name.Equals(
                        keyProperty,
                        StringComparison.OrdinalIgnoreCase));

            if (keyProp == null)
            {
                throw new ArgumentException(
                    "Không tìm thấy khóa chính: " +
                    keyProperty);
            }

            var keyValue =
                keyProp.GetValue(obj);

            var columns = new List<string>();
            var values = new List<string>();

            var insertParameters =
                new List<SqlParameter>();

            var updateParameters =
                new List<SqlParameter>();

            var updateCols =
                new List<string>();

            foreach (var prop in props)
            {
                var name = prop.Name;

                var value =
                    prop.GetValue(obj) ??
                    DBNull.Value;

                if (!name.Equals(
                        keyProperty,
                        StringComparison.OrdinalIgnoreCase))
                {
                    updateCols.Add(
                        $"{name} = @{name}");

                    updateParameters.Add(
                        new SqlParameter(
                            "@" + name,
                            value));

                    columns.Add(name);

                    values.Add("@" + name);

                    insertParameters.Add(
                        new SqlParameter(
                            "@" + name,
                            value));
                }
            }

            updateParameters.Add(
                new SqlParameter(
                    "@" + keyProperty,
                    keyValue));

            try
            {
                OpenConnect();

                string checkSql =
                    $"SELECT COUNT(1) " +
                    $"FROM {tableName} " +
                    $"WHERE {keyProperty} = @{keyProperty}";

                using (var checkCmd =
                       new SqlCommand(checkSql, con))
                {
                    checkCmd.Parameters.Add(
                        new SqlParameter(
                            "@" + keyProperty,
                            keyValue));

                    int count =
                        Convert.ToInt32(
                            checkCmd.ExecuteScalar());

                    if (count > 0)
                    {
                        string updateSql =
                            $"UPDATE {tableName} " +
                            $"SET {string.Join(", ", updateCols)} " +
                            $"WHERE {keyProperty} = @{keyProperty}";

                        using (var updateCmd =
                               new SqlCommand(
                                   updateSql,
                                   con))
                        {
                            updateCmd.Parameters.AddRange(
                                updateParameters.ToArray());

                            return updateCmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        string insertSql =
                            $"INSERT INTO {tableName} " +
                            $"({string.Join(",", columns)}) " +
                            $"VALUES ({string.Join(",", values)})";

                        if (returnInsertedId)
                        {
                            insertSql +=
                                "; SELECT CAST(SCOPE_IDENTITY() AS INT)";
                        }

                        using (var insertCmd =
                               new SqlCommand(
                                   insertSql,
                                   con))
                        {
                            insertCmd.Parameters.AddRange(
                                insertParameters.ToArray());

                            if (returnInsertedId)
                            {
                                object result =
                                    insertCmd.ExecuteScalar();

                                return result != null
                                    ? Convert.ToInt32(result)
                                    : 0;
                            }

                            return insertCmd.ExecuteNonQuery();
                        }
                    }
                }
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