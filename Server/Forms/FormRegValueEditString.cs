using Server.Helper;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static Server.Helper.RegistrySeeker;

namespace Server.Forms
{
    public partial class FormRegValueEditString : Form
    {
        private readonly RegValueData _value;

        public FormRegValueEditString(RegValueData value)
        {
            _value = value;

            InitializeComponent();
            ApplyTranslation();

            this.valueNameTxtBox.Text = RegValueHelper.GetName(value.Name);
            this.valueDataTxtBox.Text = Helper.ByteConverter.ToString(value.Data);
        }

        private void ApplyTranslation()
        {
            this.label1.Text = Lang.RegVal_Name;
            this.label2.Text = Lang.RegVal_Data;
            this.okButton.Text = Lang.RegVal_OK;
            this.cancelButton.Text = Lang.RegVal_Cancel;
        }

        private void okButton_Click(object sender, EventArgs e)
        {
            _value.Data = Helper.ByteConverter.GetBytes(valueDataTxtBox.Text);
            this.Tag = _value;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}
