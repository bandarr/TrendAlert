using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using SecuritiesDataLibrary;

namespace TestApp
{
  public partial class Form1 : Form
  {
    public Form1()
    {
      InitializeComponent();
    }

    private void buttonDo_Click(object sender, EventArgs e)
    {
      //OpenFileDialog ofd = new OpenFileDialog();
      //DialogResult result = ofd.ShowDialog();
      //if (result == DialogResult.OK)
      //{
        string connection = @"Data Source=.\SQLEXPRESS;AttachDbFilename=D:\TrendAlert\TrendAlert\App_Data\TrendAlert.mdf;Integrated Security=True;User Instance=True";
        //string fileName = ofd.FileName;
        TickerManager stm = new TickerManager();
        string message = "";
        //string path = @"D:\TrendAlert\AllSymbols.dat";
        //if (stm.LoadTickersFromExternalFile(ref path, ref connection))
        //{
        PriceDataManager pm = new PriceDataManager(connection);
        pm.RefreshPriceData(ref message, true);
        if (message != "")
            MessageBox.Show(message);
        else
            MessageBox.Show("Success");
        //}
        //else
        //{
        //    MessageBox.Show(message);
        //}
      //}
    }
  }
}
