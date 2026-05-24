using Server.Connection;
using Server.Helper;
using Server.Properties;
using System;
using System.Globalization;
using System.Net.Sockets;
using System.Windows.Forms;

namespace Quasar.Server.Forms
{
    public partial class FrmReverseProxy : Form
    {
        /// <summary>
        /// The clients which can be used for the reverse proxy.
        /// </summary>
        private readonly Clients[] _clients;

        /// <summary>
        /// The message handler for handling the communication with the clients.
        /// </summary>
        //private readonly ReverseProxyHandler _reverseProxyHandler;

        /// <summary>
        /// The open reverse proxy connections.
        /// </summary>
        private ReverseProxyClient[] _openConnections;

        /// <summary>
        /// Initializes a new instance of the <see cref="FrmReverseProxy"/> class using the given clients.
        /// </summary>
        /// <param name="clients">The clients used for the reverse proxy form.</param>
        public FrmReverseProxy(Clients[] clients)
        {
            this._clients = clients;
            //this._reverseProxyHandler = new ReverseProxyHandler(clients);

            RegisterMessageHandler();
            InitializeComponent();
            ApplyTranslation();
        }

        private void ApplyTranslation()
        {
            this.btnStart.Text = Lang.Proxy_StartListen;
            this.btnStop.Text = Lang.Proxy_StopListen;
            this.lblLocalServerPort.Text = Lang.Proxy_LocalPort;
            this.tabPage1.Text = Lang.Proxy_OpenConnections;
            this.killConnectionToolStripMenuItem.Text = Lang.Proxy_KillConn;
            this.columnHeader6.Text = Lang.Proxy_ClientIP;
            this.columnHeader7.Text = Lang.Proxy_ClientCountry;
            this.columnHeader1.Text = Lang.Proxy_TargetServer;
            this.columnHeader2.Text = Lang.Proxy_TargetPort;
            this.columnHeader3.Text = Lang.Proxy_TotalReceived;
            this.columnHeader4.Text = Lang.Proxy_TotalSent;
            this.columnHeader5.Text = Lang.Proxy_Type;
        }

        /// <summary>
        /// Registers the reverse proxy message handler for client communication.
        /// </summary>
        private void RegisterMessageHandler()
        {
            //_reverseProxyHandler.ProgressChanged += ConnectionChanged;
            //MessageHandler.Register(_reverseProxyHandler);
        }

        /// <summary>
        /// Unregisters the reverse proxy message handler.
        /// </summary>
        private void UnregisterMessageHandler()
        {
            //MessageHandler.Unregister(_reverseProxyHandler);
            //_reverseProxyHandler.ProgressChanged -= ConnectionChanged;
        }

        /// <summary>
        /// Called whenever a client disconnects.
        /// </summary>
        /// <param name="client">The client which disconnected.</param>
        /// <param name="connected">True if the client connected, false if disconnected</param>
        /// TODO: Handle disconnected clients
        private void ClientDisconnected(Clients client, bool connected)
        {
            if (!connected)
            {
                this.Invoke((MethodInvoker)this.Close);
            }
        }

        private void FrmReverseProxy_Load(object sender, EventArgs e)
        {
            if (_clients.Length > 1)
            {
                this.Text = "反向代理 [负载均衡已启用]";
                lblLoadBalance.Text = "负载均衡已启用，" + _clients.Length + " 个客户端将作为代理使用\r\n可在 www.ipchicken.com 刷新查看IP是否变化";
            }
            else if (_clients.Length == 1)
            {
                lblLoadBalance.Text = "负载均衡未启用，仅使用1个客户端，选择多个客户端以启用负载均衡";
            }
            nudServerPort.Value = Settings.Default.ReverseProxyPort;
        }

        private void FrmReverseProxy_FormClosing(object sender, FormClosingEventArgs e)
        {
            Settings.Default.ReverseProxyPort = GetPortSafe();
            UnregisterMessageHandler();
            //_reverseProxyHandler.Dispose();
        }

