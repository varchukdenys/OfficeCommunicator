using Microsoft.Win32;
using Newtonsoft.Json;
using OfficeCommunicator.OCServer.Proxy;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace OfficeCommunicator.Client
{
    public partial class MainWindow : Window
    {
        public TcpClient client;
        private byte[] _Ok;
        public NetworkStream inpStream;
        public NetworkStream outStream;
        private ChatView chatView;
        private AddGroup addgrpView;
        public string oLogin;
        IStatusChat statusChat;
        public object _lock = new object();
        public MainWindow()
        {
            _Ok = Encoding.ASCII.GetBytes("Ok");
            oLogin=string.Empty;
            InitializeComponent();
            chatView = new ChatView(this);
            client = new TcpClient();
            addgrpView = null;
            InitConnect();
            ShowLogin();
        }

        public string TargetName() => "Client";

        private void InitConnect()
        {
            Task.Run(async () =>
            {
                if (!client.Connected)
                {
                    await client.ConnectAsync("127.0.0.1", 18080);
                    inpStream = client.GetStream();
                    outStream = client.GetStream();

                }
                Receive();
            }
            );
        }
        private void LogMsg(string message)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                statusChat.SetStatusChat(message);
            });
        }
        public async void Receive()
        {
            int bytesRead;

            while (client.Connected)
            {
                bytesRead = 0;
                string message=string.Empty;
                string header=string.Empty;
                string tail = string.Empty;
                OCProxyCmd cmd = null;
                try
                {
                    byte[] buffer = new byte[4096];
                    bytesRead = await inpStream.ReadAsync(buffer, 0, buffer.Length);

                    if (bytesRead == 0)
                    {
                        LogMsg($"MainWindow client disconnected");
                        break;
                    }

                    message = Encoding.UTF8.GetString(buffer);

                    try
                    {
                        cmd = JsonConvert.DeserializeObject<OCProxyCmd>(message);
                    }
                    catch (JsonException)
                    {
                        var _parts = message.Split("\r\n\r\n");
                        if (_parts.Length > 0) header = _parts[0];

                        cmd = JsonConvert.DeserializeObject<OCProxyCmd>(header);
                        if (_parts.Length > 1) tail = message.Substring(message.IndexOf("\r\n\r\n") + 4).Substring(0, cmd.cmdsize);
                    }
                    //Зчитаємо повідомлення
                    if (cmd.cmdsize > 0)
                    {
                        if (tail.Length < cmd.cmdsize)
                        {
                            byte[] msgbuf = new byte[cmd.cmdsize];
                            bytesRead = await inpStream.ReadAsync(msgbuf, 0, cmd.cmdsize);
                            message = tail + Encoding.UTF8.GetString(msgbuf);
                        }
                        else
                            message = tail;
                    }
                    else
                        message = string.Empty;

                    switch (cmd.cmdcode)
                    {
                        case OCCommandType.USERLIST:
                            if(addgrpView!=null) addgrpView.AddUser(message, cmd.cmdcode);
                            break;
                        case OCCommandType.CHATREGT:
                            chatView.AddUser(message, cmd.cmdcode, cmd.idch);
                            break;
                        case OCCommandType.CHATUSER:
                            chatView.AddUser(message, cmd.cmdcode);
                            break;
                        case OCCommandType.LOGIN:
                            oLogin = cmd.dest;
                            ShowChat();
                            chatView.AddUser(message, cmd.cmdcode);
                            break;
                        case OCCommandType.CHATLIST:
                            oLogin = cmd.dest;
                            ShowChat();
                            chatView.AddChats(message, cmd.cmdcode);
                            break;
                        case OCCommandType.CHATHIST:
                            chatView.AddHistory(message, cmd.dest, cmd.cmdcode);
                            break;
                        case OCCommandType.DISCONNECT:
                            chatView.RemoveConnect(message);
                            break;
                        case OCCommandType.FORWARD:
                        case OCCommandType.MESSAGE:
                            chatView.ModifyChat(cmd.cmdcode, cmd.idch, cmd.dest, message, cmd);
                            break;
                        case OCCommandType.MESSCHAT:
                            chatView.ModifyChat(cmd.cmdcode, cmd.idch, null, message, cmd);
                            break;
                        case OCCommandType.EXCEPTION:
                            LogMsg($"Помилка {message}");
                            break;
                        case OCCommandType.REGISTERED:
                            ShowLogin();
                            MessageBox.Show("Акаунт створено успішно! Тепер увійдіть.");
                            break;
                        case OCCommandType.CHATDROP:
                            chatView.RemoveChat(int.Parse(message));
                            break;
                        default:
                            LogMsg($"Невідома команда {cmd.cmdcode}");
                            break;
                    }
                }
                catch (SocketException ex)
                {
                    LogMsg($"MainWindow SocketException exception: {ex.Message}");
                }
                catch (JsonException ex)
                {
                    LogMsg($"MainWindow message exception: {ex.Message} : {message}");
                }
                catch (Exception ex)
                {
                    LogMsg($"MainWindow {cmd?.cmdcode} exception: {ex.Message} : {message}");
                }
            }
        }
        public void ShowLogin()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                MainContent.Content = statusChat = new LoginView(this);
            });
        }

        public void ShowRegister()
        {
            MainContent.Content = statusChat  = new RegisterView(this);
        }

        public void ShowChat()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                MainContent.Content = statusChat = chatView;
                addgrpView = null;
            });
        }
        public void ShowAddGroup()
        {
            MainContent.Content = statusChat = addgrpView = new AddGroup(this);
        }
    }
}