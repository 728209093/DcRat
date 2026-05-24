using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Server.Helper;

namespace Server.Forms
{
    public partial class FormSetting : Form
    {
        public FormSetting()
        {
            InitializeComponent();
            ApplyTranslation();
        }

        private void ApplyTranslation()
        {
            this.Text = Lang.Setting_Title;
            this.button1.Text = Lang.Setting_OK;
            this.checkBox1.Text = Lang.Setting_DingDing;
            this.label1.Text = Lang.Setting_Webhook;
            this.label2.Text = Lang.Setting_Secret;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (checkBox1.Checked == true) 
            {
                if (textBox1.Text == null || textBox2.Text == null)
                {
                    MessageBox.Show("Input the WebHook and secret");
                }
            }
            Properties.Settings.Default.DingDing = checkBox1.Checked;

            Properties.Settings.Default.WebHook = textBox1.Text;
            
            Properties.Settings.Default.Secret   = textBox2.Text;

            Properties.Settings.Default.Save();

            this.Close();

        }

        private void FormSetting_Load(object sender, EventArgs e)
        {
            checkBox1.Checked = Properties.Settings.Default.DingDing;

            textBox1.Text = Properties.Settings.Default.WebHook;

            textBox2.Text = Properties.Settings.Default.Secret;
        }
    }
}
