using Newtonsoft.Json;
using OfficeCommunicator.OCServer;
using OfficeCommunicator.OCServer.Proxy;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Configuration;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Reflection;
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
using System.Windows.Threading;

namespace OfficeCommunicator.Client
{
    public partial class ChatView : UserControl, IStatusChat, IFilterAction
    {
        private MainWindow _mainWindow;
        public List<ChatContact> unfilterChatList;
        public List<ChatContact> chatList;
        public Dictionary<int, List<ChatHistory>> chatHistorys;
        private SearhContact srch;

        public ChatView(MainWindow mainWindow)
        {
            InitializeComponent();
            srch = new SearhContact(this);
            this.Focusable = true;
            this.Focus();

            _mainWindow = mainWindow;
            DataContext = this;

            chatList = new List<ChatContact>();
            unfilterChatList = null;
            chatHistorys = new Dictionary<int, List<ChatHistory>>();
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
                if (string.IsNullOrEmpty(ChatListFilter.Text))
                {
                    chatList = unfilterChatList;
                }
                else
                    chatList = unfilterChatList.Where(x => x.ContactName.ToLower().IndexOf(ChatListFilter.Text.ToLower()) >= 0).ToList();
                ChatListBox.ItemsSource = null;
                ChatListBox.ItemsSource = chatList;
            });
        }
        public void SetStatusChat(string message)
        {
            StatusText.Text = message;
            StatusText.Visibility = Visibility.Visible;
        }

        public void AddUser(string chatName, OCCommandType cmdtype, int? chat_id = null)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                int brefresh = 0;
                string statusOnline = "В мережі";
                foreach (var _name in chatName.Split(','))
                {
                    if(_name == _mainWindow.oLogin) continue;
                    var _chat = chatList.Find(o => { return o.ContactName == _name; });
                    if (_chat == null )
                    {
                        var cont = new ChatContact { ContactName = _name, chat_id= chat_id, Status = cmdtype != OCCommandType.CHATLIST && cmdtype != OCCommandType.CHATREGT ? statusOnline : null, bUser = cmdtype == OCCommandType.CHATLIST || cmdtype == OCCommandType.CHATREGT };
                        chatList.Add(cont);
                        brefresh |= 1;
                    } 
                    else if (cmdtype != OCCommandType.CHATLIST && cmdtype != OCCommandType.CHATREGT)
                    {
                        _chat.Status = statusOnline;
                        brefresh |= 2;
                    }
                }
                if (brefresh>0)
                {
                    if ((brefresh & 1) == 1)
                    {
                        ChatListBox.ItemsSource = null;
                        ChatListBox.ItemsSource = chatList;
                    }
                    if ((brefresh & 2) == 2) ChatListBox.Items.Refresh();
                }
            });
        }
        public void AddChats(string chats, OCCommandType cmdtype)
        {
            if (string.IsNullOrEmpty(chats)) return;
            var _addchats = JsonConvert.DeserializeObject<OCProxyChat[]>(chats);
            Application.Current.Dispatcher.Invoke(() =>
            {
                int brefresh = 0;
                string statusOnline = "В мережі";
                foreach (var chat in _addchats)
                {
                    if (chat.chat_name == _mainWindow.oLogin) continue;
                    var _chat = chatList.Find(o => { return o.ContactName == chat.chat_name; });
                    if (_chat == null)
                    {
                        var cont = new ChatContact { chat_id=chat.chat_id, ContactName = chat.chat_name, bUser = cmdtype == OCCommandType.CHATLIST };
                        chatList.Add(cont);
                        brefresh |= 1;
                    }
                    else if (cmdtype != OCCommandType.CHATLIST)
                    {
                        _chat.Status = statusOnline;
                        brefresh |= 2;
                    }
                }
                if (brefresh > 0)
                {
                    if ((brefresh & 1) == 1)
                    {
                        ChatListBox.ItemsSource = null;
                        ChatListBox.ItemsSource = chatList;
                    }
                    if ((brefresh & 2) == 2) ChatListBox.Items.Refresh();
                }
            });
        }
        public void RemoveConnect(string chatName)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                var _chat = chatList.Find(o => { return o.ContactName == chatName; });
                if (_chat != null )
                {
                    if (!_chat.bUser)
                    {
                        //Видаляємо, якщо чат з цим користувачем відсутній
                        chatList.Remove(_chat);
                        ChatListBox.ItemsSource = null;
                        ChatListBox.ItemsSource = chatList;
                    }
                    else
                    {
                        //Змінюємо стан, якщо чат з цим користувачем є
                        _chat.Status = null;
                        ChatListBox.Items.Refresh();
                    }
                }
            });
        }
        public void RemoveChat(int ChatId)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                var _chat = chatList.Find(o => { return o.chat_id == ChatId; });
                if (_chat != null)
                {
                        //Видаляємо, якщо чат з цим користувачем відсутній
                        chatList.Remove(_chat);
                        ChatListBox.ItemsSource = null;
                        ChatListBox.ItemsSource = chatList;
                    if (chatHistorys.ContainsKey(ChatId)) chatHistorys.Remove(ChatId);

                }
            });
        }
        public void ModifyChat(OCCommandType cmdType, int chatId, string chatName, string message, OCProxyRslt cmdrslt = null)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                int _chatidx;
                int chatIdhist = chatId;
                if (!string.IsNullOrEmpty(chatName))
                {
                    _chatidx = chatList.FindIndex(o => { return o.ContactName == chatName && (!o.chat_id.HasValue || o.chat_id == chatId); });
                    chatList[_chatidx].chat_id = chatIdhist;
                }
                else
                {
                    _chatidx = chatList.FindIndex(o => { return o.chat_id == chatId; });
                }

                if (_chatidx >= 0)
                {
                    ChatContact _chat = ChatListBox.Items.GetItemAt(_chatidx) as ChatContact;
                    ChatHistory _hist = null;
                    if (_chat != null)
                    {
                        _chat.LastMessage = message;
                        _chat.bUser = true;
                        ChatListBox.Items.Refresh();
                        if (cmdType == OCCommandType.FORWARD)
                        {
                            _hist = new ChatHistory
                            {
                                outcommsg = message,
                                outcomid = cmdrslt.id,
                                outcomtm = cmdrslt.cmdtm
                            };
                        }
                        else if (cmdType == OCCommandType.MESSAGE || cmdType == OCCommandType.MESSCHAT)
                        {
                            _hist = new ChatHistory
                            {
                                incommsg = message,
                                incomid = cmdrslt.id,
                                incomtm = cmdrslt.cmdtm,
                                fromusr = cmdrslt.fromu
                            };
                        }
                        if (_hist != null)
                        {
                            //Додаємо тільки якщо історя вже завантажена з серверу(вже переключалися на чат)
                            if (chatHistorys.ContainsKey(chatIdhist)) chatHistorys[chatIdhist].Add(_hist);
                        }
                    }
                    if (ChatListBox.SelectedItem != null)
                    {
                        var _chati = (ChatContact)ChatListBox.SelectedItem;
                        if (_chati.chat_id == chatIdhist)
                        {
                            ChatHistoryBox.ItemsSource = null;
                            if (_hist != null && chatHistorys.ContainsKey(chatIdhist)) ChatHistoryBox.ItemsSource = chatHistorys[chatIdhist];
                            ChatHistory_TargetUpdated();
                        }
                    }
                    if (cmdType == OCCommandType.FORWARD)
                    {
                        MessageSend.Text = string.Empty;
                        StatusText.Visibility = Visibility.Collapsed;
                    }

                }
            });
        }
        public void AddHistory(string history, string chatName, OCCommandType cmdtype)
        {
            int _chatid;
            if (!int.TryParse(chatName, out _chatid)) { SetStatusChat($"Некоректне посилання {chatName}"); return; }
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (!chatHistorys.ContainsKey(_chatid))
                {
                    chatHistorys.Add(_chatid, new List<ChatHistory>());
                }
                else chatHistorys[_chatid].Clear();
                var msgs = JsonConvert.DeserializeObject<OCProxyMsg[]>(history);
                foreach (var msg in msgs)
                {
                    chatHistorys[_chatid].Add(new ChatHistory
                    {
                        incommsg = msg.username != _mainWindow.oLogin ? msg.msg : null,
                        incomid = msg.username != _mainWindow.oLogin ? msg.idmsg : null,
                        incomtm = msg.username != _mainWindow.oLogin ? msg.tm : null,
                        fromusr = msg.username != _mainWindow.oLogin ? msg.fromu : null,

                        outcommsg = msg.username == _mainWindow.oLogin ? msg.msg : null,
                        outcomid = msg.username == _mainWindow.oLogin ? msg.idmsg : null,
                        outcomtm = msg.username == _mainWindow.oLogin ? msg.tm : null
                    });
                }
                ChatHistoryBox.ItemsSource = null;
                ChatHistoryBox.ItemsSource = chatHistorys[_chatid];
                ChatHistory_TargetUpdated();

            });
        }
        private void ChatHistory_TargetUpdated()
        {
            if (ChatHistoryBox.Items.Count > 0)
            {
                var pos = ChatHistoryBox.Items.Count - 1;
                ChatHistoryBox.ScrollIntoView(ChatHistoryBox.Items[pos]);
            }
        }
        private async void ChatListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            StatusText.Visibility = Visibility.Collapsed;
            if (ChatListBox.SelectedItem == null)
            {
                ButtonSend.Visibility = Visibility.Collapsed;
                MessageSend.Visibility = Visibility.Collapsed;
                ChatHistoryBox.Visibility = Visibility.Collapsed;
                ChatPrompt.Visibility = Visibility.Visible;
            }
            else
            {
                ButtonSend.Visibility = Visibility.Visible;
                MessageSend.Visibility = Visibility.Visible;
                ChatHistoryBox.Visibility = Visibility.Visible;
                ChatPrompt.Visibility = Visibility.Collapsed;

                ChatHistoryBox.ItemsSource = null;
                var _chat_id = ((ChatContact)ChatListBox.SelectedItem).chat_id;
                if (!_chat_id.HasValue)
                {
                    return;
                }
                if (!chatHistorys.ContainsKey((int)_chat_id))
                {
                    chatHistorys.Add((int)_chat_id, new List<ChatHistory>());
                    //Завантажуємо історію чту з серверу (відправимо запит)
                    var response = await _mainWindow.outStream.OCSendMessage(OCCommandType.CHATHIST, _chat_id.ToString(), _chat_id.ToString());

                } else
                {
                    ChatHistoryBox.ItemsSource = chatHistorys[(int)_chat_id];
                    ChatHistory_TargetUpdated();
                }
            }
        }
        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            ChatContact _chat = ChatListBox.SelectedItem as ChatContact;
            try
            {
                if(_chat.chat_id.HasValue)
                    await _mainWindow.outStream.OCSendMessage(OCCommandType.MESSCHAT, _chat.chat_id.ToString(), MessageSend.Text);
                else
                    await _mainWindow.outStream.OCSendMessage(OCCommandType.MESSAGE, _chat.ContactName, MessageSend.Text);
            }
            catch
            {
                SetStatusChat("Сервер недоступний");
            }
        }
        
        private async void GroupAdd_Click(object sender, RoutedEventArgs e)
        {
            _mainWindow.ShowAddGroup();
            try
            {
                var response = await _mainWindow.outStream.OCSendMessage(OCCommandType.USERLIST, _mainWindow.oLogin, _mainWindow.oLogin);
            }
            catch
            {
                SetStatusChat("Сервер недоступний");
            }
        }
        private async void GroupDrop_Click(object sender, RoutedEventArgs e)
        {
            if (ChatListBox.SelectedItem == null) { SetStatusChat("Не обрано чат для видалення."); return;}
            var _chati = (ChatContact)ChatListBox.SelectedItem;
            if(!_chati.chat_id.HasValue) { SetStatusChat("Не можна видалити користувача."); return; }
            try
            {
                var response = await _mainWindow.outStream.OCSendMessage(OCCommandType.CHATDROP, _chati.chat_id.ToString(), _chati.chat_id.ToString());
            }
            catch
            {
                SetStatusChat("Сервер недоступний");
            }
        }

        // Helper method to find a named visual child within a dependency object
        private T FindVisualChild<T>(DependencyObject parent, string childName) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                if (child is T typedChild && (child as FrameworkElement)?.Name == childName)
                {
                    return typedChild;
                }
                else
                {
                    T foundChild = FindVisualChild<T>(child, childName);
                    if (foundChild != null) return foundChild;
                }
            }
            return null;
        }
        private void ResizeItem(object sender, double newWidth)
        {
            ListBox listBox = sender as ListBox;
            if (listBox == null) return;

            // Iterate through each item in the ListBox
            foreach (var item in listBox.Items)
            {
                // Get the ListBoxItem container for the current item
                ListBoxItem listItem = listBox.ItemContainerGenerator.ContainerFromItem(item) as ListBoxItem;
                if (listItem == null) continue;

                // Find the Grid within the ItemTemplate
                Grid itemGrid = FindVisualChild<Grid>(listItem, "ChatHistoryGrid");
                if (itemGrid == null) continue;

                // Update the ColumnDefinitions
                if (itemGrid.ColumnDefinitions.Count >= 2)
                {
                    itemGrid.ColumnDefinitions[0].Width = new GridLength(newWidth / 2 - 20);
                    itemGrid.ColumnDefinitions[1].Width = new GridLength(newWidth / 2 - 20);
                }
            }

        }
        private void ChatHistory_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            double oldWidth = e.PreviousSize.Width;
            double newWidth = e.NewSize.Width;
            double oldHeight = e.PreviousSize.Height;
            double newHeight = e.NewSize.Height;

            ResizeItem(sender, newWidth);
            ChatHistory._column1Width = newWidth / 2 - 20;
            ChatHistory_TargetUpdated();
        }
    }
}