using OfficeCommunicator.OCServer.Command;
using OfficeCommunicator.OCServer.Proxy;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OfficeCommunicator.OCServer
{
    /// <summary>
    /// Singleton в Dependency Injection, для вибору об'єкту соманди з DI
    /// </summary>
    public class OCCommands
    {
        private readonly IServiceProvider sp;
        const string constructCommand = "OfficeCommunicator.OCServer.Command.Cmd{0}";

        public OCCommands(IServiceProvider servProvider)
        {
            sp = servProvider;
        }
        public Task Execute(OCConnect target, OCProxyCmd cmd, string message)
        {
            Type type = Type.GetType(string.Format(constructCommand, cmd.cmdcode));
            CmdOCCmmand command;
            try
            {
                command = ActivatorUtilities.CreateInstance(sp, type) as CmdOCCmmand;
            }
            catch (TypeLoadException)
            {
                throw new Exception($"Команда '{cmd.cmdcode}' не розпізнана");
            }
            catch (Exception ex)
            {
                throw new Exception($"Команда '{cmd.cmdcode}' не може бути виконаною: {ex.Message}");
            }
            try
            {
                command.Execute(target, cmd, message);
            }
            catch (Exception ex)
            {
                throw new Exception($"{cmd.cmdcode} : {ex.Message}");
            }
            return Task.CompletedTask;
        }
    }
}
