using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.IO;
using Microsoft.Data.SqlClient;
using System.Net.Http;

namespace SecuritiesDataLibrary
{
    public class PriceDataManager
    {
        string connectionString;
        string apiKey;
        bool full = false;

        private static readonly HttpClient _http = new HttpClient(new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        });

        public PriceDataManager(string connectionInfo, string alphaVantageApiKey)
        {
            connectionString = connectionInfo;
            apiKey = alphaVantageApiKey;
        }

        public DataTable GetPriceDataForTicker(ref string ticker, ref string message)
        {
            DataTable dt = new DataTable();
            return dt;
        }

        public void RefreshPriceData(ref string message, bool fullRefresh = false)
        {
            TickerManager sm = new TickerManager();
            full = fullRefresh;
            DataTable tickers = sm.RetrieveStockTickersFromDatabase(ref connectionString);

            if (full)
                TruncatePriceData();

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();

                foreach (DataRow dr in tickers.Rows)
                {
                    string ticker = dr["ticker"].ToString();
                    LoadDataForTicker(ref ticker, ref message, connection);
                }
                connection.Close();
            }
        }

        // Alpha Vantage TIME_SERIES_DAILY_ADJUSTED CSV columns:
        // [0] timestamp  [1] open  [2] high  [3] low  [4] close
        // [5] adjusted_close  [6] volume  [7] dividend_amount  [8] split_coefficient
        private void LoadDataForTicker(ref string ticker, ref string message, SqlConnection connection)
        {
            string outputSize = full ? "full" : "compact";
            string url = $"https://www.alphavantage.co/query?function=TIME_SERIES_DAILY_ADJUSTED" +
                         $"&symbol={ticker}&outputsize={outputSize}&datatype=csv&apikey={apiKey}";

            DataTable dt = new();

            if (GetCSV(ref message, ref url, ref dt))
            {
                DataTable tableToInsert = CreatePriceTableToInsert();

                foreach (DataRow row in dt.Rows)
                {
                    DataRow newRow = tableToInsert.NewRow();
                    newRow[0] = ticker;
                    newRow[1] = row[0];                         // Date (timestamp)
                    newRow[2] = Convert.ToDecimal(row[1]);      // OpenPrice
                    newRow[3] = Convert.ToDecimal(row[2]);      // High
                    newRow[4] = Convert.ToDecimal(row[3]);      // Low
                    newRow[5] = Convert.ToDecimal(row[4]);      // ClosePrice
                    newRow[6] = Convert.ToInt64(row[6]);        // Volume (index 6 in AV CSV)
                    newRow[7] = Convert.ToDecimal(row[5]);      // AdjustedClose (index 5 in AV CSV)

                    tableToInsert.Rows.Add(newRow);
                }

                if (full)
                {
                    BulkCopyForFullRefresh(connection, ref tableToInsert);
                }
                else
                {
                    SqlDataAdapter PriceDataAdapter = new();

                    string upsert = "IF NOT EXISTS (SELECT * FROM  [PriceData] WHERE Ticker=@Ticker AND Date=@Date) ";
                    upsert += "INSERT INTO PriceData(Ticker, Date, OpenPrice, High, Low, ClosePrice, Volume, AdjustedClose) ";
                    upsert += "VALUES(@Ticker, @Date, @OpenPrice, @High, @Low, @ClosePrice, @Volume, @AdjustedClose)";

                    PriceDataAdapter.InsertCommand = new SqlCommand(upsert, connection);

                    PriceDataAdapter.InsertCommand.Parameters.Add("@Ticker", SqlDbType.NVarChar, 10, "Ticker");
                    PriceDataAdapter.InsertCommand.Parameters.Add("@Date", SqlDbType.NVarChar, 10, "Date");
                    PriceDataAdapter.InsertCommand.Parameters.Add("@OpenPrice", SqlDbType.Decimal, 10, "OpenPrice");
                    PriceDataAdapter.InsertCommand.Parameters["@OpenPrice"].Precision = 10;
                    PriceDataAdapter.InsertCommand.Parameters["@OpenPrice"].Scale = 2;
                    PriceDataAdapter.InsertCommand.Parameters.Add("@High", SqlDbType.Decimal, 10, "High");
                    PriceDataAdapter.InsertCommand.Parameters["@High"].Precision = 10;
                    PriceDataAdapter.InsertCommand.Parameters["@High"].Scale = 2;
                    PriceDataAdapter.InsertCommand.Parameters.Add("@Low", SqlDbType.Decimal, 10, "Low");
                    PriceDataAdapter.InsertCommand.Parameters["@Low"].Precision = 10;
                    PriceDataAdapter.InsertCommand.Parameters["@Low"].Scale = 2;
                    PriceDataAdapter.InsertCommand.Parameters.Add("@ClosePrice", SqlDbType.Decimal, 10, "ClosePrice");
                    PriceDataAdapter.InsertCommand.Parameters["@ClosePrice"].Precision = 10;
                    PriceDataAdapter.InsertCommand.Parameters["@ClosePrice"].Scale = 2;
                    PriceDataAdapter.InsertCommand.Parameters.Add("@Volume", SqlDbType.BigInt, 8, "Volume");
                    PriceDataAdapter.InsertCommand.Parameters.Add("@AdjustedClose", SqlDbType.Decimal, 10, "AdjustedClose");
                    PriceDataAdapter.InsertCommand.Parameters["@AdjustedClose"].Precision = 10;
                    PriceDataAdapter.InsertCommand.Parameters["@AdjustedClose"].Scale = 2;

                    PriceDataAdapter.Update(tableToInsert);
                    PriceDataAdapter.Dispose();
                }
            }
        }

        private static void BulkCopyForFullRefresh(SqlConnection connection, ref DataTable tableToInsert)
        {
            if (tableToInsert.Rows.Count > 0)
            {
                using (SqlBulkCopy copy = new SqlBulkCopy(connection))
                {
                    copy.ColumnMappings.Add("Ticker", "Ticker");
                    copy.ColumnMappings.Add("Date", "Date");
                    copy.ColumnMappings.Add("OpenPrice", "OpenPrice");
                    copy.ColumnMappings.Add("High", "High");
                    copy.ColumnMappings.Add("Low", "Low");
                    copy.ColumnMappings.Add("ClosePrice", "ClosePrice");
                    copy.ColumnMappings.Add("Volume", "Volume");
                    copy.ColumnMappings.Add("AdjustedClose", "AdjustedClose");

                    copy.DestinationTableName = "PriceData";
                    copy.WriteToServer(tableToInsert);
                }
            }
        }

        private void TruncatePriceData()
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();
                string queryString = "TRUNCATE TABLE [PriceData]";
                SqlCommand command = new SqlCommand(queryString, connection);
                command.ExecuteNonQuery();
                connection.Close();
            }
        }

        private DataTable CreatePriceTableToInsert()
        {
            DataTable priceTable = new DataTable();
            priceTable.Columns.Add("Ticker", typeof(string));
            priceTable.Columns.Add("Date", typeof(string));
            priceTable.Columns.Add("OpenPrice", typeof(decimal));
            priceTable.Columns.Add("High", typeof(decimal));
            priceTable.Columns.Add("Low", typeof(decimal));
            priceTable.Columns.Add("ClosePrice", typeof(decimal));
            priceTable.Columns.Add("Volume", typeof(long));
            priceTable.Columns.Add("AdjustedClose", typeof(decimal));
            return priceTable;
        }

        private bool GetCSV(ref string message, ref string url, ref DataTable dt)
        {
            try
            {
                string csv = _http.GetStringAsync(url).GetAwaiter().GetResult();
                using (StringReader sr = new StringReader(csv))
                {
                    string line;
                    int i = 0;
                    while ((line = sr.ReadLine()) != null)
                    {
                        string[] data = line.Split(',');
                        if (data.Length > 0)
                        {
                            if (i == 0)
                            {
                                foreach (var item in data)
                                    dt.Columns.Add(new DataColumn());
                                i++;
                            }
                            else
                            {
                                DataRow row = dt.NewRow();
                                row.ItemArray = data;
                                dt.Rows.Add(row);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                message = "Failed to fetch CSV: " + ex.Message;
            }

            return dt.Rows.Count > 0;
        }
    }
}
