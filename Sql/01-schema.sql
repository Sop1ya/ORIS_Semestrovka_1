CREATE TABLE IF NOT EXISTS users (
    id SERIAL PRIMARY KEY,
    login VARCHAR(30) NOT NULL UNIQUE CHECK (login ~ '^[a-z0-9_]{3,30}$'),
    password_hash TEXT NOT NULL,
    role VARCHAR(10) NOT NULL DEFAULT 'User' CHECK (role IN ('User', 'Admin')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS cards (
    id SERIAL PRIMARY KEY,
    name VARCHAR(80) NOT NULL CHECK (length(trim(name)) >= 2),
    color VARCHAR(20) NOT NULL CHECK (color IN ('Красный', 'Синий', 'Зелёный', 'Жёлтый', 'Особая')),
    value INTEGER NOT NULL CHECK (value BETWEEN 0 AND 9),
    is_action BOOLEAN NOT NULL DEFAULT FALSE,
    image_path VARCHAR(200) NOT NULL,
    description VARCHAR(500) NOT NULL CHECK (length(trim(description)) >= 3),
    UNIQUE (name, color)
);

CREATE TABLE IF NOT EXISTS articles (
    id SERIAL PRIMARY KEY,
    title VARCHAR(120) NOT NULL CHECK (length(trim(title)) >= 3),
    content TEXT NOT NULL,
    category VARCHAR(40) NOT NULL CHECK (length(trim(category)) >= 2),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    author_id INTEGER NOT NULL REFERENCES users(id)
);

CREATE TABLE IF NOT EXISTS app_meta (key VARCHAR(40) PRIMARY KEY);


DO $$
BEGIN
IF NOT EXISTS (SELECT 1 FROM app_meta WHERE key = 'article-content-limit-v2') THEN
    ALTER TABLE articles DROP CONSTRAINT IF EXISTS articles_content_check;
    ALTER TABLE articles ADD CONSTRAINT articles_content_check CHECK (length(content) BETWEEN 10 AND 240000);
    INSERT INTO app_meta(key) VALUES ('article-content-limit-v2');
END IF;
END $$;