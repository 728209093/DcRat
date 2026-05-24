using Server.Helper;
using System;
using System.Windows.Forms;
using static Server.Helper.RegistrySeeker;

namespace Server.Forms
{
    public partial class FormRegValueEditBinary : Form
    {
        private readonly RegValueData _value;

        private const string INVALID_BINARY_ERROR = "二进制值无效，无法正确转换。";
        public FormRegValueEditBinary(RegValueData value)
        {
            _value = value;

            InitializeComponent();
            ApplyTranslation();

            this.valueNameTxtBox.Text = RegValueHelper.GetName(value.Name);
            hexEditor.HexTable = value.Data;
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
            byte[] bytes = hexEditor.HexTable;
            if (bytes != null)
            {
                try
                {
                    _value.Data = bytes;
                    this.DialogResult = DialogResult.OK;
                    this.Tag = _value;
                }
                catch
                {
                    ShowWarning(INVALID_BINARY_ERROR, "Warning");
                    this.DialogResult = DialogResult.None;
                }
            }

            this.Close();
        }

        private void ShowWarning(string msg, string caption)
        {
            MessageBox.Show(msg, caption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
