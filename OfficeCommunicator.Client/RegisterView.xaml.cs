using OfficeCommunicator.OCServer;
using OfficeCommunicator.OCServer.Proxy;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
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
using System.Net.Sockets;
using Newtonsoft.Json;

namespace OfficeCommunicator.Client
{
    public partial class RegisterView : UserControl, IStatusChat
    {        
        private MainWindow _mainWindow;
        public RegisterView(MainWindow mainWindow)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
        }
        public void SetStatusChat(string message)
        {
            StatusText.Foreground = Brushes.White;
            StatusText.Text = message;
            StatusText.Visibility = Visibility.Visible;
        }

        private async void Register_Click(object sender, RoutedEventArgs e)
        {
            string username = RegUsernameBox.Text.Trim();
            string password = RegPasswordBox.Password;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                SetStatusChat("Логін та пароль не можуть бути пустими!");
                return;
            }

            if (username.Length < 2 || username.Length > 32)
            {
                SetStatusChat("Логін має бути від 2 до 32 символів!");
                return;
            }
            if (username.Contains(",")) { SetStatusChat("Назва не може містити символ \",\""); return; }

            if (password.Length < 8 || password.Length > 32)
            {
                SetStatusChat("Пароль має бути від 8 до 32 символів!");
                return;
            }

            StatusText.Text = "Реєстрація...";
            StatusText.Foreground = Brushes.Orange;

            try
            {
                var response = await _mainWindow.outStream.OCSendMessage(OCCommandType.REGISTERED, username, password);

                if (response == null || response?.errcode > 0)
                {
                    SetStatusChat(response?.errmsg?? "Сервер недоступний");
                }
            }
            catch
            {
                SetStatusChat("Сервер недоступний");
            }
        }

        private void Login_Link_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            _mainWindow.ShowLogin();
        }
    }
}