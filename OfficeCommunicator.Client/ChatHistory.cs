using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OfficeCommunicator.OCServer.Proxy;

namespace OfficeCommunicator.Client
{
    public class ChatHistory
    {
        static public double _column1Width = 458;
        public double ChatColumnWidth
        {
            get => _column1Width;
            set
            {
                _column1Width = value;
                OnPropertyChanged("ChatColumnWidth");
            }
        }
        public int? incomid;
        public string incommsg { get; set; }
        public string incomtm { get; set; }
        public string fromusr { get; set; }

        public int? outcomid;
        public string outcommsg { get; set; }
        public string outcomtm { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
