# Спецификация REST API — АС «Приют для животных» (БД `zavod`)

## 1 Общие сведения об API

| Параметр | Значение |
|---|---|
| Наименование системы | АС «Приют для животных» (`api-zavod-animal`) |
| Базовый URL / Формат | `/api`; `application/json` (ошибка — `application/json` с `{ "message": "..." }`) |
| Схема авторизации | JWT Bearer (заголовок `Authorization: Bearer <token>`) |
| Роли пользователей | `Admin` (админ), `Employee` (сотрудник), `Volunteer` (волонтер), `Visitor` (посетитель) |
| Списки | Все GET-списки возвращают JSON-массив `[...]`; пагинация не используется, доступны фильтры через query |
| CORS | Разрешён origin `http://localhost:5173`, методы `GET, POST, PUT, DELETE`, заголовки `Content-Type, Authorization` |
| Обоснование исключений | 1) `user_action_history` — журнал аудита: только `GET`. 2) `role` — справочник ролей: только `GET`. 3) `adoption_application` — без `DELETE` (история заявок/договоров). 4) Поле `password_hash` никогда не возвращается в DTO. 5) Пароли хранятся только как хеш `PasswordHasher<User>`. |

### Соответствие ролей БД и API

| Роль в БД (`role.role_name`) | Роль в API |
|---|---|
| `админ` | `Admin` |
| `сотрудник` | `Employee` |
| `волонтер` | `Volunteer` |
| `посетитель` | `Visitor` |

### Матрица доступа

