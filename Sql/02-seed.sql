DO $$
BEGIN
IF NOT EXISTS (SELECT 1 FROM app_meta WHERE key = 'seed-v1') THEN
    INSERT INTO users(login, password_hash, role) VALUES ('admin', '100000.uPRWUFxw8ASHiJ6JRLFEOw==.+4IdbYAc4MqeZu1y/ZmaS/1xLMyAZe5j1a9O2pfZMzQ=', 'Admin');
    INSERT INTO cards(name, color, value, is_action, image_path, description)
    SELECT names[n + 1], c.color, n, FALSE, 'images/cards/' || c.code || '_' || n || '.png', 'Числовая карта'
    FROM (VALUES ('red', 'Красный'), ('blue', 'Синий'), ('green', 'Зелёный'), ('yellow', 'Жёлтый')) AS c(code, color)
    CROSS JOIN generate_series(0, 9) AS n
    CROSS JOIN (SELECT ARRAY['Ноль','Единица','Двойка','Тройка','Четвёрка','Пятёрка','Шестёрка','Семёрка','Восьмёрка','Девятка'] AS names) AS labels;

    INSERT INTO cards(name, color, value, is_action, image_path, description)
    SELECT a.name, c.color, 0, TRUE, 'images/cards/' || c.code || '_' || a.code || '.png', a.description
    FROM (VALUES ('red', 'Красный'), ('blue', 'Синий'), ('green', 'Зелёный'), ('yellow', 'Жёлтый')) AS c(code, color)
    CROSS JOIN (VALUES
      ('skip', 'Пропуск хода', 'Следующий игрок пропускает ход'),
      ('reverse', 'Смена направления', 'Меняет направление игры'),
      ('draw2', 'Взять две карты', 'Следующий игрок берёт 2 карты')) AS a(code, name, description);

    INSERT INTO cards(name, color, value, is_action, image_path, description) VALUES
      ('Смена цвета', 'Особая', 0, TRUE, 'images/cards/wild.png', 'Позволяет выбрать цвет'),
      ('Смена цвета +4', 'Особая', 0, TRUE, 'images/cards/wild_draw4.png', 'Выбрать цвет, следующий игрок берёт 4 карты');

    INSERT INTO articles(title, content, category, author_id) VALUES
      ('Основные правила UNO', 'Каждому игроку раздают семь карт. В свой ход положите карту того же цвета, значения или символа, что и верхняя карта сброса. Если подходящей карты нет, возьмите карту из колоды. Когда остаётся одна карта, скажите «UNO». Побеждает игрок, первым избавившийся от своих карт.', 'Правила', (SELECT id FROM users WHERE login = 'admin')),
      ('Карты действий', 'Карта «Пропуск хода» пропускает ход следующего игрока. «Смена направления» меняет порядок ходов. «Взять две карты» заставляет следующего игрока взять две карты и пропустить ход. Особые карты позволяют изменить текущий цвет.', 'Правила', (SELECT id FROM users WHERE login = 'admin')),
      ('Советы начинающим', 'Следите за количеством карт у соперников. Старайтесь избавляться от дорогих карт действий и сохранять несколько разных цветов. Перед началом партии договоритесь о правилах: домашние варианты могут отличаться.', 'Советы', (SELECT id FROM users WHERE login = 'admin'));

    INSERT INTO app_meta(key) VALUES ('seed-v1');
END IF;
END $$;

WITH author AS (
    SELECT id FROM users WHERE login = 'admin'
), guide AS (
    SELECT 'UNO: подсчёт очков и частые вопросы' AS title,
        $article$Как считать очки

В классической игре побеждает тот, кто первым наберёт 500 очков. Когда один игрок сбрасывает последнюю карту, раунд заканчивается. Победитель раунда получает очки за карты, которые остались на руках у остальных:

• Числовые карты — по номиналу.
• Карты действий — по 20 очков.
• Дикие карты, включая «+4», — по 50 очков.

Например, если у соперников остались красная пятёрка, «Пропусти ход» и дикая карта, победитель раунда получает 5 + 20 + 50 = 75 очков. Очки складываются между раундами.

Часто задаваемые вопросы

Сколько человек может играть в UNO?
В классической версии — от 2 до 10.

Сколько карт в классической колоде?
108 карт. В других изданиях состав колоды может отличаться.

Можно ли сыграть «+4», если у меня есть карта с той же цифрой, но другого цвета?
Да, если у тебя нет ни одной карты текущего цвета. Совпадение по цифре другого цвета этому не мешает.$article$ AS content
), new_article AS (
    INSERT INTO app_meta(key)
    SELECT 'uno-rules-and-faq-v1' FROM author
    ON CONFLICT (key) DO NOTHING
    RETURNING key
), revised_article AS (
    UPDATE articles
    SET title = guide.title, content = guide.content
    FROM guide, author
    WHERE articles.author_id = author.id
      AND articles.title = 'Как играть в UNO: правила и вопросы'
      AND articles.category = 'Правила'
      AND md5(replace(articles.content, chr(13), '')) = 'd64d345dccf7902df4b6dbb03c00000a'
)
INSERT INTO articles(title, content, category, author_id)
SELECT guide.title, guide.content, 'Правила', author.id
FROM author CROSS JOIN new_article CROSS JOIN guide;


DO $$
BEGIN
IF NOT EXISTS (SELECT 1 FROM app_meta WHERE key = 'single-rules-v1') THEN
    UPDATE articles
    SET title = 'Правила игры UNO',
        category = 'Правила',
        content = (SELECT string_agg(title || E'\n\n' || content, E'\n\n' ORDER BY id) FROM articles)
    WHERE id = (SELECT min(id) FROM articles);

    INSERT INTO app_meta(key) VALUES ('single-rules-v1');
END IF;
END $$;

DO $$
BEGIN
IF NOT EXISTS (SELECT 1 FROM app_meta WHERE key = 'two-rich-rules-v1') THEN
    UPDATE articles SET title = 'Классические правила', category = 'classic',
        content = '[{"Tag":"p","Text":"Правила"}]'
    WHERE id = (SELECT min(id) FROM articles);
    INSERT INTO articles(title, content, category, author_id)
    VALUES ('Домашние правила', '[{"Tag":"p","Text":"Правила"}]', 'home',
        (SELECT id FROM users WHERE login = 'admin'));
    INSERT INTO app_meta(key) VALUES ('two-rich-rules-v1');
END IF;
END $$;