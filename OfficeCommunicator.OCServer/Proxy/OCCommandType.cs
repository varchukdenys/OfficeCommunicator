using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OfficeCommunicator.OCServer.Proxy
{
    public enum OCCommandType
    {
        /// <summary>
        /// Нове підключення клієнта джо сервера (анонімне)
        /// </summary>
        CONNECT,
        /// <summary>
        /// Відключення клієнта від сервера (анонімне або авторизоване)
        /// </summary>
        DISCONNECT,
        /// <summary>
        /// Авторизація користувача
        /// </summary>
        LOGIN,
        /// <summary>
        /// Перелік зареєстрованих користувачів
        /// </summary>
        USERLIST,
        /// <summary>
        /// Створення нового чату на клієнті внаслідок авторизації на сервері нового користувача
        /// </summary>
        CHATUSER,
        /// <summary>
        /// Перелік чатів
        /// </summary>
        CHATLIST,
        /// <summary>
        /// Ісорія чату
        /// </summary>
        CHATHIST,
        /// <summary>
        /// Створення нового чату - групи
        /// </summary>
        CHATREGT,
        /// <summary>
        /// Видалення чату
        /// </summary>
        CHATDROP,
        /// <summary>
        /// Реєстрація користувача
        /// </summary>
        REGISTERED,
        /// <summary>
        /// Повідомлення до користувача без чату
        /// </summary>
        MESSAGE,
        /// <summary>
        /// Повідомлення до чату
        /// </summary>
        MESSCHAT,
        /// <summary>
        /// Виключення(помилка) виконання команди користувача з клієнта
        /// </summary>
        EXCEPTION,
        /// <summary>
        /// Повідомлення клієнту про успішну передачу повідомлення
        /// </summary>
        FORWARD
    }
}
