using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OfficeCommunicator.OCServer.Proxy
{
    public class OCProxyChat
    {
        [JsonProperty("id")]
        public int chat_id;
        [JsonProperty("name")]
        public string chat_name;
    }
}
