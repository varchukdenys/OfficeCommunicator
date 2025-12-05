using Newtonsoft.Json;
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
    /// Завантаження історії чату з БД
    /// </summary>
    public class CmdCHATHIST: CmdOCCmmand
    {
        public CmdCHATHIST(OCServerState oCState, IConfiguration conf) : base(oCState, conf) { }
        private async Task<List<OCProxyMsg>> chatHistory(int ChatId)
        {
            List<OCProxyMsg> msgList = new List<OCProxyMsg>();
            await using var conn = new NpgsqlConnection(_connStr);
            await conn.OpenAsync();

            // Завантажуємо тільки неіменовані чати(користувач-користувач)
            string sql = "SELECT u.username, ut.id, ut.msg, ut.created_at, u.username "
                        + " FROM message ut, users u"
                        + " WHERE ut.chat_id=@p_chatid AND ut.user_id=u.id "
                        + " ORDER BY ut.id ";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("p_chatid", ChatId);

            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                msgList.Add(new OCProxyMsg
                {
                    username = reader.GetString(0),
                    idmsg = reader.GetInt32(1),
                    msg = reader.GetString(2),
                    tm = !reader.IsDBNull(3) ? ((DateTime)reader.GetDateTime(3)).ToString("dd.MM.yyyy HH:mm:ss") : null,
                    fromu = reader.GetString(4)
                });
            }
            ;
            return msgList;
        }

        public override async void Execute(OCConnect conn, OCProxyCmd cmd, string message)
        {
            List<OCProxyMsg> _hist = null;
            string _oHist;
            try
            {
                _hist = await chatHistory(int.Parse(cmd.dest));
            }
            catch (Exception ex)
            {
                await conn.outStream.OCSendMessage(OCCommandType.EXCEPTION, cmd.dest, ex.Message);
                return;
            }
            if (_hist?.Count() > 0) _oHist = JsonConvert.SerializeObject(_hist); else _oHist = null;
            await conn.outStream.OCSendMessage(OCCommandType.CHATHIST, cmd.dest, _oHist, null, conn.LogMsg);

        }
    }
}
