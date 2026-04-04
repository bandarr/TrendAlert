namespace TestApp
{
  partial class Form1
  {
    /// <summary>
    /// Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    /// Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
      if (disposing && (components != null))
      {
        components.Dispose();
      }
      base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    /// Required method for Designer support - do not modify
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        this.buttonDo = new System.Windows.Forms.Button();
        this.SuspendLayout();
        // 
        // buttonDo
        // 
        this.buttonDo.Location = new System.Drawing.Point(56, 4);
        this.buttonDo.Name = "buttonDo";
        this.buttonDo.Size = new System.Drawing.Size(75, 23);
        this.buttonDo.TabIndex = 1;
        this.buttonDo.Text = "Do";
        this.buttonDo.UseVisualStyleBackColor = true;
        this.buttonDo.Click += new System.EventHandler(this.buttonDo_Click);
        // 
        // Form1
        // 
        this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(180, 39);
        this.Controls.Add(this.buttonDo);
        this.Name = "Form1";
        this.Text = "Form1";
        this.ResumeLayout(false);

    }

    #endregion

    private System.Windows.Forms.Button buttonDo;
  }
}

