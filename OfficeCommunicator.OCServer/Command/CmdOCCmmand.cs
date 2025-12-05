using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OfficeCommunicator.OCServer.Proxy;

namespace OfficeCommunicator.OCServer.Command
{
    public abstract class CmdOCCmmand
    {
        protected OCServerState oCState;
        protected string _connStr;

        public CmdOCCmmand(OCServerState oCState, IConfiguration conf)
        {
            this.oCState = oCState;
            _connStr = conf.GetConnectionString("DbAgent");
        }
        public abstract void Execute(OCConnect conn, OCProxyCmd cmd, string message);
    }
}
