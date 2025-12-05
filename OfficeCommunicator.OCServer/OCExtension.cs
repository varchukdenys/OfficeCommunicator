using Newtonsoft.Json;
using OfficeCommunicator.OCServer.Proxy;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace OfficeCommunicator.OCServer
{
    public static class OCExtension
    {
        static public async Task<OCProxyResp> OCSendMessage(this NetworkStream inStream, OCCommandType commandType, string destination, string message, OCProxyRslt cmdrslt = null, Action<string> callback = null)
        {
            byte[] respbuffer = new byte[4096];
            var req = new OCProxyCmd { cmdcode = commandType, dest = destination };
            if (cmdrslt != null)
            {
                req.id=cmdrslt.id;
                req.cmdtm = cmdrslt.cmdtm;
                req.idch = cmdrslt.idch;
                req.fromu = cmdrslt.fromu;
            }
            try
            {
                byte[] data = Encoding.UTF8.GetBytes(message);
                req.cmdsize = data.Length;
                var _cmd = JsonConvert.SerializeObject(req, new JsonSerializerSettings()
                {
                    NullValueHandling = NullValueHandling.Ignore
                });
                var sendmsg = Encoding.UTF8.GetBytes(_cmd + "\r\n\r\n");
                await inStream.WriteAsync(sendmsg, 0, sendmsg.Length);

                if (!string.IsNullOrEmpty(message) && message.Length > 0)
                {
                    sendmsg = Encoding.UTF8.GetBytes(message);
                    await inStream.WriteAsync(sendmsg, 0, sendmsg.Length);
                }
                if (callback != null) callback($"{_cmd} {message}");
                return new OCProxyResp { errcode = 0 };
            }
            catch (Exception ex)
            {
                return new OCProxyResp { errcode = 999, errmsg = ex.Message };
            }
        }

    }
}