| Ресурс / действие | Admin | Employee | Volunteer | Visitor |
|---|---|---|---|---|
| `GET /api/roles` | да | да | нет | нет |
| `GET /api/users`, POST/PUT/DELETE users | да | нет | нет | нет |
| `GET /api/users/{id}` | да | да | только себя | только себя |
| `GET /api/animals`, `/api/animals/{id}` | да | да | да | да |
| POST/PUT animals | да | да | нет | нет |
| DELETE animals | да | нет | нет | нет |
| GET medical-records | да | да | да | нет |
| POST/PUT medical-records | да | да | нет | нет |
| DELETE medical-records | да | нет | нет | нет |
| GET/POST/PUT care-records | да | да | да (свои при изменении) | нет |
| DELETE care-records | да | нет | нет | нет |
| GET adoption-applications | все | все | нет | только свои |
| GET adoption-applications/{id} | все | все | нет | только своя |
| POST adoption-applications | да (за Visitor) | да (за Visitor) | нет | только от себя (`visitorId` из JWT) |
| PUT / schedule-meeting / approve / reject | да | да | нет | нет |
| GET events | да | да | да | да |
| POST/PUT events | да | да | да (свои при изменении) | нет |
| DELETE events | да | нет | нет | нет |
| GET reports/* | да | да | нет | нет |
| GET user-action-history | да | нет | нет | нет |
| POST /api/auth/login | анонимно | анонимно | анонимно | анонимно |
| GET /api/auth/me | да | да | да | да |
| GET /api/health | анонимно | анонимно | анонимно | анонимно |

---

## Таблица А.1 — Реестр эндпоинтов API

| No | Группа | Метод | URL | Назначение | Роль | Коды |
|---|---|---|---|---|---|---|
| 1 | Auth | POST | `/api/auth/login` | Вход по `login`/`email` и паролю, выдача JWT | Все (анонимно) | 200, 400, 401 |
| 2 | Auth | GET | `/api/auth/me` | Данные текущего пользователя | Все авторизованные | 200, 401 |
| 3 | Health | GET | `/api/health` | Проверка подключения к БД | Анонимно | 200, 503 |
| 4 | Roles | GET | `/api/roles` | Список ролей (справочник) | Admin, Employee | 200, 401, 403 |
| 5 | Users | GET | `/api/users` | Список пользователей (`roleId`, `search`) | Admin | 200, 401, 403 |
| 6 | Users | GET | `/api/users/{id}` | Пользователь по ID | Admin, Employee, сам пользователь | 200, 401, 403, 404 |
| 7 | Users | POST | `/api/users` | Создание пользователя | Admin | 201, 400, 401, 403, 409 |
| 8 | Users | PUT | `/api/users/{id}` | Обновление пользователя | Admin | 200, 400, 401, 403, 404, 409 |
| 9 | Users | DELETE | `/api/users/{id}` | Удаление пользователя | Admin | 204, 401, 403, 404, 409 |
| 10 | Animals | GET | `/api/animals` | Список животных (`species`, `status`, `search`) | Все авторизованные | 200, 401 |
| 11 | Animals | GET | `/api/animals/{id}` | Карточка животного по ID | Все авторизованные | 200, 401, 404 |
| 12 | Animals | POST | `/api/animals` | Добавление животного | Admin, Employee | 201, 400, 401, 403 |
| 13 | Animals | PUT | `/api/animals/{id}` | Изменение карточки животного | Admin, Employee | 200, 400, 401, 403, 404 |
| 14 | Animals | DELETE | `/api/animals/{id}` | Удаление животного | Admin | 204, 401, 403, 404, 409 |
| 15 | Medical | GET | `/api/medical-records` | Список медкарт (`animalId`, `healthStatus`, `from`, `to`) | Admin, Employee, Volunteer | 200, 400, 401 |
| 16 | Medical | GET | `/api/medical-records/{id}` | Медзапись по ID | Admin, Employee, Volunteer | 200, 401, 404 |
| 17 | Medical | POST | `/api/medical-records` | Создание медзаписи (`employeeId` из JWT для Employee) | Admin, Employee | 201, 400, 401, 403, 404 |
| 18 | Medical | PUT | `/api/medical-records/{id}` | Обновление медзаписи | Admin, Employee | 200, 400, 401, 403, 404 |
| 19 | Medical | DELETE | `/api/medical-records/{id}` | Удаление медзаписи | Admin | 204, 401, 403, 404 |
| 20 | Care | GET | `/api/care-records` | Список записей ухода (`animalId`, `volonterId`, `careType`, `from`, `to`) | Admin, Employee, Volunteer | 200, 400, 401 |
| 21 | Care | GET | `/api/care-records/{id}` | Запись ухода по ID | Admin, Employee, Volunteer | 200, 401, 404 |
| 22 | Care | POST | `/api/care-records` | Создание записи ухода (`volonterId` из JWT для Volunteer) | Admin, Employee, Volunteer | 201, 400, 401, 403, 404 |
| 23 | Care | PUT | `/api/care-records/{id}` | Обновление записи ухода | Admin, Employee, Volunteer | 200, 400, 401, 403, 404 |
| 24 | Care | DELETE | `/api/care-records/{id}` | Удаление записи ухода | Admin | 204, 401, 403, 404 |
| 25 | Adoption | GET | `/api/adoption-applications` | Список заявок (`status`, `animalId`, `visitorId`, `from`, `to`) | Admin, Employee; Visitor (свои) | 200, 400, 401 |
| 26 | Adoption | GET | `/api/adoption-applications/{id}` | Заявка по ID | Admin, Employee; Visitor (своя) | 200, 401, 403, 404 |
| 27 | Adoption | POST | `/api/adoption-applications` | Подача заявки на усыновление | Visitor (свой `visitorId`), Employee/Admin | 201, 400, 401, 404, 409 |
| 28 | Adoption | PUT | `/api/adoption-applications/{id}` | Редактирование заявки (до решения) | Admin, Employee | 200, 400, 401, 403, 404, 409 |
| 29 | Бизнес | POST | `/api/adoption-applications/{id}/schedule-meeting` | Назначение встречи | Admin, Employee | 200, 400, 401, 403, 404, 409 |
| 30 | Бизнес | POST | `/api/adoption-applications/{id}/approve` | Одобрение, договор, перевод животного в `усыновлен` (транзакция) | Admin, Employee | 200, 400, 401, 403, 404, 409 |
| 31 | Бизнес | POST | `/api/adoption-applications/{id}/reject` | Отказ по заявке | Admin, Employee | 200, 400, 401, 403, 404, 409 |
| 32 | Events | GET | `/api/events` | Список мероприятий (`from`, `to`, `volonterId`) | Все авторизованные | 200, 400, 401 |
| 33 | Events | GET | `/api/events/{id}` | Мероприятие по ID | Все авторизованные | 200, 401, 404 |
| 34 | Events | POST | `/api/events` | Создание мероприятия (`volonterId` из JWT для Volunteer) | Admin, Employee, Volunteer | 201, 400, 401, 403, 404 |
| 35 | Events | PUT | `/api/events/{id}` | Обновление мероприятия | Admin, Employee, Volunteer (своё) | 200, 400, 401, 403, 404 |
| 36 | Events | DELETE | `/api/events/{id}` | Удаление мероприятия | Admin | 204, 401, 403, 404 |
| 37 | Журнал | GET | `/api/user-action-history` | Журнал действий (`adminId`, `tableName`, `actionType`, `from`, `to`) | Admin | 200, 400, 401, 403 |
| 38 | Отчёт 1 | GET | `/api/reports/adoption-stats` | Статистика заявок: COUNT по статусам, AVG дней, доля одобрений (SQL) | Admin, Employee | 200, 400, 401, 403 |
| 39 | Отчёт 2 | GET | `/api/reports/animals-by-species-status` | COUNT животных по видам и статусам (`from`, `to` опц.) (SQL GROUP BY) | Admin, Employee | 200, 400, 401, 403 |
| 40 | Отчёт 3 | GET | `/api/reports/volunteer-activity` | Активность волонтёров: COUNT ухода/мероприятий, MAX даты (`from`, `to`, `limit`) (SQL) | Admin, Employee | 200, 400, 401, 403 |
| 41 | Отчёт 4 | GET | `/api/reports/medical-summary` | Медосмотры по месяцам: COUNT, доля здоровых (SQL GROUP BY) | Admin, Employee | 200, 400, 401, 403 |

---

## 2 Описание контрактов эндпоинтов

> Общие правила для списков: пагинация отсутствует, возвращается JSON-массив `[...]`. Фильтры передаются через query-параметры. При ошибках валидации `400` или бизнес-ошибках возвращается `{ "message": "..." }`.

### POST /api/auth/login — Вход и выдача JWT (Роли: Все, анонимно)
- Поля запроса:
  * `login` (string, обязательно, 2-45) — логин или email;
  * `password` (string, обязательно, 4-100) — пароль.
- Request JSON:
```json
{ "login": "admin1", "password": "hash1" }
```
- Response 200:
```json
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "expiresAt": "2026-12-18T12:00:00Z",
  "user": { "id": 1, "login": "admin1", "fullName": "Иванов И.И.", "role": "Admin" }
}
```
- Ошибки: `400` (пустые/некорректные поля), `401` (неверный логин/пароль).

---

### GET /api/auth/me — Текущий пользователь (Роли: Все авторизованные)
- Response 200:
```json
{
  "id": 1,
  "login": "admin1",
  "email": "a@mail.ru",
  "fullName": "Иванов И.И.",
  "phone": "111",
  "roleId": 1,
  "role": "Admin"
}
```
- Ошибки: `401`.

---

### GET /api/roles — Список ролей (Роли: Admin, Employee)
- Response 200:
```json
[ { "id": 1, "roleName": "админ" }, { "id": 2, "roleName": "сотрудник" } ]
```
- Ошибки: `401`, `403`.

---

### GET /api/users — Список пользователей (Роли: Admin)
- Query: `roleId` (int?), `search` (string?).
- Response 200:
```json
[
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
]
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
- Response 201: созданный объект пользователя без `password_hash` (пароль хешируется через `PasswordHasher<User>`).
- Ошибки: `400` (валидация), `401`, `403`, `409` (логин или email заняты).

---

### PUT /api/users/{id} — Обновление пользователя (Роли: Admin)
- Path: `id`. Поля: `email`, `fullName`, `phone`, `roleId` (обяз.), `password` (опц.).
- Response 200: обновлённый объект (новые значения после сохранения).
- Ошибки: `400`, `401`, `403`, `404`, `409`.

---

### DELETE /api/users/{id} — Удаление пользователя (Роли: Admin)
- Path: `id`.
- Response 204 (без тела).
- Ошибки: `401`, `403`, `404`, `409` (есть связанные записи в `medical_record`, `adoption_application`, `care_record`, `event`, `user_action_history`).

---

### GET /api/animals — Список животных (Роли: Все авторизованные)
- Query: `species` (string?), `status` (string?), `search` (по `name`/`special_mark`).
- Response 200:
```json
[
  {
    "id": 1,
    "name": "Шарик",
    "species": "Собака",
    "birthDay": "2020-01-01",
    "specialMark": "Пятно на ухе",
    "admissionDate": "2024-01-10",
    "status": "на лечении"
  }
]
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
- Query: `animalId` (int?), `healthStatus` (`здоров`/`не здоров`), `from`, `to` (date).
- Response 200:
```json
[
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
]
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
  * `employeeId` (int, обяз., > 0 — для Admin; для Employee берётся из JWT).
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
- Query: `animalId`, `volonterId`, `careType`, `from`, `to`.
- Response 200:
```json
[
  {
    "id": 1,
    "careDate": "2024-01-12",
    "careType": "кормление",
    "notes": "Съел все",
    "animalId": 1,
    "volonterId": 3
  }
]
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
  * `volonterId` (int, обяз., > 0 — для Admin/Employee; для Volunteer берётся из JWT, подмена запрещена).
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
- Path: `id`. Поля как в POST. Volunteer может изменять только свои записи ухода.
- Response 200 / Ошибки: `400`, `401`, `403`, `404`.

---

### DELETE /api/care-records/{id} — Удаление записи ухода (Роли: Admin)
- Path: `id`. Response 204 / Ошибки: `401`, `403`, `404`.

---

### GET /api/adoption-applications — Список заявок (Роли: Admin, Employee; Visitor — только свои)
- Query: `status`, `animalId`, `visitorId`, `from`, `to`.
- Для роли Visitor параметр `visitorId` игнорируется, всегда подставляется ID текущего пользователя из JWT.
- Response 200:
```json
[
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
]
```
- Ошибки: `400`, `401`.

---

### GET /api/adoption-applications/{id} — Заявка по ID (Роли: Admin, Employee; Visitor — своя)
- Path: `id`.
- Response 200: объект заявки.
- Ошибки: `401`, `403` (Visitor запрашивает чужую заявку), `404`.

---

### POST /api/adoption-applications — Подача заявки (Роли: Visitor, Employee, Admin)
- Поля запроса:
  * `animalId` (int, обяз., > 0);
  * `comment` (string, опц., до 500);
  * `applicationDate` (date, опц., по умолчанию текущая дата);
  * `visitorId` (int, обяз. для Employee/Admin; для Visitor игнорируется и берётся из JWT — защита от подмены).
- Request JSON (Visitor):
```json
{
  "animalId": 2,
  "comment": "Хочу забрать кошку"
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
  * `employeeId` (int, опц., для Admin; для Employee берётся из JWT).
- Request JSON:
```json
{
  "contractNumber": "D-006",
  "contractDate": "2026-12-18"
}
```
- Бизнес-правила (выполняется в транзакции): заявка переводится в `одобрено`, животное (`animal_id`) переводится в статус `усыновлен`, остальные активные заявки на это животное получают `отказано`.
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
- Response 200: обновлённая заявка со статусом `отказано`.
- Ошибки: `400`, `401`, `403`, `404`, `409` (заявка уже обработана).

---

### GET /api/events — Список мероприятий (Роли: Все авторизованные)
- Query: `from`, `to`, `volonterId`.
- Response 200:
```json
[
  {
    "id": 1,
    "name": "Выставка собак",
    "date": "2024-07-01",
    "description": "Поиск дома",
    "notes": "Помощь",
    "volonterId": 3
  }
]
```
- Ошибки: `400`, `401`.

---

### GET /api/events/{id} — Мероприятие по ID (Роли: Все авторизованные)
- Path: `id`. Response 200 / Ошибки: `401`, `404`.

---

### POST /api/events — Создание мероприятия (Роли: Admin, Employee, Volunteer)
- Поля запроса: `name` (string, обяз., 2-45), `date` (date, обяз.), `description` (string, опц.), `notes` (string, опц.), `volonterId` (int, обяз. для Admin/Employee; для Volunteer берётся из JWT).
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
- Path: `id`. Поля как в POST. Volunteer может изменять только свои мероприятия.
- Response 200 / Ошибки: `400`, `401`, `403`, `404`.

---

### DELETE /api/events/{id} — Удаление мероприятия (Роли: Admin)
- Path: `id`. Response 204 / Ошибки: `401`, `403`, `404`.

---

### GET /api/user-action-history — Журнал действий (Роли: Admin)
- Query: `adminId`, `tableName`, `actionType` (`INSERT`/`UPDATE`/`DELETE`), `from`, `to`.
- Response 200:
```json
[
  {
    "id": 1,
    "actionType": "INSERT",
    "tableName": "animal",
    "adminId": 1,
    "actionTime": "2024-06-01T10:00:00"
  }
]
```
- Ошибки: `400`, `401`, `403`.

---

### GET /api/reports/adoption-stats — Отчёт 1: Статистика заявок (Роли: Admin, Employee)
- Query: `from` (date, обяз.), `to` (date, обяз.).
- Агрегация выполняется на стороне БД (SQL GROUP BY + AVG DATEDIFF): `COUNT(*)` по статусам, `AVG` по дням рассмотрения, доля одобрений.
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
- Агрегация выполняется на стороне БД: `COUNT(*)` с группировкой по `species` и `status` (GROUP BY до выполнения запроса).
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
- Агрегация выполняется на стороне БД одним SQL-запросом (LEFT JOIN подзапросов с COUNT и MAX): `COUNT` записей ухода, `COUNT` мероприятий, `MAX(date)` последней активности.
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
- Агрегация выполняется на стороне БД: `COUNT(*)`, группировка по месяцам (`YYYY-MM`) и `health_status` (SUM CASE).
- Response 200:
```json
[
  { "month": "2024-01", "totalExams": 1, "healthyCount": 0, "unhealthyCount": 1 },
  { "month": "2024-02", "totalExams": 1, "healthyCount": 1, "unhealthyCount": 0 }
]
```
- Ошибки: `400`, `401`, `403`.