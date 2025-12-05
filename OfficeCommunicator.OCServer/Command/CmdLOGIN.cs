using Newtonsoft.Json;
using Npgsql;
using OfficeCommunicator.OCServer.Proxy;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using System.Security.Cryptography;

namespace OfficeCommunicator.OCServer.Command
{
    /// <summary>
    /// Авторизація підключення
    /// </summary>
    public class CmdLOGIN : CmdOCCmmand
    {
        public CmdLOGIN(OCServerState oCState, IConfiguration conf) : base(oCState, conf) { }
        private async Task usrLogin(string Username, string Password)
        {
            await using var conn = new NpgsqlConnection(_connStr);
            await conn.OpenAsync();

            string sql = "SELECT id, passwordhash FROM users WHERE username = @u";
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("u", Username);

            await using var reader = await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                int dbId = reader.GetInt32(0);
                string dbHash = reader.GetString(1);

                if (HashPassword(Password) != dbHash)
                {
                    throw new Exception("Невірний пароль користувача.");
                }
            }
            else throw new Exception("Користувач не знайдений.");

        }
        private async Task<List<OCProxyChat>> chat4User(string UserSource)
        {
            List<OCProxyChat> chatlist = new List<OCProxyChat>();
            await using var conn = new NpgsqlConnection(_connStr);
            await conn.OpenAsync();

            string sql = "WITH cte_uchat AS (SELECT uch.chat_id,uch.user_id FROM chat ch,user_chat uch,users u "
                        + " WHERE uch.chat_id=ch.id AND uch.user_id=u.id AND u.username=@p_source AND ch.chattype='U') "
                        + " SELECT t.chat_id,u.username FROM cte_uchat t,user_chat uch,users u "
                        + " WHERE uch.chat_id=t.chat_id AND u.id=uch.user_id AND u.username<>@p_source "
                        + " UNION ALL "
                        + " SELECT ch.id,ch.chatname FROM chat ch,user_chat uch,users u "
                        + " WHERE uch.chat_id=ch.id AND uch.user_id=u.id AND u.username=@p_source AND ch.chattype='G'";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("p_source", UserSource);

            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                chatlist.Add(new OCProxyChat
                {
                    chat_id = reader.GetInt32(0),
                    chat_name = reader.GetString(1),
                });
            }
            ;
            return chatlist;
        }

        string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }

        public override async void Execute(OCConnect conn, OCProxyCmd cmd, string message)
        {
            List<OCProxyChat> _chats = null;
            string _oChats;
            string _oLogins;

            try
            {
                await usrLogin(cmd.dest, message);
                _chats = await chat4User(cmd.dest);
            }
            catch (Exception ex)
            {
                await conn.outStream.OCSendMessage(OCCommandType.EXCEPTION, cmd.dest, ex.Message);
                return;
            }
            //Відправляємо повідомлення "В мережі" всім учасникам в стані "В мережі"
            conn.oLogin = cmd.dest;
            cmd.cmdsize = conn.oLogin.Length;
            cmd.cmdcode = OCCommandType.CHATUSER;
            await oCState.OCBrodcast(conn, cmd, conn.oLogin);
            if (_chats?.Count() > 0)
            {
                //Завантажимо новій авторизації перелік чатів
                _oChats = JsonConvert.SerializeObject(_chats);
                await conn.outStream.OCSendMessage(OCCommandType.CHATLIST, cmd.dest, _oChats, null, conn.LogMsg);
            }

            //Завантажимо новій авторизації перелік учасників "В мережі"
            _oLogins = string.Join(',', oCState.oCConnects.Where(x => !string.IsNullOrEmpty(x.oLogin) && x.oLogin != conn.oLogin).Select(x => x.oLogin).ToArray());
            if (string.IsNullOrEmpty(_oLogins)) _oLogins = cmd.dest;
            await conn.outStream.OCSendMessage(OCCommandType.LOGIN, cmd.dest, _oLogins, null, conn.LogMsg);
        }
    }
}
