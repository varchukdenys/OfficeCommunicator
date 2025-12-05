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
    /// Передача повідомлення в чат
    /// </summary>
    public class CmdMESSCHAT: CmdOCCmmand
    {
        public CmdMESSCHAT(OCServerState oCState, IConfiguration conf) : base(oCState, conf) { }
        public async Task<OCProxyRslt> msgSave2Chat(string UserSource, int TargetId, string Message)
        {
            var rslt = new List<OCProxyRslt>();
            var users = new List<string>();
            await using var conn = new NpgsqlConnection(_connStr);
            await conn.OpenAsync();

            string sql = "CREATE TEMPORARY TABLE tmp_mess AS "
                + " SELECT add_message(@p_source,@p_targtid,@p_message) idmess; "
                + " SELECT m.id,m.chat_id,m.created_at,u.username FROM message m,user_chat t,users u "
                + " WHERE m.id=(SELECT idmess FROM tmp_mess s) AND t.chat_id=m.chat_id AND u.id=t.user_id AND u.username<>@p_source;";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("p_source", UserSource);
            cmd.Parameters.AddWithValue("p_targtid", TargetId);
            cmd.Parameters.AddWithValue("p_message", Message);

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                rslt.Add(new OCProxyRslt
                {
                    id = reader.GetInt32(0),
                    idch = reader.GetInt32(1),
                    cmdtm = ((DateTime)reader.GetDateTime(2)).ToString("dd.MM.yyyy HH:mm:ss")
                });
                users.Add(reader.GetString(3));
            }
            ;
            if (rslt.Count() == 0) throw new Exception("Невідома помилка.");
            var _out = rslt.FirstOrDefault();
            _out.targets = users.ToArray();
            return _out;
        }

        public override async void Execute(OCConnect conn, OCProxyCmd cmd, string message)
        {
            try
            {
                OCProxyRslt _cmdrslt = null;
                try
                {
                    _cmdrslt = await msgSave2Chat(conn.oLogin, int.Parse(cmd.dest), message);
                    _cmdrslt.fromu = conn.oLogin;
                }
                catch (Exception ex)
                {
                    _ = conn.outStream.OCSendMessage(OCCommandType.EXCEPTION, cmd.dest, "Повідомлення не передано: " + ex.Message);
                    return;
                }
                //Передаємо всім учасникам групи
                _ = oCState.OCForward(conn, cmd, message, _cmdrslt);
                //підтвердимо успішне передачу повідомлення
                _ = conn.outStream.OCSendMessage(OCCommandType.FORWARD, null, message, _cmdrslt);
            }
            catch (Exception ex)
            {
                _ = conn.outStream.OCSendMessage(OCCommandType.EXCEPTION, cmd.dest, ex.Message);
            }
        }
    }
}
