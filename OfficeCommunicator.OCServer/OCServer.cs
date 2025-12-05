using Microsoft.Extensions.Logging;
using OfficeCommunicator.OCServer;
using System.Net;
using System.Net.Sockets;

namespace OfficeCommunicator.OCServer
{
    public class OCServer : BackgroundService
    {
        private readonly ILogger<OCServer> _logger;
        private TcpListener _tcpListener = null;
        private OCServerState _oCState;
        private IConfiguration _conf;
        private OCCommands _cmdexec;
        public OCServer(ILogger<OCServer> logger,
                        IConfiguration conf,
                        OCServerState oCState,
                        OCCommands cmdexec)
        {
            _logger = logger;
            _oCState = oCState;
            _conf = conf;
            _cmdexec = cmdexec;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("OCServer starting.");
            try
            {
                int port;
                string sport = _conf["OCServer:port"];
                if (int.TryParse(sport, out port))
                {
                    _tcpListener = new TcpListener(IPAddress.Any, port);
                    _logger.LogInformation($"Прослуховування встановлено на порт :{port}");
                    _oCState.isRunning = true;
                }
                else
                {
                    _logger.LogInformation("Socket exception: Не задано порт прослуховування");
                }
                _tcpListener.Start();
                _oCState.isRunning = true;
            }
            catch (Exception ex) { _logger.LogInformation($"OCServer Start: {ex.Message}"); }
            _logger.LogInformation("OCServer started.");

            while (_oCState.isRunning && !stoppingToken.IsCancellationRequested)
            {
                try
                {
                    TcpClient client = await _tcpListener.AcceptTcpClientAsync();
                    _logger.LogInformation("Client connect accepted!");
                    _ = _oCState.AddOCConnect(new OCConnect(client, stoppingToken, _oCState, _logger, _cmdexec));
                }
                catch (SocketException ex)
                {
                    if (_oCState.isRunning)
                        _logger.LogInformation($"Socket exception: {ex.Message}");
                }              
            }
        }        

        public override Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("OCServer stopping.");
            _oCState.isRunning = false;
            _tcpListener.Stop();
            return Task.CompletedTask;
        }
        
    }
}
