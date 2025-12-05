using Npgsql;
using OfficeCommunicator.OCServer.Proxy;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Security.Cryptography;

namespace OfficeCommunicator.OCServer.Command
{
    /// <summary>
    /// Реєстрація користувача
    /// </summary>
    public class CmdREGISTERED: CmdOCCmmand
    {
        public CmdREGISTERED(OCServerState oCState, IConfiguration conf) : base(oCState, conf) { }
        string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }

        private async Task usrRegister(string Username, string Password)
        {
            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
                throw new Exception("Username and Password cannot be empty");

            if (Username.Length < 2 || Username.Length > 32)
                throw new Exception("Username invalid length >32 or <2");

            if (Password.Length < 8 || Password.Length > 32)
                throw new Exception("Password invalid length >32 or <8");

            try
            {
                string passwordHash = HashPassword(Password);

                await using var conn = new NpgsqlConnection(_connStr);
                await conn.OpenAsync();

                string sql = "INSERT INTO users (username, passwordhash) VALUES (@u, @p)";
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("u", Username);
                cmd.Parameters.AddWithValue("p", passwordHash);

                await cmd.ExecuteNonQueryAsync();
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                throw new Exception("Username already exists");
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
                await usrRegister(cmd.dest, message);
            }
            catch (Exception ex)
            {
                _ = conn.outStream.OCSendMessage(OCCommandType.EXCEPTION, cmd.dest, ex.Message);
                return;
            }
            _ = conn.outStream.OCSendMessage(OCCommandType.REGISTERED, cmd.dest, cmd.cmdcode.ToString());
        }
    }
}
