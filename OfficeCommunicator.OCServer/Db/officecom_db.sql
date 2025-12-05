DROP TABLE IF EXISTS user_chat;
DROP TABLE IF EXISTS message;
DROP TABLE IF EXISTS users;
DROP TABLE IF EXISTS chat;
DROP TABLE IF EXISTS chat_type;

CREATE TABLE chat_type (
    chattype VARCHAR(1),
    chattypename VARCHAR,
    PRIMARY KEY (chattype)
);
INSERT INTO chat_type (chattype,chattypename) VALUES('U','Чат стоврений автоматично між двома користувачами');
INSERT INTO chat_type (chattype,chattypename) VALUES('G','Чат стоврений для групи користувачів');

CREATE TABLE chat (
    id SERIAL PRIMARY KEY,
    chattype VARCHAR(1) NOT NULL,
    chatname VARCHAR,
    FOREIGN KEY (chattype) REFERENCES chat_type(chattype)
);

CREATE INDEX idx_chat_chatname ON chat(chattype,chatname);

CREATE TABLE users (
    id SERIAL PRIMARY KEY,
    username VARCHAR NOT NULL UNIQUE,
    passwordhash VARCHAR NOT NULL
);

CREATE TABLE message (
    id SERIAL PRIMARY KEY,
    user_id INTEGER NOT NULL,
    chat_id INTEGER NOT NULL,
    msg TEXT,
    created_at TIMESTAMP DEFAULT NOW(),
    FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE,
    FOREIGN KEY (chat_id) REFERENCES chat(id) ON DELETE CASCADE
);

CREATE INDEX idx_message_chat_id_user_id_id ON message(chat_id,user_id,id);

CREATE TABLE user_chat (
    user_id INTEGER NOT NULL,
    chat_id INTEGER NOT NULL,
    PRIMARY KEY (user_id, chat_id),
    FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE,
    FOREIGN KEY (chat_id) REFERENCES chat(id) ON DELETE CASCADE,
    UNIQUE (chat_id,user_id)
);

CREATE OR REPLACE FUNCTION add_message2chat(
    p_source VARCHAR, --Ідентифікатор користувача ініціатора
    p_target VARCHAR, --Ідентифікатор користувача призначення
    p_message TEXT
)
RETURNS INT AS $$
DECLARE
    l_chat_id INT;
    l_source_userid INT;
    l_target_userid INT;
    l_message_id INT;
BEGIN
      SELECT id INTO l_source_userid FROM users WHERE username=p_source;
      IF NOT FOUND THEN
       RAISE EXCEPTION 'Відсутній користувач ініціатор: %', p_source;
      END IF;

    --Шукаємо назву серед чатів
    SELECT ch.id INTO l_chat_id 
    FROM chat ch,user_chat uch
    WHERE ch.chatname=p_target AND uch.chat_id=ch.id AND uch.user_id=l_source_userid AND ch.chattype='U';
    IF NOT FOUND THEN
      --Якщо не знайдено, то шукаємо такого користувача
      SELECT id INTO l_target_userid FROM users WHERE username=p_target;
      IF NOT FOUND THEN
       RAISE EXCEPTION 'Відсутній користувач призначення: %', p_target;
      END IF;
      --Якщо користувач є, шукаємо чат з ним
	SELECT sch.chat_id INTO l_chat_id 
	FROM user_chat sch,user_chat tch, chat ch
	WHERE sch.chat_id=tch.chat_id AND sch.user_id=l_source_userid AND tch.user_id=l_target_userid
		AND ch.id=sch.chat_id AND ch.chattype='U'
		AND NOT EXISTS(SELECT 1 FROM user_chat s WHERE s.chat_id=sch.chat_id AND NOT s.user_id IN (l_source_userid,l_target_userid));
	IF NOT FOUND THEN
		--Якщо не знайдено - створюємо неіменований чат
		INSERT INTO chat(chattype,chatname) VALUES('U',NULL)
		RETURNING id
		INTO l_chat_id;
		INSERT INTO user_chat(user_id,chat_id) VALUES(l_source_userid,l_chat_id);
		INSERT INTO user_chat(user_id,chat_id) VALUES(l_target_userid,l_chat_id);
	END IF;
    END IF;

    --Додаємо повідомлення до чату
    INSERT INTO message (user_id,chat_id, msg) VALUES(l_source_userid,l_chat_id,p_message)
    RETURNING id
    INTO l_message_id;
    RETURN l_message_id;
END;
$$ LANGUAGE plpgsql;


CREATE OR REPLACE FUNCTION add_chat(
    p_chatname VARCHAR, --Назва чату
    p_userlist TEXT --Перелік користувачів
)
RETURNS INT AS $$
DECLARE
    l_chat_id INT;
    l_uname VARCHAR;
BEGIN
      IF COALESCE(p_chatname,'')='' OR COALESCE(p_userlist,'')=''
        THEN
        RAISE EXCEPTION 'Відсутня назва або перелік користувачів';
      END IF;
      
      SELECT t INTO l_uname FROM string_to_table(p_userlist,',') t LEFT OUTER JOIN users u ON (u.username=t) WHERE u.username IS NULL;
      IF FOUND THEN
       RAISE EXCEPTION 'Відсутній користувач: % (%)', l_uname, p_userlist;
      END IF;

     SELECT u.username INTO l_uname FROM chat a, user_chat i, users u, string_to_table(p_userlist,',') t WHERE a.chatname=p_chatname AND i.chat_id=a.id AND u.id=i.user_id AND t=u.username;
     IF FOUND THEN
       RAISE EXCEPTION 'Чат "%" вже існує для користувача %', p_chatname, l_uname;
     END IF;
     IF EXISTS(SELECT 1 FROM users u WHERE u.username=p_chatname)
     THEN
       RAISE EXCEPTION 'Вже існує (користувач %)', p_chatname;
     END IF;

     --Іменований чат
     INSERT INTO chat(chattype,chatname) VALUES('G',p_chatname)
     RETURNING id
     INTO l_chat_id;
     INSERT INTO user_chat(user_id,chat_id) 
       SELECT u.id,l_chat_id FROM users u, string_to_table(p_userlist,',') t WHERE t=u.username;

    RETURN l_chat_id;
END;
$$ LANGUAGE plpgsql;

CREATE OR REPLACE FUNCTION add_message(
    p_source VARCHAR, --Ідентифікатор користувача ініціатора
    p_targetid INTEGER, --Ідентифікатор чату призначення
    p_message TEXT
)
RETURNS INT AS $$
DECLARE
    l_message_id INT;
BEGIN
      IF NOT EXISTS(SELECT 1 FROM users WHERE username=p_source)
      THEN
       RAISE EXCEPTION 'Відсутній користувач ініціатор: %', p_source;
      END IF;

    --Додаємо повідомлення до чату
    INSERT INTO message (user_id,chat_id, msg) 
     SELECT u.id,p_targetid,p_message FROM users u WHERE u.username=p_source
    RETURNING message.id
    INTO l_message_id;
    RETURN l_message_id;
END;
$$ LANGUAGE plpgsql;
