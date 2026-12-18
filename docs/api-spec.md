# Спецификация REST API — АС «Приют для животных» (БД `zavod`)

## 1 Общие сведения об API

| Параметр | Значение |
|---|---|
| Наименование системы | АС «Приют для животных» (`api-zavod-animal`) |
| Базовый URL / Формат | `/api`; `application/json` (ошибка — `application/problem+json`) |
| Схема авторизации | JWT Bearer (заголовок `Authorization: Bearer <token>`) |
| Роли пользователей | `Admin` (админ), `Employee` (сотрудник), `Volunteer` (волонтер), `Visitor` (посетитель) |
| Обоснование исключений | 1) `user_action_history` — журнал аудита: только `GET` (записи создаются триггерами/сервисом, не редактируются и не удаляются). 2) `role` — справочник ролей: только `GET` (роли фиксированы). 3) `adoption_application` — исключён `DELETE` (заявка и договор хранятся в истории; вместо удаления используется бизнес-операция отказа). 4) Поля `password_hash` никогда не возвращаются в DTO. |

### Соответствие ролей БД и API

| Роль в БД (`role.role_name`) | Роль в API |
|---|---|
| `админ` | `Admin` |
| `сотрудник` | `Employee` |
| `волонтер` | `Volunteer` |
| `посетитель` | `Visitor` |

---

## Таблица А.1 — Реестр эндпоинтов API

