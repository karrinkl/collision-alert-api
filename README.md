# Collision Alert API

Серверная часть программного средства обнаружения столкновения автомобилей
в режиме реального времени. Сервис принимает тревоги от модуля аналитики,
ведёт жизненные циклы тревог и инцидентов, разграничивает доступ по ролям
и публикует изменения подписчикам через SignalR.

## Структура решения

- `src/CollisionAlert.Domain` - сущности предметной области (тревога,
  инцидент, камера) и правила их жизненного цикла;
- `src/CollisionAlert.Application` - сервисы сценариев использования,
  DTO и контракты хранилищ;
- `src/CollisionAlert.Api` - контроллеры REST, хаб SignalR и обработчик
  ошибок;
- `src/CollisionAlert.Infrastructure` - доступ к данным PostgreSQL
  (EF Core, Npgsql), хеширование паролей Argon2id и выдача маркеров JWT;
- `tests/CollisionAlert.Tests` - модульные тесты xUnit.net с тестовыми
  дублёрами (хранилище в памяти, без базы данных и сети).

## Запуск тестов

Требуется .NET 8 SDK. Из корня репозитория:

```
dotnet test
```

Запуск с измерением покрытия кода сборщиком coverlet:

```
dotnet test --collect:"XPlat Code Coverage"
```

Отчёт покрытия в формате Cobertura сохраняется в каталоге
`tests/CollisionAlert.Tests/TestResults`.

## Запуск сервера

Для запуска сервера требуется база данных PostgreSQL. Строка подключения
задаётся в переменной `ConnectionStrings__Default`, ключ JWT - в `Jwt:Key`:

```
dotnet run --project src/CollisionAlert.Api
```
