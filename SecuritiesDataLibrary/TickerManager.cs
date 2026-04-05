using System;
using System.Data;
using Microsoft.Data.SqlClient;

namespace SecuritiesDataLibrary
{
  /// <summary>
  /// This class provides the interface to upload, store and retrieve Tickers Tickers and names
  /// </summary>
  public static class TickerManager
  {
    private static void WriteTickersToDatabase(DataTable Tickers, ref string connectionString)
    {
      using SqlConnection connection = new(connectionString);
      connection.Open();
      SqlDataAdapter TickersAdapter = new();

      string query = "IF NOT EXISTS (SELECT * FROM  [Tickers] WHERE Ticker=@Ticker) INSERT INTO Tickers(Ticker, Name) values(@Ticker, @Name)";

      TickersAdapter.InsertCommand = new SqlCommand(query, connection);

      TickersAdapter.InsertCommand.Parameters.Add("@Ticker", SqlDbType.NVarChar, 10, "Ticker");
      TickersAdapter.InsertCommand.Parameters.Add("@Name", SqlDbType.NVarChar, 30, "Name");


      TickersAdapter.Update(Tickers);
      TickersAdapter.Dispose();
      connection.Close();
      connection.Dispose();
    }

    public static void AddTicker(string ticker, ref string connectionString, ref string message)
    {
      try
      {
        using SqlConnection connection = new(connectionString);
        connection.Open();
        string query = "IF NOT EXISTS (SELECT * FROM [Tickers] WHERE Ticker=@Ticker) " +
                       "INSERT INTO Tickers(Ticker, Name) VALUES(@Ticker, @Ticker)";
        SqlCommand cmd = new(query, connection);
        cmd.Parameters.Add("@Ticker", SqlDbType.NVarChar, 10).Value = ticker;
        cmd.ExecuteNonQuery();
      }
      catch (Exception ex)
      {
        message = "Failed to add ticker: " + ex.Message;
      }
    }

    public static void RemoveTicker(string ticker, ref string connectionString, ref string message)
    {
      try
      {
        using SqlConnection connection = new(connectionString);
        connection.Open();
        string query = "DELETE FROM [Tickers] WHERE Ticker=@Ticker";
        SqlCommand cmd = new(query, connection);
        cmd.Parameters.Add("@Ticker", SqlDbType.NVarChar, 10).Value = ticker;
        cmd.ExecuteNonQuery();
      }
      catch (Exception ex)
      {
        message = "Failed to remove ticker: " + ex.Message;
      }
    }

    public static DataTable RetrieveStockTickersFromDatabase(ref string connectionString)
    {
      DataTable TickersTable = new();
      TickersTable.Columns.Add("Ticker", typeof(String));
      TickersTable.Columns.Add("Name", typeof(String));

      using (SqlConnection connection = new(connectionString))
      {
        connection.Open();
        string query = "SELECT * FROM [Tickers]";
        SqlDataAdapter TickersAdapter = new()
        {
          SelectCommand = new SqlCommand(query, connection)
        };
        TickersAdapter.Fill(TickersTable);
        connection.Close();
        connection.Dispose();
      }

      return TickersTable;
    }
  }
}
