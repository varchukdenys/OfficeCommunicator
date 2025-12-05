using OfficeCommunicator.OCServer;
using OfficeCommunicator.OCServer.Proxy;
using System;
using System.Collections.Generic;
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
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

namespace OfficeCommunicator.Client
{
    public partial class LoginView : UserControl, IStatusChat
    {
        private MainWindow _mainWindow;

        public LoginView(MainWindow mainWindow)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
        }
        public void SetStatusChat(string message)
        {
            StatusText.Text = message;
            StatusText.Visibility = Visibility.Visible;
        }

        private async void Login_Click(object sender, RoutedEventArgs e)
        {
            StatusText.Text = "Входимо...";
            if (string.IsNullOrEmpty(PasswordBox.Password)) { SetStatusChat("Не введений пароль"); return; }

            try
            {
                var response = await _mainWindow.outStream.OCSendMessage(OCCommandType.LOGIN, UsernameBox.Text, PasswordBox.Password);

                if (response == null || response?.errcode > 0)
                    SetStatusChat(response?.errmsg ?? "Сервер недоступний");
            }
            catch
            {
                SetStatusChat("Сервер недоступний");
            }
        }

        private void Register_Link_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            _mainWindow.ShowRegister();
        }
    }
}