using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OfficeCommunicator.Client
{
    public class ChatContact
    {
        public int? chat_id {  get; set; }
        public string AvatarUrl { get; set; }
        public string ContactName { get; set; }
        public string LastMessage { get; set; }
        public string Status { get; set; }
        public bool bUser { get; set; } = false;
    }
}