| No | Группа | Метод | URL | Назначение | Роль | Коды |
|---|---|---|---|---|---|---|
| 1 | Auth | POST | `/api/auth/login` | Вход по `login`/`email` и паролю, выдача JWT | Все (анонимно) | 200, 400, 401 |
| 2 | Roles | GET | `/api/roles` | Список ролей (справочник) | Admin, Employee | 200, 401 |
| 3 | Users | GET | `/api/users` | Список пользователей (`roleId`, `search`, пагинация) | Admin | 200, 401, 403 |
| 4 | Users | GET | `/api/users/{id}` | Пользователь по ID | Admin, Employee, сам пользователь | 200, 401, 403, 404 |
| 5 | Users | POST | `/api/users` | Создание пользователя | Admin | 201, 400, 401, 403, 409 |
| 6 | Users | PUT | `/api/users/{id}` | Обновление пользователя | Admin | 200, 400, 401, 403, 404, 409 |
| 7 | Users | DELETE | `/api/users/{id}` | Удаление пользователя | Admin | 204, 401, 403, 404, 409 |
| 8 | Animals | GET | `/api/animals` | Список животных (`species`, `status`, `search`, пагинация) | Все авторизованные | 200, 401 |
| 9 | Animals | GET | `/api/animals/{id}` | Карточка животного по ID | Все авторизованные | 200, 401, 404 |
| 10 | Animals | POST | `/api/animals` | Добавление животного | Admin, Employee | 201, 400, 401, 403 |
| 11 | Animals | PUT | `/api/animals/{id}` | Изменение карточки животного | Admin, Employee | 200, 400, 401, 403, 404 |
| 12 | Animals | DELETE | `/api/animals/{id}` | Удаление животного | Admin | 204, 401, 403, 404, 409 |
| 13 | Medical | GET | `/api/medical-records` | Список медкарт (`animalId`, `healthStatus`, `from`, `to`) | Admin, Employee, Volunteer | 200, 400, 401 |
| 14 | Medical | GET | `/api/medical-records/{id}` | Медзапись по ID | Admin, Employee, Volunteer | 200, 401, 404 |
| 15 | Medical | POST | `/api/medical-records` | Создание медзаписи | Admin, Employee | 201, 400, 401, 403, 404 |
| 16 | Medical | PUT | `/api/medical-records/{id}` | Обновление медзаписи | Admin, Employee | 200, 400, 401, 403, 404 |
| 17 | Medical | DELETE | `/api/medical-records/{id}` | Удаление медзаписи | Admin | 204, 401, 403, 404 |
| 18 | Care | GET | `/api/care-records` | Список записей ухода (`animalId`, `volonterId`, `careType`, `from`, `to`) | Admin, Employee, Volunteer | 200, 400, 401 |
| 19 | Care | GET | `/api/care-records/{id}` | Запись ухода по ID | Admin, Employee, Volunteer | 200, 401, 404 |
| 20 | Care | POST | `/api/care-records` | Создание записи ухода | Admin, Employee, Volunteer | 201, 400, 401, 403, 404 |
| 21 | Care | PUT | `/api/care-records/{id}` | Обновление записи ухода | Admin, Employee, Volunteer | 200, 400, 401, 403, 404 |
| 22 | Care | DELETE | `/api/care-records/{id}` | Удаление записи ухода | Admin | 204, 401, 403, 404 |
| 23 | Adoption | GET | `/api/adoption-applications` | Список заявок (`status`, `animalId`, `visitorId`, `from`, `to`) | Admin, Employee, Visitor (свои) | 200, 400, 401 |
| 24 | Adoption | GET | `/api/adoption-applications/{id}` | Заявка по ID | Admin, Employee, Visitor (своя) | 200, 401, 403, 404 |
| 25 | Adoption | POST | `/api/adoption-applications` | Подача заявки на усыновление | Visitor, Employee, Admin | 201, 400, 401, 404, 409 |
| 26 | Adoption | PUT | `/api/adoption-applications/{id}` | Редактирование заявки (до решения) | Admin, Employee | 200, 400, 401, 403, 404, 409 |
| 27 | Бизнес | POST | `/api/adoption-applications/{id}/schedule-meeting` | Назначение встречи | Admin, Employee | 200, 400, 401, 403, 404, 409 |
| 28 | Бизнес | POST | `/api/adoption-applications/{id}/approve` | Одобрение, договор, перевод животного в `усыновлен` | Admin, Employee | 200, 400, 401, 403, 404, 409 |
| 29 | Бизнес | POST | `/api/adoption-applications/{id}/reject` | Отказ по заявке | Admin, Employee | 200, 400, 401, 403, 404, 409 |
| 30 | Events | GET | `/api/events` | Список мероприятий (`from`, `to`, `volonterId`, пагинация) | Все авторизованные | 200, 400, 401 |
| 31 | Events | GET | `/api/events/{id}` | Мероприятие по ID | Все авторизованные | 200, 401, 404 |
| 32 | Events | POST | `/api/events` | Создание мероприятия | Admin, Employee, Volunteer | 201, 400, 401, 403, 404 |
| 33 | Events | PUT | `/api/events/{id}` | Обновление мероприятия | Admin, Employee, Volunteer (автор) | 200, 400, 401, 403, 404 |
| 34 | Events | DELETE | `/api/events/{id}` | Удаление мероприятия | Admin | 204, 401, 403, 404 |
| 35 | Журнал | GET | `/api/user-action-history` | Журнал действий (`adminId`, `tableName`, `actionType`, `from`, `to`) | Admin | 200, 400, 401, 403 |
| 36 | Отчёт 1 | GET | `/api/reports/adoption-stats` | Статистика заявок: COUNT по статусам, доля одобрений | Admin, Employee | 200, 400, 401, 403 |
| 37 | Отчёт 2 | GET | `/api/reports/animals-by-species-status` | COUNT животных по видам и статусам | Admin, Employee | 200, 400, 401, 403 |
| 38 | Отчёт 3 | GET | `/api/reports/volunteer-activity` | Активность волонтёров: COUNT ухода/мероприятий, MAX даты | Admin, Employee | 200, 400, 401, 403 |
| 39 | Отчёт 4 | GET | `/api/reports/medical-summary` | Медосмотры по месяцам: COUNT, доля здоровых | Admin, Employee | 200, 400, 401, 403 |

---

## 2 Описание контрактов эндпоинтов

> Общие правила для списков: `page` (int, по умолчанию 1, >= 1), `pageSize` (int, по умолчанию 20, 1..100).

### POST /api/auth/login — Вход и выдача JWT (Роли: Все, анонимно)
- Поля запроса:
  * `login` (string, обязательно, 2-45) — логин или email;
  * `password` (string, обязательно, 6-100) — пароль.
- Request JSON:
```json
{ "login": "admin1", "password": "Secret123!" }
```
- Response 200:
```json
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "expiresAt": "2026-12-18T12:00:00Z",
  "user": { "id": 1, "login": "admin1", "fullName": "Иванов И.И.", "role": "Admin" }
}
```
- Ошибки: `400` (пустые поля), `401` (неверный логин/пароль).

---

### GET /api/roles — Список ролей (Роли: Admin, Employee)
- Query: `page`, `pageSize`.
- Response 200:
```json
[ { "id": 1, "roleName": "админ" }, { "id": 2, "roleName": "сотрудник" } ]
```
- Ошибки: `401`, `403`.

