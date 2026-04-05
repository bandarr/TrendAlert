using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web;
using System.IO;
using System.Data;
using Microsoft.Data.SqlClient;

namespace SecuritiesDataLibrary
{
  /// <summary>
  /// This class provides the interface to upload, store and retrieve Tickers Tickers and names
  /// </summary>
  public class TickerManager
  {
    private String line;
             
    /// <summary>
    /// The constructor for the StockTickersManager class
    /// </summary>
    public TickerManager()
    {
        
    }


    /// <summary>
    ///  Grabs all of the stock Tickers from a flat, comma-delimited file containing two fields: 
    ///  1.  The Tickers Tickers AND
    ///  2.  The name associated with the Tickers.
    ///  Stores these in a single-table DataSet object ("Tickers"). 
    /// </summary>
    /// <param name="TickersPath">The path to the file containing the Tickers/names</param>
    /// <param name="connectionString">The string containing the connection information for the database</param>
    /// <returns>True if the retrieval is successful, False if not</returns>
    public bool LoadTickersFromExternalFile(ref string TickersPath, ref string connectionString)
    {
        DataTable TickersTable = new DataTable();
        TickersTable.Columns.Add("Ticker", typeof(String));
        TickersTable.Columns.Add("Name", typeof(String));

        using (StreamReader sr = new StreamReader(TickersPath))
        {
            while (!sr.EndOfStream)
            {
                line = sr.ReadLine();
                if (line == "")
                    continue;
                string[] t = line.Split(new char[] { ',' }, 2);
                if (t.Count() == 2)
                {
                    TickersTable.Rows.Add(t[0], t[1]);
                }
            }
            sr.Close();
        }

        using (SqlConnection connection =
            new SqlConnection(connectionString))
        {
            connection.Open();
            string queryString = "TRUNCATE TABLE [Tickers]";
            SqlCommand command = new SqlCommand(queryString, connection);
            command.ExecuteNonQuery();
            connection.Close();
        }

        WriteTickersToDatabase(TickersTable, ref connectionString);
        return true;
    }


    private void WriteTickersToDatabase( DataTable Tickers, ref string connectionString )
    {
        using (SqlConnection connection =
            new SqlConnection(connectionString))
        {
            connection.Open();
            SqlDataAdapter TickersAdapter = new SqlDataAdapter();

            string query = "IF NOT EXISTS (SELECT * FROM  [Tickers] WHERE Ticker=@Ticker) INSERT INTO Tickers(Ticker, Name) values(@Ticker, @Name)";

            TickersAdapter.InsertCommand = new SqlCommand(query, connection);

            TickersAdapter.InsertCommand.Parameters.Add("@Ticker", SqlDbType.NVarChar, 10, "Ticker");
            TickersAdapter.InsertCommand.Parameters.Add("@Name", SqlDbType.NVarChar, 30, "Name");

            TickersAdapter.Update( Tickers );
            TickersAdapter.Dispose();
            connection.Close();
            connection.Dispose();
        }

    }

    public void AddTicker(string ticker, ref string connectionString, ref string message)
    {
        try
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();
                string query = "IF NOT EXISTS (SELECT * FROM [Tickers] WHERE Ticker=@Ticker) " +
                               "INSERT INTO Tickers(Ticker, Name) VALUES(@Ticker, @Ticker)";
                SqlCommand cmd = new SqlCommand(query, connection);
                cmd.Parameters.Add("@Ticker", SqlDbType.NVarChar, 10).Value = ticker;
                cmd.ExecuteNonQuery();
            }
        }
        catch (Exception ex)
        {
            message = "Failed to add ticker: " + ex.Message;
        }
    }

    public void RemoveTicker(string ticker, ref string connectionString, ref string message)
    {
        try
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();
                string query = "DELETE FROM [Tickers] WHERE Ticker=@Ticker";
                SqlCommand cmd = new SqlCommand(query, connection);
                cmd.Parameters.Add("@Ticker", SqlDbType.NVarChar, 10).Value = ticker;
                cmd.ExecuteNonQuery();
            }
        }
        catch (Exception ex)
        {
            message = "Failed to remove ticker: " + ex.Message;
        }
    }

    public DataTable RetrieveStockTickersFromDatabase(ref string connectionString)
    {
        DataTable TickersTable = new DataTable();
        TickersTable.Columns.Add("Ticker", typeof(String));
        TickersTable.Columns.Add("Name", typeof(String));

        using (SqlConnection connection =
            new SqlConnection(connectionString))
        {
            connection.Open();
            string query = "SELECT * FROM [Tickers]";
            SqlDataAdapter TickersAdapter = new SqlDataAdapter();
            TickersAdapter.SelectCommand = new SqlCommand(query, connection);
            TickersAdapter.Fill(TickersTable);
            connection.Close();
            connection.Dispose();
        }


        return TickersTable;
    }
  }
}
