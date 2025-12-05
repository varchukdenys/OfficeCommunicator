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
    /// Передача повідомлення користувачу без чату
    /// </summary>
    public class CmdMESSAGE: CmdOCCmmand
    {
        public CmdMESSAGE(OCServerState oCState, IConfiguration conf):base(oCState, conf) { }
        private async Task<OCProxyRslt> msgSaveChat(string UserSource, string UserTarget, string Message)
        {
            await using var conn = new NpgsqlConnection(_connStr);
            await conn.OpenAsync();

            string sql = "CREATE TEMPORARY TABLE tmp_mess AS "
                + " SELECT add_message2chat(@p_source,@p_targt,@p_message) idmess; "
                + " SELECT id,chat_id,created_at FROM message WHERE id=(SELECT idmess FROM tmp_mess);";
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("p_source", UserSource);
            cmd.Parameters.AddWithValue("p_targt", UserTarget);
            cmd.Parameters.AddWithValue("p_message", Message);

            await using var reader = await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new OCProxyRslt
                {
                    id = reader.GetInt32(0),
                    idch = reader.GetInt32(1),
                    cmdtm = ((DateTime)reader.GetDateTime(2)).ToString("dd.MM.yyyy HH:mm:ss")
                };
            }
            else throw new Exception("Невідома помилка.");
        }

        public override async void Execute(OCConnect conn, OCProxyCmd cmd, string message)
        {
            try
            {
                OCProxyRslt _cmdrslt = null;
                try
                {
                    _cmdrslt = await msgSaveChat(conn.oLogin, cmd.dest, message);
                    _cmdrslt.fromu = conn.oLogin;
                }
                catch (Exception ex)
                {
                    _ = conn.outStream.OCSendMessage(OCCommandType.EXCEPTION, cmd.dest, "Повідомлення не передано: " + ex.Message);
                    return;
                }
                _ = oCState.OCForward(conn, cmd, message, _cmdrslt);
                //підтвердимо успішне передачу повідомлення
                _ = conn.outStream.OCSendMessage(OCCommandType.FORWARD, cmd.dest, message, _cmdrslt);
            }
            catch (Exception ex)
            {
                _ = conn.outStream.OCSendMessage(OCCommandType.EXCEPTION, cmd.dest, ex.Message);
            }
        }
    }
}