---

### GET /api/users — Список пользователей (Роли: Admin)
- Query: `roleId` (int?), `search` (string?), `page`, `pageSize`.
- Response 200:
```json
{
  "items": [
    {
      "id": 1,
      "login": "admin1",
      "email": "a@mail.ru",
      "fullName": "Иванов И.И.",
      "phone": "111",
      "createdAt": "2024-01-01T09:00:00",
      "roleId": 1,
      "roleName": "админ"
    }
  ],
  "totalCount": 10,
  "page": 1,
  "pageSize": 20
}
```
- Ошибки: `401`, `403`.

---

### GET /api/users/{id} — Пользователь по ID (Роли: Admin, Employee; сам пользователь)
- Path: `id` (int, > 0).
- Response 200: объект пользователя (без `password_hash`).
- Ошибки: `401`, `403`, `404`.

---

### POST /api/users — Создание пользователя (Роли: Admin)
- Поля запроса:
  * `login` (string, обяз., 2-45, уникальный);
  * `email` (string, обяз., формат email, уникальный);
  * `password` (string, обяз., 6-100);
  * `fullName` (string, обяз., 2-45);
  * `phone` (string, опц., до 45);
  * `roleId` (int, обяз., 1..4).
- Request JSON:
```json
{
  "login": "vol3",
  "email": "vol3@mail.ru",
  "password": "Password123",
  "fullName": "Орлов О.О.",
  "phone": "1234",
  "roleId": 3
}
```
- Response 201:
```json
{
  "id": 11,
  "login": "vol3",
  "email": "vol3@mail.ru",
  "fullName": "Орлов О.О.",
  "phone": "1234",
  "createdAt": "2026-12-18T10:00:00Z",
  "roleId": 3
}
```
- Ошибки: `400` (валидация), `401`, `403`, `409` (логин или email заняты).

---

### PUT /api/users/{id} — Обновление пользователя (Роли: Admin)
- Path: `id`. Поля: `email`, `fullName`, `phone`, `roleId` (обяз.), `password` (опц.).
- Response 200: обновлённый объект без `password_hash`.
- Ошибки: `400`, `401`, `403`, `404`, `409`.

---

### DELETE /api/users/{id} — Удаление пользователя (Роли: Admin)
- Path: `id`.
- Response 204 (без тела).
- Ошибки: `401`, `403`, `404`, `409` (есть связанные записи в `medical_record`, `adoption_application`, `care_record`, `event`, `user_action_history`).

---

### GET /api/animals — Список животных (Роли: Все авторизованные)
- Query: `species` (string?), `status` (string?), `search` (по `name`/`special_mark`), `page`, `pageSize`.
- Response 200:
```json
{
  "items": [
    {
      "id": 1,
      "name": "Шарик",
      "species": "Собака",
      "birthDay": "2020-01-01",
      "specialMark": "Пятно на ухе",
      "admissionDate": "2024-01-10",
      "status": "на лечении"
    }
  ],
  "totalCount": 10,
  "page": 1,
  "pageSize": 20
}
```
- Ошибки: `401`.

---

### GET /api/animals/{id} — Карточка животного (Роли: Все авторизованные)
- Path: `id`.
- Response 200: объект животного.
- Ошибки: `401`, `404`.

---

### POST /api/animals — Создание животного (Роли: Admin, Employee)
- Поля запроса:
  * `name` (string, обяз., 2-45);
  * `species` (string, обяз., 2-45);
  * `birthDay` (date, опц.);
  * `specialMark` (string, опц., 45);
  * `admissionDate` (date, обяз.);
  * `status` (enum, обяз.: `на лечении` | `готов к усыновлению` | `усыновлен`).
- Request JSON:
```json
{
  "name": "Рыжик",
  "species": "Кошка",
  "birthDay": "2023-05-01",
  "specialMark": "Белый носок",
  "admissionDate": "2026-12-18",
  "status": "готов к усыновлению"
}
```
- Response 201: созданный объект с `id`.
- Ошибки: `400`, `401`, `403`.

---

### PUT /api/animals/{id} — Обновление животного (Роли: Admin, Employee)
- Path: `id`. Те же поля, что в POST.
- Response 200: обновлённый объект.
- Ошибки: `400`, `401`, `403`, `404`.

---

### DELETE /api/animals/{id} — Удаление животного (Роли: Admin)
- Path: `id`.
- Response 204.
- Ошибки: `401`, `403`, `404`, `409` (есть медкарты, записи ухода или заявки).

