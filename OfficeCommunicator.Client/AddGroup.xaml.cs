using OfficeCommunicator.OCServer;
using OfficeCommunicator.OCServer.Proxy;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace OfficeCommunicator.Client
{
    public partial class AddGroup : UserControl, IStatusChat, IFilterAction
    {
        private MainWindow _mainWindow;
        public List<ChatContactChk> chatList;
        public List<ChatContactChk> unfilterChatList;
        private SearhContact srch;

        public AddGroup(MainWindow mainWindow)
        {
            InitializeComponent();
            srch = new SearhContact(this);
            _mainWindow = mainWindow;
            DataContext = this;

            chatList = new List<ChatContactChk>();
        }
        public void SetStatusChat(string message)
        {
            StatusText.Text = message;
            StatusText.Visibility = Visibility.Visible;
        }
        private void ChatListFilter_KeyDown(object sender, KeyEventArgs e)
        {
            srch.ChatListFilter_KeyDown(sender, e);
        }
        public void FilterChatAction()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (unfilterChatList == null) unfilterChatList = chatList;
                if (string.IsNullOrEmpty(UserListFilter.Text))
                {
                    chatList = unfilterChatList;
                }
                else
                    chatList = unfilterChatList.Where(x => x.ContactName.ToLower().IndexOf(UserListFilter.Text.ToLower()) >= 0).ToList();
                ChatListBox.ItemsSource = null;
                ChatListBox.ItemsSource = chatList;
            });
        }

        private void ChatHistory_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            double oldWidth = e.PreviousSize.Width;
            double newWidth = e.NewSize.Width;
            double oldHeight = e.PreviousSize.Height;
            double newHeight = e.NewSize.Height;

        }
        private async void GroupAdd_Click(object sender, RoutedEventArgs e)
        {
            ChatContact _chat = ChatListBox.SelectedItem as ChatContactChk;
            try
            {
                if (string.IsNullOrEmpty(GroupName.Text) || GroupName.Text.Length < 3) { SetStatusChat("Довжина назви чату має перевищувати 3 символи"); return; }
                if(GroupName.Text.Contains(",")) { SetStatusChat("Назва групи не може містити символ \",\""); return; }
                var _chatlist = string.Join(',', chatList.Where(x=>x.IsChecked).Select(x=>x.ContactName).ToList());
                if(string.IsNullOrEmpty(_chatlist)) { SetStatusChat("Не обрано жодного учасника"); return; }
                StatusText.Visibility = Visibility.Collapsed;
                var response = await _mainWindow.outStream.OCSendMessage(OCCommandType.CHATREGT, GroupName.Text, _chatlist);
                _mainWindow.ShowChat();
            }
            catch
            {
                SetStatusChat("Сервер недоступний");
            }
        }
        private void GoBack_Click(object sender, RoutedEventArgs e)
        {
            _mainWindow.ShowChat();
        }
        public void AddUser(string chatName, OCCommandType cmdtype)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                foreach (var _name in chatName.Split(','))
                {
                    if (_name == _mainWindow.oLogin) continue;
                    var _chat = chatList.Find(o => { return o.ContactName == _name; });
                    if (_chat == null)
                    {
                        var cont = new ChatContactChk { ContactName = _name, bUser = cmdtype == OCCommandType.USERLIST };
                        chatList.Add(cont);
                    }
                }
                ChatListBox.ItemsSource = null;
                ChatListBox.ItemsSource = chatList;
            });
        }

    }
}
