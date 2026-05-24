using Server.Connection;
using Server.MessagePack;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Server.Helper;

namespace Server.Forms
{
    public partial class FormFun : Form
    {
        public FormFun()
        {
            InitializeComponent();
            ApplyTranslation();
        }
        public Form1 F { get; set; }
        internal Clients Client { get; set; }
        internal Clients ParentClient { get; set; }

        private void ApplyTranslation()
        {
            this.Text = Lang.Fun_Title;
            this.groupBox1.Text = Lang.Fun_Taskbar;
            this.groupBox2.Text = Lang.Fun_Desktop;
            this.groupBox3.Text = Lang.Fun_Clock;
            this.groupBox4.Text = Lang.Fun_Mouse;
            this.groupBox5.Text = Lang.Fun_CDDrive;
            this.groupBox6.Text = Lang.Fun_BlockInput;
            this.groupBox7.Text = Lang.Fun_HoldMouse;
            this.groupBox8.Text = Lang.Fun_WebcamLight;
            this.groupBox9.Text = Lang.Fun_LockScreen;
            this.button1.Text = Lang.Fun_Show;
            this.button2.Text = Lang.Fun_Hide;
            this.button3.Text = Lang.Fun_Show;
            this.button4.Text = Lang.Fun_Hide;
            this.button5.Text = Lang.Fun_Show;
            this.button6.Text = Lang.Fun_Hide;
            this.button7.Text = Lang.Fun_Restore;
            this.button8.Text = Lang.Fun_Swap;
            this.button9.Text = Lang.Fun_Close;
            this.button10.Text = Lang.Fun_Open;
            this.button11.Text = Lang.Fun_Start;
            this.button12.Text = Lang.Fun_TurnMonitorOff;
            this.button14.Text = Lang.Fun_HangSystem;
            this.button15.Text = Lang.Fun_Start;
            this.button17.Text = Lang.Fun_Hide;
            this.button18.Text = Lang.Fun_Start;
            this.button16.Text = Lang.Fun_Close;
            this.button19.Text = Lang.Fun_Open;
            this.button13.Text = Lang.Fun_PlayAudio;
            this.label1.Text = Lang.Fun_For;
            this.label2.Text = Lang.Fun_Seconds;
            this.label3.Text = Lang.Fun_For;
            this.label4.Text = Lang.Fun_Seconds;
        }

        private void Timer1_Tick(object sender, EventArgs e)
        {
            try
            {
                if (!ParentClient.TcpClient.Connected || !Client.TcpClient.Connected) this.Close();
            }
            catch { }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "Taskbar+";
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button2_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "Taskbar-";
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button3_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "Desktop+";
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button4_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "Desktop-";
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button5_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "Clock+";
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button6_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "Clock-";
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button8_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "swapMouseButtons";
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button7_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "restoreMouseButtons";
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button10_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "openCD+";
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button9_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "openCD-";
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button18_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "blankscreen+";
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button17_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "blankscreen-";
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button11_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "blockInput";
            msgpack.ForcePathObject("Time").AsString = numericUpDown1.Value.ToString();
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button15_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "holdMouse";
            msgpack.ForcePathObject("Time").AsString = numericUpDown2.Value.ToString();
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button12_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "monitorOff";
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button14_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "hangSystem";
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button13_Click(object sender, EventArgs e)
        {
            
        }



        private void FormFun_FormClosed(object sender, FormClosedEventArgs e)
        {
            ThreadPool.QueueUserWorkItem((o) =>
            {
                Client?.Disconnected();
            });
        }

        private void button19_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "webcamlight+";
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button16_Click(object sender, EventArgs e)
        {
            MsgPack msgpack = new MsgPack();
            msgpack.ForcePathObject("Pac_ket").AsString = "webcamlight-";
            ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
        }

        private void button13_Click_1(object sender, EventArgs e)
        {
            using (OpenFileDialog O = new OpenFileDialog())
            {
                O.Filter = "(*.wav)|*.wav";
                if (O.ShowDialog() == DialogResult.OK)
                {
                    byte[] wavfile = File.ReadAllBytes(O.FileName);
                    MsgPack msgpack = new MsgPack();
                    msgpack.ForcePathObject("Pac_ket").AsString = "playAudio";
                    msgpack.ForcePathObject("wavfile").SetAsBytes(wavfile);
                    ThreadPool.QueueUserWorkItem(Client.Send, msgpack.Encode2Bytes());
                }
                else
                {
                    MessageBox.Show("Please choose a wav file.");
                }
            }
        }
    }
}
