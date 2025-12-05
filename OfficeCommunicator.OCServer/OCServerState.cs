using Newtonsoft.Json;
using OfficeCommunicator.OCServer.Proxy;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace OfficeCommunicator.OCServer
{
    /// <summary>
    /// Відстежуємо стан серверу
    /// </summary>
    public class OCServerState
    {
        private object _lock = new object();
        private int _count = 0;
        private ILogger<OCServerState> logger;
        public bool isRunning;
        private string oName;

        public Collection<OCConnect> oCConnects;

        public OCServerState(ILogger<OCServerState> logger,Collection<OCConnect> oCConnects) { 
            this.oCConnects = oCConnects;
            this.logger = logger;
            oName = nameof(OCServerState);
        }
        public Task AddOCConnect(OCConnect connect)
        {
            lock (_lock)
            {
                oCConnects.Add(connect);
                _count++;
                logger.LogInformation($"{oName} : Add connection. Total {_count}");
            }
            return Task.Run(() => connect.RunConnect());
        }
        public Task RemoveOCConnect(OCConnect connect)
        {
            lock (_lock)
            {
                oCConnects.Remove(connect);
                _count--;
                var _authname = string.IsNullOrEmpty(connect.oLogin) ? "Unauthorized": connect.oLogin;
                logger.LogInformation($"{oName} : Remove connection {connect.oLogin}. Total {_count}");
            }
            return Task.CompletedTask;
        }
        public async Task OCBrodcast(OCConnect oconn, OCProxyCmd cmd, string message, string[] userlist = null)
        {
            try
            {
                Collection<OCConnect> _oCConnects;
                lock (_lock)
                {
                    _oCConnects = oCConnects;
                }
                foreach (var conn in _oCConnects)
                {
                    if (string.IsNullOrEmpty(conn.oLogin) || conn.oLogin == oconn.oLogin) continue;
                    if (userlist != null && userlist.Where(x => x == conn.oLogin).Count() == 0) continue;
                    //Ознака реєстрації чату (групи) cmd.idch > 0 && cmd.id == 0
                    await conn.outStream.OCSendMessage(cmd.cmdcode, cmd.dest, message, cmd.idch > 0 && cmd.id == 0 ? new OCProxyRslt { idch = cmd.idch } : null);
                    logger.LogInformation($"OCBrodcast: {JsonConvert.SerializeObject(cmd, new JsonSerializerSettings() { NullValueHandling = NullValueHandling.Ignore })}: {message} to {conn.oLogin}");
                }
            }
            catch { }
        }
        public async Task OCForward(OCConnect oconn, OCProxyCmd cmd, string message, OCProxyRslt cmdrslt)
        {
            OCConnect conn;
            string[] _targets;
            if (cmdrslt.targets != null) 
                _targets = cmdrslt.targets;
            else
                _targets = new string[] { cmd.dest };
            foreach (var target in _targets)
            {
                lock (_lock)
                {
                    conn = oCConnects.Where(x => x.oLogin == target).FirstOrDefault();
                }
                if (conn == null) throw new Exception($"Отримувач {target} не знайдений");
                await conn.outStream.OCSendMessage(cmd.cmdcode, oconn.oLogin, message, cmdrslt);
                logger.LogInformation($"OCForward: {JsonConvert.SerializeObject(cmd, new JsonSerializerSettings() { NullValueHandling = NullValueHandling.Ignore })}: {message} to {conn.oLogin}");
            }
        }
    }
}
