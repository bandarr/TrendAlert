using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Net;
using System.IO;
using System.Data.SqlClient;

namespace SecuritiesDataLibrary
{
    public class PriceDataManager   
    {
        string connectionString;
        bool full = false;

        public PriceDataManager( string connectionInfo )
        {
            connectionString = connectionInfo;
        }

        public DataTable GetPriceDataForTicker(ref string tickerticker, ref string message)
        {
            DataTable dt = new DataTable();
            

            return dt;
        }

        public void RefreshPriceData( ref string message, bool fullRefresh = false)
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
                    LoadDataFromYahooCSV(ref ticker, ref message, connection);
                }
                connection.Close();
            }   
        }

        private void LoadDataFromYahooCSV(ref string ticker, ref string message, SqlConnection connection)
        {
            string url;
            if (full)
                url = "http://ichart.finance.yahoo.com/table.csv?s=" + ticker + "&a=00&b=2&c=1987&d=11&e=6&f=2009&g=d&ignore=.csv";
            else
            {
                //get a week's worth of data, knowing that there may be some duplicates.
                url = "http://ichart.finance.yahoo.com/table.csv?s=SPY&a=10&b=1&c=2013&d=10&e=4&f=2013&g=d&ignore=.csv";
            }
                //string url = "http://www.google.com/finance/historical?q=" + ticker + "&output=csv";

            DataTable dt = new DataTable();

            if (GetCSV(ref message, ref url, ref dt))
            {
                DataTable tableToInsert = CreatePriceTableToInsert();

                foreach (DataRow row in dt.Rows)
                {
                    DataRow newRow = tableToInsert.NewRow();
                    newRow[0] = ticker;
                    newRow[1] = row[0];
                    newRow[2] = Convert.ToDecimal(row[1]);
                    newRow[3] = Convert.ToDecimal(row[2]);
                    newRow[4] = Convert.ToDecimal(row[3]);
                    newRow[5] = Convert.ToDecimal(row[4]);
                    newRow[6] = Convert.ToInt32(row[5]);
                    newRow[7] = Convert.ToDecimal(row[6]);

                    tableToInsert.Rows.Add(newRow);
                }

                if (full)
                {
                    //PriceData must be truncated for full refresh, otherwise Primary Key will be violated.  
                    BulkCopyForFullRefresh(connection, ref tableToInsert);
                }
                else
                {
                    System.Data.SqlClient.SqlDataAdapter PriceDataAdapter = new System.Data.SqlClient.SqlDataAdapter();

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
                    PriceDataAdapter.InsertCommand.Parameters.Add("@Volume", SqlDbType.Int, 10, "Volume");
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

        //private void CreateTables(ref DataTable tickers)
        //{
        //    using (SqlConnection connection = new SqlConnection(connectionString))
        //    {
        //        connection.Open();
        //        foreach (DataRow dr in tickers.Rows)
        //        {
        //            string ticker = dr["ticker"].ToString();
        //            string queryString = "SELECT * INTO [" + ticker + "] FROM  PriceDataTemplate";
        //            SqlCommand command = new SqlCommand(queryString, connection);
        //            command.ExecuteNonQuery();
        //        }
        //        connection.Close();                
        //    }
        //}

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

        //private bool TableExists(ref string table, SqlConnection connection )
        //{
        //    Int32 newProdID = 0;            
        //    string sql = "SELECT 1 as IsExists FROM dbo.sysobjects where id = object_id('[dbo].[" + table + "]')";
        //    SqlCommand cmd = new SqlCommand(sql, connection);
        //    var ret = cmd.ExecuteScalar();
        //    if( ret != null)
        //        newProdID = (Int32)ret;

        //    if (newProdID == 1)
        //        return true;
        //    else
        //        return false;
        //}

        private DataTable CreatePriceTableToInsert()
        {
            DataTable priceTable = new DataTable();
            priceTable.Columns.Add("Ticker", typeof(string));
            priceTable.Columns.Add("Date", typeof(string));
            priceTable.Columns.Add("OpenPrice", typeof(decimal));
            priceTable.Columns.Add("High", typeof(decimal));
            priceTable.Columns.Add("Low", typeof(decimal));
            priceTable.Columns.Add("ClosePrice", typeof(decimal));
            priceTable.Columns.Add("Volume", typeof(System.Int32));
            priceTable.Columns.Add("AdjustedClose", typeof(decimal));
            return priceTable;
        }

        private bool GetCSV(ref string message, ref string url, ref DataTable dt)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            int i = 0;
            string line = null;
            try
            {
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    using (StreamReader sr = new StreamReader(response.GetResponseStream(), Encoding.ASCII))
                    {
                        while ((line = sr.ReadLine()) != null)
                        {
                            string[] data;
                            data = line.Split(',');
                            if (data.Length > 0)
                            {
                                if (i == 0)
                                {
                                    foreach (var item in data)
                                    {
                                        dt.Columns.Add(new DataColumn());
                                    }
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
            }
            catch (WebException webex)
            {
                HttpWebResponse webResponse = (HttpWebResponse)webex.Response;
                if (!(webResponse.StatusCode == HttpStatusCode.NotFound))
                {
                    message = "Fail to Import CSV: " + webex.Message;
                }
            }

            if (dt.Rows.Count > 0)
                return true;
            else
                return false;

        }

    }
}