        private void ConnectionChanged(object sender, ReverseProxyClient[] proxyClients)
        {
            //lock (_reverseProxyHandler)
            //{
            //    lstConnections.BeginUpdate();
            //    _openConnections = proxyClients;
            //    lstConnections.VirtualListSize = _openConnections.Length;
            //    lstConnections.EndUpdate();
            //}
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            try
            {
                ushort port = GetPortSafe();

                if (port == 0)
                {
                    MessageBox.Show("Please enter a valid port > 0.", "Please enter a valid port", MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                //_reverseProxyHandler.StartReverseProxyServer(port);
                ToggleConfigurationButtons(true);
            }
            catch (SocketException ex)
            {
                if (ex.ErrorCode == 10048)
                {
                    MessageBox.Show("The port is already in use.", "Listen Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    MessageBox.Show($"An unexpected socket error occurred: {ex.Message}\n\nError Code: {ex.ErrorCode}",
                        "Unexpected Listen Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An unexpected error occurred: {ex.Message}", "Unexpected Listen Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Safely gets the value from the <see cref="nudServerPort"/> and parses it as <see cref="ushort"/>.
        /// </summary>
        /// <returns>The server port parsed as <see cref="ushort"/>. Returns <value>0</value> on error.</returns>
        private ushort GetPortSafe()
        {
            var portValue = nudServerPort.Value.ToString(CultureInfo.InvariantCulture);
            return (!ushort.TryParse(portValue, out ushort port)) ? (ushort)0 : port;
        }

        /// <summary>
        /// Toggles the activatability of configuration controls.
        /// </summary>
        /// <param name="started">When set to <code>true</code> the configuration controls get enabled, otherwise they get disabled.</param>
        private void ToggleConfigurationButtons(bool started)
        {
            btnStart.Enabled = !started;
            nudServerPort.Enabled = !started;
            btnStop.Enabled = started;
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            ToggleConfigurationButtons(false);
            //_reverseProxyHandler.StopReverseProxyServer();
        }

        private void nudServerPort_ValueChanged(object sender, EventArgs e)
        {
            lblProxyInfo.Text = string.Format("连接到SOCKS5代理: 127.0.0.1:{0} (无需用户/密码)", nudServerPort.Value);
        }

        private void LvConnections_RetrieveVirtualItem(object sender, RetrieveVirtualItemEventArgs e)
        {
            //lock (_reverseProxyHandler)
            //{
            //    if (e.ItemIndex < _openConnections.Length)
            //    {
            //        ReverseProxyClient connection = _openConnections[e.ItemIndex];

            //        e.Item = new ListViewItem(new string[]
            //        {
            //            connection.Client.EndPoint.ToString(),
            //            connection.Client.Value.Country,
            //            (connection.HostName.Length > 0 && connection.HostName != connection.TargetServer) ? string.Format("{0}  ({1})", connection.HostName, connection.TargetServer) : connection.TargetServer,
            //            connection.TargetPort.ToString(),
            //            GetHumanReadableFileSize(connection.LengthReceived),
            //            GetHumanReadableFileSize(connection.LengthSent),
            //            connection.Type.ToString()
            //        }) { Tag = connection };
            //    }
            //}
        }
        public static string GetHumanReadableFileSize(long size)
        {
            double len = size;
            int order = 0;
            while (len >= 1024 && order + 1 < Sizes.Length)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {Sizes[order]}";
        }
        private static readonly string[] Sizes = { "B", "KB", "MB", "GB", "TB", "PB" };
        private void killConnectionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            //lock (_reverseProxyHandler)
            //{
            //    if (lstConnections.SelectedIndices.Count > 0)
            //    {
            //        //copy the list, it could happen that suddenly the items de-select
            //        int[] items = new int[lstConnections.SelectedIndices.Count];
            //        lstConnections.SelectedIndices.CopyTo(items, 0);

            //        foreach (int index in items)
            //        {
            //            if (index < _openConnections.Length)
            //            {
            //                ReverseProxyClient connection = _openConnections[index];
            //                connection?.Disconnect();
            //            }
            //        }
            //    }
            //}
        }
    }
}