---

### GET /api/medical-records — Список медкарт (Роли: Admin, Employee, Volunteer)
- Query: `animalId` (int?), `healthStatus` (`здоров`/`не здоров`), `from`, `to` (date), `page`, `pageSize`.
- Response 200:
```json
{
  "items": [
    {
      "id": 1,
      "examDate": "2024-01-11",
      "diagnosis": "Перелом лапы",
      "treatment": "Гипс",
      "vaccination": "Нет",
      "healthStatus": "не здоров",
      "animalId": 1,
      "employeeId": 2
    }
  ],
  "totalCount": 10,
  "page": 1,
  "pageSize": 20
}
```
- Ошибки: `400` (`from > to`), `401`, `403`.

---

### GET /api/medical-records/{id} — Медзапись по ID (Роли: Admin, Employee, Volunteer)
- Path: `id`. Response 200 / Ошибки: `401`, `403`, `404`.

---

### POST /api/medical-records — Создание медзаписи (Роли: Admin, Employee)
- Поля запроса:
  * `examDate` (date, обяз.);
  * `diagnosis` (string, обяз., 2-45);
  * `treatment` (string, обяз.);
  * `vaccination` (string, опц.);
  * `healthStatus` (enum, обяз.: `здоров` | `не здоров`);
  * `animalId` (int, обяз., > 0);
  * `employeeId` (int, обяз., > 0).
- Request JSON:
```json
{
  "examDate": "2026-12-18",
  "diagnosis": "Здоров",
  "treatment": "Нет",
  "vaccination": "Комплексная",
  "healthStatus": "здоров",
  "animalId": 2,
  "employeeId": 2
}
```
- Response 201: созданная запись с `id`.
- Ошибки: `400`, `401`, `403`, `404` (животное/сотрудник не найдены).

---

### PUT /api/medical-records/{id} — Обновление медзаписи (Роли: Admin, Employee)
- Path: `id`. Поля как в POST.
- Response 200 / Ошибки: `400`, `401`, `403`, `404`.

---

### DELETE /api/medical-records/{id} — Удаление медзаписи (Роли: Admin)
- Path: `id`. Response 204 / Ошибки: `401`, `403`, `404`.

---

### GET /api/care-records — Список записей ухода (Роли: Admin, Employee, Volunteer)
- Query: `animalId`, `volonterId`, `careType`, `from`, `to`, `page`, `pageSize`.
- Response 200:
```json
{
  "items": [
    {
      "id": 1,
      "careDate": "2024-01-12",
      "careType": "кормление",
      "notes": "Съел все",
      "animalId": 1,
      "volonterId": 3
    }
  ],
  "totalCount": 10,
  "page": 1,
  "pageSize": 20
}
```
- Ошибки: `400`, `401`.

---

### GET /api/care-records/{id} — Запись ухода по ID (Роли: Admin, Employee, Volunteer)
- Path: `id`. Response 200 / Ошибки: `401`, `404`.

---

### POST /api/care-records — Создание записи ухода (Роли: Admin, Employee, Volunteer)
- Поля запроса:
  * `careDate` (date, обяз.);
  * `careType` (string, обяз., 2-45);
  * `notes` (string, опц.);
  * `animalId` (int, обяз., > 0);
  * `volonterId` (int, обяз., > 0).
- Request JSON:
```json
{
  "careDate": "2026-12-18",
  "careType": "выгул",
  "notes": "Активно гулял",
  "animalId": 2,
  "volonterId": 3
}
```
- Response 201: созданная запись с `id`.
- Ошибки: `400`, `401`, `403`, `404`.

---

### PUT /api/care-records/{id} — Обновление записи ухода (Роли: Admin, Employee, Volunteer)
- Path: `id`. Поля как в POST.
- Response 200 / Ошибки: `400`, `401`, `403`, `404`.

---

### DELETE /api/care-records/{id} — Удаление записи ухода (Роли: Admin)
- Path: `id`. Response 204 / Ошибки: `401`, `403`, `404`.

---

