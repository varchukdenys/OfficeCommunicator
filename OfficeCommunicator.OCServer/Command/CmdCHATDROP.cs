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
    /// Видалення чату. Видаляється тільки для користувача ініціатора
    /// </summary>
    public class CmdCHATDROP: CmdOCCmmand
    {
        public CmdCHATDROP(OCServerState oCState, IConfiguration conf) : base(oCState, conf) { }
        private async Task chatDrop(string ChatId, string UserName)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connStr);
                await conn.OpenAsync();

                string sql = string.Format("DO $$ BEGIN IF EXISTS(SELECT 1 FROM chat WHERE id={0} AND chattype='U') THEN RAISE EXCEPTION 'Не можна видалити чат з користувачем'; END IF; "
                            + " DELETE FROM user_chat WHERE chat_id={0} AND user_id=(SELECT id FROM users WHERE username='{1}'); END; $$;", int.Parse(ChatId), UserName.Replace("'", "''"));
                await using var cmd = new NpgsqlCommand(sql, conn);

                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public override async void Execute(OCConnect conn, OCProxyCmd cmd, string message)
        {
            try
            {
                await chatDrop(message, conn.oLogin);
            }
            catch (Exception ex)
            {
                _ = conn.outStream.OCSendMessage(OCCommandType.EXCEPTION, cmd.dest, ex.Message);
                return;
            }
            _ = conn.outStream.OCSendMessage(OCCommandType.CHATDROP, cmd.dest, cmd.dest);
        }
    }
}
