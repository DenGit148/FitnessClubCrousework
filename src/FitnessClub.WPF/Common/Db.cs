using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace FitnessClub.WPF.Common;

public static class Db
{
    private static string ConnectionString =>
        ConfigurationManager.ConnectionStrings["FitnessClub"].ConnectionString;

    public static DataTable Query(string sql, params SqlParameter[] parameters)
    {
        var table = new DataTable();
        using (var connection = new SqlConnection(ConnectionString))
        using (var command = new SqlCommand(sql, connection))
        {
            if (parameters != null) command.Parameters.AddRange(parameters);
            connection.Open();
            using (var reader = command.ExecuteReader())
                table.Load(reader);
        }
        return table;
    }

    public static int Execute(string sql, params SqlParameter[] parameters)
    {
        using (var connection = new SqlConnection(ConnectionString))
        using (var command = new SqlCommand(sql, connection))
        {
            if (parameters != null) command.Parameters.AddRange(parameters);
            connection.Open();
            return command.ExecuteNonQuery();
        }
    }

    public static object Scalar(string sql, params SqlParameter[] parameters)
    {
        using (var connection = new SqlConnection(ConnectionString))
        using (var command = new SqlCommand(sql, connection))
        {
            if (parameters != null) command.Parameters.AddRange(parameters);
            connection.Open();
            return command.ExecuteScalar();
        }
    }

    public static SqlParameter P(string name, object value) =>
        new SqlParameter(name, value ?? DBNull.Value);
}