### GET /api/adoption-applications — Список заявок (Роли: Admin, Employee; Visitor — только свои)
- Query: `status`, `animalId`, `visitorId`, `from`, `to`, `page`, `pageSize`.
- Response 200:
```json
{
  "items": [
    {
      "id": 1,
      "status": "одобрено",
      "applicationDate": "2024-04-05",
      "comment": "Хочу забрать",
      "meetingDate": "2024-04-10",
      "contractNumber": "D-001",
      "contractDate": "2024-04-11",
      "animalId": 5,
      "employeeId": 2,
      "visitorId": 4
    }
  ],
  "totalCount": 10,
  "page": 1,
  "pageSize": 20
}
```
- Ошибки: `400`, `401`.

---

### GET /api/adoption-applications/{id} — Заявка по ID (Роли: Admin, Employee; Visitor — своя)
- Path: `id`.
- Response 200: объект заявки.
- Ошибки: `401`, `403`, `404`.

---

### POST /api/adoption-applications — Подача заявки (Роли: Visitor, Employee, Admin)
- Поля запроса:
  * `animalId` (int, обяз., > 0);
  * `comment` (string, опц., до 500);
  * `applicationDate` (date, опц., по умолчанию текущая дата);
  * `visitorId` (int, обяз. для Employee/Admin; для Visitor берётся из JWT).
- Request JSON:
```json
{
  "animalId": 2,
  "comment": "Хочу забрать кошку",
  "visitorId": 4
}
```
- Response 201:
```json
{
  "id": 11,
  "status": "на рассмотрении",
  "applicationDate": "2026-12-18",
  "comment": "Хочу забрать кошку",
  "animalId": 2,
  "visitorId": 4
}
```
- Ошибки: `400`, `401`, `404` (животное/посетитель не найдены), `409` (животное не в статусе `готов к усыновлению` или уже есть активная заявка).

---

### PUT /api/adoption-applications/{id} — Редактирование заявки (Роли: Admin, Employee)
- Path: `id`. Поля: `comment`, `meetingDate`.
- Ограничение: запрещено менять заявку в статусе `одобрено`/`отказано` (вернуть `409`).
- Response 200: обновлённая заявка.
- Ошибки: `400`, `401`, `403`, `404`, `409`.

---

### POST /api/adoption-applications/{id}/schedule-meeting — Назначение встречи (Роли: Admin, Employee)
- Path: `id`.
- Поля запроса: `meetingDate` (date, обяз., не в прошлом).
- Request JSON: `{ "meetingDate": "2026-12-20" }`
- Response 200: обновлённая заявка со статусом `на рассмотрении` и заполненным `meetingDate`.
- Ошибки: `400`, `401`, `403`, `404`, `409` (заявка уже закрыта).

---

### POST /api/adoption-applications/{id}/approve — Одобрение заявки (Роли: Admin, Employee)
- Path: `id`.
- Поля запроса:
  * `contractNumber` (string, обяз., 2-45, уникальный);
  * `contractDate` (date, обяз.);
  * `employeeId` (int, опц., по умолчанию текущий сотрудник).
- Request JSON:
```json
{
  "contractNumber": "D-006",
  "contractDate": "2026-12-18"
}
```
- Бизнес-правила: заявка переводится в `одобрено`, животное (`animal_id`) переводится в статус `усыновлен`, остальные активные заявки на это животное получают `отказано`.
- Response 200:
```json
{
  "id": 11,
  "status": "одобрено",
  "contractNumber": "D-006",
  "contractDate": "2026-12-18",
  "animalId": 2,
  "animalStatus": "усыновлен"
}
```
- Ошибки: `400`, `401`, `403`, `404`, `409` (заявка уже обработана, животное уже усыновлено или номер договора занят).

---

### POST /api/adoption-applications/{id}/reject — Отказ по заявке (Роли: Admin, Employee)
- Path: `id`.
- Поля запроса: `reason` (string, опц., до 500 — дописывается в `comment`).
- Request JSON: `{ "reason": "Нет условий для содержания" }`
- Response 200: `{ "id": 11, "status": "отказано", "comment": "..." }`
- Ошибки: `400`, `401`, `403`, `404`, `409` (заявка уже обработана).

---

### GET /api/events — Список мероприятий (Роли: Все авторизованные)
- Query: `from`, `to`, `volonterId`, `page`, `pageSize`.
- Response 200:
```json
{
  "items": [
    {
      "id": 1,
      "name": "Выставка собак",
      "date": "2024-07-01",
      "description": "Поиск дома",
      "notes": "Помощь",
      "volonterId": 3
    }
  ],
  "totalCount": 10,
  "page": 1,
  "pageSize": 20
}
```
- Ошибки: `400`, `401`.

---

