using Microsoft.Win32;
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
    public partial class FormRegValueEditWord : Form
    {
        private readonly RegValueData _value;

        private const string DWORD_WARNING = "输入的十进制值超过了DWORD（32位数字）的最大值。是否截断该值以继续？";
        private const string QWORD_WARNING = "输入的十进制值超过了QWORD（64位数字）的最大值。是否截断该值以继续？";

        public FormRegValueEditWord(RegValueData value)
        {
            _value = value;

            InitializeComponent();
            ApplyTranslation();

            this.valueNameTxtBox.Text = value.Name;

            if (value.Kind == RegistryValueKind.DWord)
            {
                this.Text = "编辑DWORD (32位) 值";
                this.valueDataTxtBox.Type = WordTextBox.WordType.DWORD;
                this.valueDataTxtBox.Text = Helper.ByteConverter.ToUInt32(value.Data).ToString("x");
            }
            else
            {
                this.Text = "编辑QWORD (64位) 值";
                this.valueDataTxtBox.Type = WordTextBox.WordType.QWORD;
                this.valueDataTxtBox.Text = Helper.ByteConverter.ToUInt64(value.Data).ToString("x");
            }
        }

        private void ApplyTranslation()
        {
            this.label1.Text = Lang.RegVal_Name;
            this.label2.Text = Lang.RegVal_Data;
            this.okButton.Text = Lang.RegVal_OK;
            this.cancelButton.Text = Lang.RegVal_Cancel;
            this.baseBox.Text = "基数";
            this.radioHexa.Text = "十六进制";
            this.radioDecimal.Text = "十进制";
        }

        private void radioHex_CheckboxChanged(object sender, EventArgs e)
        {
            if (valueDataTxtBox.IsHexNumber == radioHexa.Checked)
                return;

            if (valueDataTxtBox.IsConversionValid() || IsOverridePossible())
                valueDataTxtBox.IsHexNumber = radioHexa.Checked;
            else
                radioDecimal.Checked = true;
        }

        private void okButton_Click(object sender, EventArgs e)
        {
            if (valueDataTxtBox.IsConversionValid() || IsOverridePossible())
            {
                _value.Data = _value.Kind == RegistryValueKind.DWord
                    ? Helper.ByteConverter.GetBytes(valueDataTxtBox.UIntValue)
                    : Helper.ByteConverter.GetBytes(valueDataTxtBox.ULongValue);
                this.Tag = _value;
                this.DialogResult = DialogResult.OK;
            }
            else
            {
                this.DialogResult = DialogResult.None;
            }

            this.Close();
        }

        private DialogResult ShowWarning(string msg, string caption)
        {
            return MessageBox.Show(msg, caption, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        }

        private bool IsOverridePossible()
        {
            string message = _value.Kind == RegistryValueKind.DWord ? DWORD_WARNING : QWORD_WARNING;

            return ShowWarning(message, "Overflow") == DialogResult.Yes;
        }
    }
}
