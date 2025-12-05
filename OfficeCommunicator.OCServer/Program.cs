using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.EventLog;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using OfficeCommunicator.OCServer.Command;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Reflection.PortableExecutable;
using System.Runtime.Versioning;
using System.Text;
using static System.Formats.Asn1.AsnWriter;

namespace OfficeCommunicator.OCServer
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var host = CreateHostBuilder(args).Build();
            await host.RunAsync();
        }
        public static IHostBuilder CreateHostBuilder(string[] args) =>
                Host.CreateDefaultBuilder(args).ConfigureServices((hostContext, services) =>
                {
                    services.AddSingleton<IConfiguration>(provider => hostContext.Configuration);
                    services.AddSingleton<Collection<OCConnect>>();
                    services.AddSingleton<OCServerState>();
                    services.AddSingleton<OCCommands>();

                    //–еЇструЇмо в DI команди серверу
                    services.AddSingleton<CmdLOGIN>();
                    services.AddSingleton<CmdMESSAGE>();
                    services.AddSingleton<CmdMESSCHAT>();
                    services.AddSingleton<CmdREGISTERED>();
                    services.AddSingleton<CmdCHATHIST>();
                    services.AddSingleton<CmdCHATREGT>();
                    services.AddSingleton<CmdCHATDROP>();
                    services.AddSingleton<CmdUSERLIST>();

                    services.AddHostedService<OCServer>();
                });
}
}