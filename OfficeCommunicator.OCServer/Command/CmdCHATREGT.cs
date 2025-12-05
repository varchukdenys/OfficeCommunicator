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
    /// Створення/Реєстрація чату/групи
    /// </summary>
    public class CmdCHATREGT: CmdOCCmmand
    {
        public CmdCHATREGT(OCServerState oCState, IConfiguration conf) : base(oCState, conf) { }
        private async Task<int> chatRegister(string ChatName, string UserList)
        {
            int rslt;
            if (string.IsNullOrWhiteSpace(ChatName) || string.IsNullOrWhiteSpace(UserList))
                throw new Exception("ChatName and UserList cannot be empty");

            if (ChatName.Length < 3)
                throw new Exception("Username invalid length");

            try
            {
                await using var conn = new NpgsqlConnection(_connStr);
                await conn.OpenAsync();

                string sql = "SELECT add_chat(@p_chatname,@p_userlist) chat_id;";
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("p_chatname", ChatName);
                cmd.Parameters.AddWithValue("p_userlist", UserList);

                await using var reader = await cmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    rslt = reader.GetInt32(0);
                }
                else throw new Exception("Невідома помилка.");
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
            return rslt;
        }

        public override async void Execute(OCConnect conn, OCProxyCmd cmd, string message)
        {
            int _chat_id;
            try
            {
                _chat_id = await chatRegister(cmd.dest, message + "," + conn.oLogin);
            }
            catch (Exception ex)
            {
                _ = conn.outStream.OCSendMessage(OCCommandType.EXCEPTION, cmd.dest, ex.Message);
                return;
            }
            //Відправимо користувачам в мережі приєднання до чату
            cmd.cmdsize = cmd.dest.Length;
            cmd.cmdcode = OCCommandType.CHATREGT;
            cmd.idch = _chat_id;
            await oCState.OCBrodcast(conn, cmd, cmd.dest, message.Split(","));
            _ = conn.outStream.OCSendMessage(OCCommandType.CHATREGT, cmd.dest, cmd.dest, new OCProxyRslt { idch = _chat_id });
        }
    }
}
