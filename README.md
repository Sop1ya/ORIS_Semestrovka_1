# UNO Wiki

## Запуск без Docker

Нужны .NET SDK 10 и запущенный PostgreSQL
1. если нет `settings.json`, можно скопировать `settings.example.json` в `settings.json`
2. в секции `Database` указываем хост, порт, пользователя и пароль PostgreSQL
3. в терминале в папке проекта `dotnet run`
Таблицы и начальные данные создаются при первом запуске

## Навигация

- [Главная](http://127.0.0.1:8888/connection/)
- [Каталог карт](http://127.0.0.1:8888/connection/cards/index)
- [Вход](http://127.0.0.1:8888/connection/account/index) 

 для проверки админки учетная запись: `admin` / `Admin123!`
