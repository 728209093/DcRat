namespace Server.Helper
{
    /// <summary>
    /// Centralized Chinese string management.
    /// Add all UI text translations here. Each form reads from this file.
    /// </summary>
    public static class Lang
    {
        // ========== Form1 (Main) ==========
        public const string Form1_Title = "DcRat";
        // Menu
        public const string FileMenu = "文件";
        public const string BuilderMenu = "生成客户端";
        public const string BlockMenu = "黑名单";
        public const string SettingMenu = "设置";
        public const string ExitMenu = "退出";
        public const string HelpMenu = "帮助";
        public const string DocumentMenu = "文档";
        public const string AboutMenu = "关于";
        // Tab pages
        public const string TabClients = "客户端列表";
        public const string TabScreens = "屏幕预览";
        public const string TabAutoTask = "自动任务";
        // Column headers
        public const string ColIP = "IP:端口";
        public const string ColCountry = "国家/地区";
        public const string ColGroup = "分组";
        public const string ColHWID = "硬件ID";
        public const string ColUser = "用户名";
        public const string ColCamera = "摄像头";
        public const string ColOS = "系统版本";
        public const string ColClientVer = "客户端版本";
        public const string ColInstalled = "安装时间";
        public const string ColPermission = "权限";
        public const string ColAV = "杀毒软件";
        public const string ColPing = "延迟";
        public const string ColActivity = "活动窗口";
        // Logs columns
        public const string ColTime = "时间";
        public const string ColLogs = "日志";
        // Auto task columns
        public const string ColTask = "任务";
        public const string ColRunTimes = "运行次数";
        // Status
        public const string StatusNotification = "                    通知";
        // Surveillance menu
        public const string Surveillance = "远程管理";
        public const string RemoteShell = "远程Shell";
        public const string RemoteScreen = "远程屏幕";
        public const string RemoteCamera = "远程摄像头";
        public const string RemoteRegedit = "远程注册表";
        public const string FileManager = "文件管理";
        public const string ProcessManager = "进程管理";
        public const string Netstat = "网络连接";
        public const string Record = "录音";
        public const string ProgramNotification = "程序通知";
        public const string Start = "启动";
        public const string Stop = "停止";
        // Control menu
        public const string Control = "远程控制";
        public const string SendFile = "发送文件";
        public const string FromUrl = "从URL下载";
        public const string SendToDisk = "发送到磁盘";
        public const string SendToMemory = "注入内存";
        public const string RunShellcode = "运行Shellcode";
        public const string MsgBox = "消息框";
        public const string Chat = "聊天";
        public const string VisitWebsite = "访问网站";
        public const string ChangeWallpaper = "更换壁纸";
        public const string Keylogger = "键盘记录";
        public const string FileSearch = "文件搜索";
        // Malware menu
        public const string Malware = "恶意操作";
        public const string DDOS = "DDOS攻击";
        public const string Ransomware = "勒索软件";
        public const string Encrypt = "加密";
        public const string Decrypt = "解密";
        public const string DisableWD = "关闭Defender";
        public const string PasswordRecovery = "密码恢复";
        public const string DiscordRecovery = "Discord恢复";
        public const string DisableUAC = "关闭UAC";
        // System control
        public const string SystemControl = "系统控制";
        public const string ClientControl = "客户端控制";
        public const string RestartClient = "重启客户端";
        public const string NoSystem = "无系统进程";
        public const string Update = "更新";
        public const string Uninstall = "卸载";
        public const string ClientFolder = "客户端目录";
        public const string System = "系统";
        public const string ShutDown = "关机";
        public const string Reboot = "重启系统";
        public const string Logout = "注销";
        // Bypass UAC
        public const string BypassUAC = "绕过UAC";
        public const string SilentCleanup = "Silent Cleanup";
        public const string Fodhelper = "Fodhelper";
        public const string Runas = "Runas";
        public const string CompMgmtLauncher = "CompMgmtLauncher";
        // Install
        public const string Install = "安装";
        public const string SchtaskInstall = "计划任务安装";
        public const string SchtaskUninstall = "计划任务卸载";
        public const string NormalInstall = "普通安装";
        public const string NormalUninstall = "普通卸载";
        // Other menus
        public const string JustForFun = "趣味功能";
        public const string Information = "系统信息";
        public const string Clear = "清空";
        public const string Delete = "删除";
        // Task context menu
        public const string SendFileFromUrl = "从URL发送文件";
        public const string SendFileToDisk = "发送文件到磁盘";
        public const string SendFileToMemory = "注入内存";
        public const string UpdateAllClients = "更新所有客户端";
        public const string AutoKeylogger = "自动键盘记录";
        public const string FakeBinder = "伪装的捆绑器";

        // ========== FormAbout ==========
        public const string About_Title = "关于";

        // ========== FormAudio ==========
        public const string Audio_Title = "录音机";
        public const string Audio_StartRecord = "开始录制";
        public const string Audio_Seconds = "秒";

        // ========== FormBlockClients ==========
        public const string Block_Title = "黑名单";
        public const string Block_Group = "黑名单";
        public const string Block_InputHint = "输入硬件ID或IP";

        // ========== FormBuilder ==========
        public const string Builder_Title = "生成客户端";
        public const string Builder_IP = "IP地址";
        public const string Builder_Port = "端口";
        public const string Builder_Group = "分组";
        public const string Builder_Sleep = "间隔(秒)";
        public const string Builder_BSOD = "蓝屏";
        public const string Builder_Mutex = "互斥体";
        public const string Builder_Install = "安装";
        public const string Builder_FilePath = "文件路径";
        public const string Builder_FileName = "文件名";
        public const string Builder_Build = "生成客户端";
        public const string Builder_Icon = "图标";
        public const string Builder_ChooseIcon = "选择图标";
        public const string Builder_Clone = "克隆";
        public const string Builder_Assembly = "程序集信息";
        public const string Builder_ProductVer = "产品版本:";
        public const string Builder_FileVer = "文件版本:";
        public const string Builder_OrigFilename = "原始文件名:";
        public const string Builder_Trademarks = "商标:";
        public const string Builder_Copyright = "版权:";
        public const string Builder_Company = "公司:";
        public const string Builder_Description = "描述:";
        public const string Builder_Product = "产品:";
        public const string Builder_GetIPByLink = "通过链接获取IP";
        public const string Builder_AntiVM = "反虚拟机";
        public const string Builder_BlockTaskMgr = "禁止任务管理器";
        public const string Builder_Shellcode = "Shellcode";

        // ========== FormCertificate ==========
        public const string Cert_Title = "证书";
        public const string Cert_NewCert = "新建证书";
        public const string Cert_OK = "确定";
        public const string Cert_ServerName = "服务端名称";
        public const string Cert_DefaultName = "DcRat服务端";

        // ========== FormDOS ==========
        public const string DOS_Title = "DDOS攻击";

        // ========== FormFileManager ==========
        public const string FileMgr_Title = "文件管理";

        // ========== FormFileSearcher ==========
        public const string FileSearch_Title = "文件搜索";

        // ========== FormFun ==========
        public const string Fun_Title = "趣味功能";
        public const string Fun_Taskbar = "任务栏";
        public const string Fun_Desktop = "桌面";
        public const string Fun_Clock = "时钟";
        public const string Fun_Mouse = "鼠标";
        public const string Fun_CDDrive = "光驱";
        public const string Fun_BlockInput = "屏蔽输入";
        public const string Fun_HoldMouse = "锁定鼠标";
        public const string Fun_WebcamLight = "摄像头灯";
        public const string Fun_LockScreen = "锁屏";
        public const string Fun_Show = "显示";
        public const string Fun_Hide = "隐藏";
        public const string Fun_Restore = "恢复";
        public const string Fun_Swap = "交换";
        public const string Fun_Open = "打开";
        public const string Fun_Close = "关闭";
        public const string Fun_Start = "开始";
        public const string Fun_TurnMonitorOff = "关闭显示器";
        public const string Fun_HangSystem = "挂起系统";
        public const string Fun_PlayAudio = "播放音频";
        public const string Fun_For = "持续";
        public const string Fun_Seconds = "秒";

        // ========== FormKeylogger ==========
        public const string Keylogger_Title = "键盘记录";

        // ========== FormNetstat ==========
        public const string Netstat_Title = "网络连接";
        public const string Netstat_PID = "PID";
        public const string Netstat_LocalAddr = "本地地址";
        public const string Netstat_RemoteAddr = "远程地址";
        public const string Netstat_State = "状态";
        public const string Netstat_Kill = "结束";
        public const string Netstat_Refresh = "刷新";

        // ========== FormPorts ==========
        public const string Ports_Title = "监听端口";
        public const string Ports_Setting = "设置";
        public const string Ports_Port = "端口";
        public const string Ports_Start = "开始";

        // ========== FormProcessManager ==========
        public const string ProcMgr_Title = "进程管理";
        public const string ProcMgr_Name = "名称";
        public const string ProcMgr_PID = "PID";
        public const string ProcMgr_Kill = "结束进程";
        public const string ProcMgr_Refresh = "刷新";

        // ========== FormRegistryEditor ==========
        public const string RegEdit_Title = "注册表编辑器";
        public const string RegEdit_Name = "名称";
        public const string RegEdit_Type = "类型";
        public const string RegEdit_Value = "数值";
        public const string RegEdit_File = "文件";
        public const string RegEdit_Exit = "退出";
        public const string RegEdit_Edit = "编辑";
        public const string RegEdit_Modify = "修改...";
        public const string RegEdit_ModifyBinary = "修改二进制数据...";
        public const string RegEdit_New = "新建";
        public const string RegEdit_Key = "项";
        public const string RegEdit_StringValue = "字符串值";
        public const string RegEdit_BinaryValue = "二进制值";
        public const string RegEdit_DWORD = "DWORD (32位) 值";
        public const string RegEdit_QWORD = "QWORD (64位) 值";
        public const string RegEdit_MultiString = "多字符串值";
        public const string RegEdit_ExpandableString = "可扩展字符串值";
        public const string RegEdit_Delete = "删除";
        public const string RegEdit_Rename = "重命名";

        // ========== FormRemoteDesktop ==========
        public const string RemoteDesktop_Title = "远程桌面";
        public const string RemoteDesktop_Quality = "质量";
        public const string RemoteDesktop_Screen = "屏幕";
        public const string RemoteDesktop_Start = "开始";
        public const string RemoteDesktop_Capture = "捕获";
        public const string RemoteDesktop_Mouse = "鼠标";
        public const string RemoteDesktop_Keyboard = "键盘";
        public const string RemoteDesktop_Wait = "等待...";

        // ========== FormSendFileToMemory ==========
        public const string Injection_Title = "注入";
        public const string Injection_Group = "注入";
        public const string Injection_Select = "选择";
        public const string Injection_Type = "类型:";
        public const string Injection_File = "文件:";
        public const string Injection_Target = "目标:";
        public const string Injection_OK = "确定";
        public const string Injection_CANCEL = "取消";

        // ========== FormSetting ==========
        public const string Setting_Title = "设置";
        public const string Setting_OK = "确定";
        public const string Setting_DingDing = "钉钉";
        public const string Setting_Webhook = "Webhook:";
        public const string Setting_Secret = "密钥:";

        // ========== FormShell ==========
        public const string Shell_Title = "远程Shell";

        // ========== FormWebcam ==========
        public const string Webcam_Title = "远程摄像头";
        public const string Webcam_FPS = "帧率:";
        public const string Webcam_Wait = "请稍候...";

        // ========== FrmReverseProxy ==========
        public const string Proxy_Title = "反向代理";
        public const string Proxy_StartListen = "开始监听";
        public const string Proxy_StopListen = "停止监听";
        public const string Proxy_LocalPort = "本地服务端口";
        public const string Proxy_OpenConnections = "连接列表";
        public const string Proxy_KillConn = "断开连接";
        public const string Proxy_Info = "连接到SOCKS5代理: 127.0.0.1:3128 (无需用户/密码)";
        public const string Proxy_DNSNote = "所有DNS查询将在远程客户端执行以减少DNS泄露";
        public const string Proxy_LoadBalance = "[负载均衡信息]";
        public const string Proxy_ClientIP = "客户端IP";
        public const string Proxy_ClientCountry = "客户端国家";
        public const string Proxy_TargetServer = "目标服务器";
        public const string Proxy_TargetPort = "目标端口";
        public const string Proxy_TotalReceived = "总接收";
        public const string Proxy_TotalSent = "总发送";
        public const string Proxy_Type = "代理类型";

        // ========== FormChat (Plugin) ==========
        public const string Chat_Title = "聊天";
        public const string Chat_Send = "发送";
        public const string Chat_Label = "控制端 - DcRat";

        // ========== FormDownloadFile ==========
        public const string Download_Title = "下载文件";

        // ========== Registry value editors ==========
        public const string RegVal_Name = "数值名称:";
        public const string RegVal_Data = "数值数据:";
        public const string RegVal_OK = "确定";
        public const string RegVal_Cancel = "取消";

        // ========== MessageBox texts ==========
        public const string Msg_MissingConfig = "缺少配置文件";
        public const string Msg_MissingClient = "缺少客户端文件，请关闭杀毒软件后重新解压。";
        public const string Msg_NoDebugBuild = "请勿在调试模式下生成客户端。";
        public const string Msg_OnlyAdmin = "仅限管理员操作。";
        public const string Msg_InputSeconds = "请输入要录制的秒数。";
        public const string Msg_FileTooLarge = "不支持超过2GB的文件。";
        public const string Msg_ChooseWav = "请选择一个wav文件。";
        public const string Msg_InputWebhook = "请输入Webhook和密钥。";
        public const string Msg_Done = "完成!";
        public const string Msg_InvalidPort = "请输入有效端口(大于0)。";
        public const string Msg_PortInUse = "端口已被占用。";
    }
}
