using Newtonsoft.Json;
using OfficeCommunicator.OCServer.Proxy;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace OfficeCommunicator.OCServer
{
    public class OCConnect
    {
        private CancellationToken stoppingToken;
        private OCServerState oCState;
        private ILogger<OCServer> logger;
        private OCCommands cmdexec;

        public TcpClient client;
        public string oLogin = string.Empty;
        public NetworkStream inpStream;
        public NetworkStream outStream;
        public OCConnect(
            TcpClient client,
            CancellationToken stoppingToken,
            OCServerState oCState,
            ILogger<OCServer> logger,
            OCCommands cmdexec) {
            this.stoppingToken = stoppingToken;
            this.oCState = oCState;
            this.client = client;
            this.logger = logger;
            this.cmdexec = cmdexec;
        }
        public void LogMsg(string message)
        {
            if (oCState.isRunning)
                logger.LogInformation(message);
        }
        public async void RunConnect()
        {
            inpStream = client.GetStream();
            outStream = client.GetStream();
            int bytesRead;

            while (oCState.isRunning && !stoppingToken.IsCancellationRequested)
            {
                bytesRead = 0;
                string message=string.Empty;
                OCProxyCmd cmd;
                try
                {
                    byte[] buffer = new byte[4096];
                    bytesRead = await inpStream.ReadAsync(buffer, 0, buffer.Length);

                    if (bytesRead == 0)
                    {
                        LogMsg($"OCConnect client disconnected");
                        break;
                    }

                    message = Encoding.UTF8.GetString(buffer);
                    cmd = JsonConvert.DeserializeObject<OCProxyCmd>(message);
                    //Зчитаємо повідомлення
                    if (cmd.cmdsize > 0)
                    {
                        byte[] msgbuf = new byte[cmd.cmdsize];
                        bytesRead = await inpStream.ReadAsync(msgbuf, 0, cmd.cmdsize);
                        message = Encoding.UTF8.GetString(msgbuf);
                    } else message=string.Empty;
                    
                    //Виконаємо команду
                    _ = cmdexec.Execute(this, cmd, message);
                }
                catch (SocketException ex)
                {
                    LogMsg($"OCConnect exception: {ex.Message}");
                }
                catch (JsonException ex)
                {
                    LogMsg($"OCConnect message exception: {ex.Message} : {message}");
                }
                catch (Exception ex)
                {
                    if (ex.InnerException != null && ex.InnerException.GetType() == typeof(SocketException))
                    {
                        LogMsg($"OCConnect exception: {((SocketException)ex.InnerException).ErrorCode} {ex.Message}");
                        //Завершуємо сесію - клієнт відєднався
                        _ = oCState.OCBrodcast(this, new OCProxyCmd { cmdcode = OCCommandType.DISCONNECT, dest = oLogin, cmdsize = oLogin.Length }, oLogin);
                        _ = oCState.RemoveOCConnect(this);
                        break;
                    } else
                    {
                        LogMsg($"OCConnect exception: {ex.Message}");
                    }
                }
            }
        }

    }
}
