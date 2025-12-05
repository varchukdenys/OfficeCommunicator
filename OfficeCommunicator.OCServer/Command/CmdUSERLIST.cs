using Npgsql;
using OfficeCommunicator.OCServer.Proxy;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OfficeCommunicator.OCServer.Command
{
    /// <summary>
    /// Отримання переліку користувачів з БД
    /// </summary>
    public class CmdUSERLIST: CmdOCCmmand
    {
        public CmdUSERLIST(OCServerState oCState, IConfiguration conf) : base(oCState, conf) { }
        private async Task<List<OCProxyChat>> userList(string UserSource)
        {
            List<OCProxyChat> chatlist = new List<OCProxyChat>();
            await using var conn = new NpgsqlConnection(_connStr);
            await conn.OpenAsync();

            // Завантажуємо тільки неіменовані чати(користувач-користувач)
            string sql = "SELECT username FROM users ";

            await using var cmd = new NpgsqlCommand(sql, conn);

            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var _uname = reader.GetString(0);
                if (_uname == UserSource) continue;
                chatlist.Add(new OCProxyChat
                {
                    chat_name = reader.GetString(0)
                });
            }
            ;
            return chatlist;
        }

        public override async void Execute(OCConnect conn, OCProxyCmd cmd, string message)
        {
            List<OCProxyChat> _chats = null;
            string _oLogins;
            try
            {
                _chats = await userList(conn.oLogin);
            }
            catch (Exception ex)
            {
                await conn.outStream.OCSendMessage(OCCommandType.EXCEPTION, cmd.dest, ex.Message);
                return;
            }
            if (_chats?.Count() > 0)
            {
                _oLogins = string.Join(',', _chats.Where(x => x.chat_name != conn.oLogin).Select(x => x.chat_name).ToArray());
                if (string.IsNullOrEmpty(_oLogins)) _oLogins = cmd.dest;
                await conn.outStream.OCSendMessage(OCCommandType.USERLIST, cmd.dest, _oLogins, null, conn.LogMsg);
            }

        }
    }
}