### GET /api/events/{id} — Мероприятие по ID (Роли: Все авторизованные)
- Path: `id`. Response 200 / Ошибки: `401`, `404`.

---

### POST /api/events — Создание мероприятия (Роли: Admin, Employee, Volunteer)
- Поля запроса: `name` (string, обяз., 2-45), `date` (date, обяз.), `description` (string, опц.), `notes` (string, опц.), `volonterId` (int, обяз.).
- Request JSON:
```json
{
  "name": "День открытых дверей",
  "date": "2026-12-25",
  "description": "Экскурсии в приюте",
  "notes": "Нужны волонтеры",
  "volonterId": 3
}
```
- Response 201: созданное мероприятие с `id`.
- Ошибки: `400`, `401`, `403`, `404` (волонтёр не найден).

---

### PUT /api/events/{id} — Обновление мероприятия (Роли: Admin, Employee; Volunteer — только своё)
- Path: `id`. Поля как в POST.
- Response 200 / Ошибки: `400`, `401`, `403`, `404`.

---

### DELETE /api/events/{id} — Удаление мероприятия (Роли: Admin)
- Path: `id`. Response 204 / Ошибки: `401`, `403`, `404`.

---

### GET /api/user-action-history — Журнал действий (Роли: Admin)
- Query: `adminId`, `tableName`, `actionType` (`INSERT`/`UPDATE`/`DELETE`), `from`, `to`, `page`, `pageSize`.
- Response 200:
```json
{
  "items": [
    {
      "id": 1,
      "actionType": "INSERT",
      "tableName": "animal",
      "adminId": 1,
      "actionTime": "2024-06-01T10:00:00"
    }
  ],
  "totalCount": 10,
  "page": 1,
  "pageSize": 20
}
```
- Ошибки: `400`, `401`, `403`.

---

### GET /api/reports/adoption-stats — Отчёт 1: Статистика заявок (Роли: Admin, Employee)
- Query: `from` (date, обяз.), `to` (date, обяз.).
- Агрегация: `COUNT(*)` по статусам, `AVG` по дням рассмотрения, доля одобрений.
- Response 200:
```json
{
  "from": "2024-01-01",
  "to": "2024-12-31",
  "totalApplications": 10,
  "approvedCount": 5,
  "rejectedCount": 5,
  "approvalRatePercent": 50.0,
  "byStatus": [
    { "status": "одобрено", "count": 5 },
    { "status": "отказано", "count": 5 }
  ],
  "avgDecisionDays": 2.4
}
```
- Ошибки: `400` (неверные даты / `from > to`), `401`, `403`.

---

### GET /api/reports/animals-by-species-status — Отчёт 2: Животные по видам и статусам (Роли: Admin, Employee)
- Query: `from` (date, опц. — фильтр по `admission_date`), `to` (date, опц.).
- Агрегация: `COUNT(*)` с группировкой по `species` и `status`.
- Response 200:
```json
[
  { "species": "Собака", "status": "на лечении", "count": 2 },
  { "species": "Собака", "status": "готов к усыновлению", "count": 2 },
  { "species": "Кошка", "status": "усыновлен", "count": 1 }
]
```
- Ошибки: `400`, `401`, `403`.

---

### GET /api/reports/volunteer-activity — Отчёт 3: Активность волонтёров (Роли: Admin, Employee)
- Query: `from` (date, обяз.), `to` (date, обяз.), `limit` (int, опц., 1..50, по умолч. 10).
- Агрегация: `COUNT` записей ухода, `COUNT` мероприятий, `MAX(date)` последней активности.
- Response 200:
```json
[
  {
    "volonterId": 3,
    "fullName": "Сидоров С.С.",
    "careRecordsCount": 10,
    "eventsCount": 10,
    "lastActivityDate": "2024-10-01"
  }
]
```
- Ошибки: `400`, `401`, `403`.

---

### GET /api/reports/medical-summary — Отчёт 4: Сводка медосмотров (Роли: Admin, Employee)
- Query: `from` (date, обяз.), `to` (date, обяз.).
- Агрегация: `COUNT(*)`, группировка по месяцам (`YYYY-MM`) и `health_status`.
- Response 200:
```json
[
  { "month": "2024-01", "totalExams": 1, "healthyCount": 0, "unhealthyCount": 1 },
  { "month": "2024-02", "totalExams": 1, "healthyCount": 1, "unhealthyCount": 0 }
]
```
- Ошибки: `400`, `401`, `403`.