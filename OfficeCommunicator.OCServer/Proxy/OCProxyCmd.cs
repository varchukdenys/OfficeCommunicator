using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OfficeCommunicator.OCServer.Proxy
{
    public class OCProxyRslt
    {
        /// <summary>
        /// Ідентифікатор створеного командою об'єкта
        /// </summary>
        public int id;
        /// <summary>
        /// Ідентифікатор чату
        /// </summary>
        public int idch;
        /// <summary>
        /// Дата+Час виконання команди сервером
        /// </summary>
        public string cmdtm;
        /// <summary>
        /// Отримувач
        /// </summary>
        public string[] targets;
        /// <summary>
        /// Відпраник
        /// </summary>
        public string fromu;
    }
    public class OCProxyCmd : OCProxyRslt
    {
        /// <summary>
        /// Команда
        /// </summary>
        public OCCommandType cmdcode;
        /// <summary>
        /// Розмір повідомлення
        /// </summary>
        public int cmdsize;
        /// <summary>
        /// Ідентифікатор призначення (користувач,чат)
        /// </summary>
        public string dest;
    }
}
