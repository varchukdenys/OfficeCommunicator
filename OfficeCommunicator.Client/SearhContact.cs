using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace OfficeCommunicator.Client
{
    public class SearhContact
    {
        private DispatcherTimer keyPressTimer;
        private const int DelayMilliseconds = 400;
        private IFilterAction srch;
        public SearhContact(IFilterAction srch) {
            this.srch = srch;
            InitializeTimer();
        }

        private void InitializeTimer()
        {
            keyPressTimer = new DispatcherTimer();
            keyPressTimer.Interval = TimeSpan.FromMilliseconds(DelayMilliseconds);
            keyPressTimer.Tick += KeyPressTimer_Tick;
        }
        public void ChatListFilter_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.IsRepeat) return;
            keyPressTimer.Stop();
            keyPressTimer.Start();
        }

        private void KeyPressTimer_Tick(object sender, EventArgs e)
        {
            keyPressTimer.Stop();
            srch.FilterChatAction();
        }

    }
}
