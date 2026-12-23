# План тестирования (День 5) — АС «Приют для животных» (`api-zavod-animal`)

Таблица тест-кейсов покрывает Unit-тесты сервисов (`AdoptionService`, `AnimalService`, `CareRecordService`) и API-интеграционные тесты (`WebApplicationFactory`).

| ID | Тип | Сущность / Эндпоинт | Сценарий | Входные данные | Ожидаемый результат | Статус |
|---|---|---|---|---|---|---|
| T-01 | Unit | `AdoptionService.CreateAsync` | Отказ, если животное не в статусе «готов к усыновлению» | Animal.Status = «на лечении» | `ServiceStatus.Conflict` (409) | Pass |
| T-02 | Unit | `AdoptionService.CreateAsync` | Отказ при дубликате активной заявки на животное | Уже есть заявка в статусе «на рассмотрении» | `ServiceStatus.Conflict` (409) | Pass |
| T-03 | Unit | `AdoptionService.CreateAsync` | Защита от подмены `visitorId` для роли Visitor | current.Id = 4, req.VisitorId = 999 | Заявка создана с `VisitorId = 4` | Pass |
| T-04 | Unit | `AdoptionService.ScheduleMeetingAsync` | Запрет назначения встречи в прошлом | MeetingDate = `2020-01-01` | `ServiceStatus.BadRequest` (400) | Pass |
| T-05 | Unit | `AdoptionService.ApproveAsync` | Одобрение заявки: животное становится «усыновлен», остальные заявки — «отказано» | Заявка 1 (AnimalId=2), Заявка 2 (AnimalId=2, «на рассмотрении») | Animal.Status = «усыновлен», Заявка 2 = «отказано» | Pass |
| T-06 | Unit | `AdoptionService.ApproveAsync` | Отказ при дубликате номера договора | Два одобрения с `ContractNumber = "D-100"` | `ServiceStatus.Conflict` (409) | Pass |
| T-07 | Unit | `AnimalService.CreateAsync` | Отказ при недопустимом статусе животного | Status = «неизвестно» | `ServiceStatus.BadRequest` (400) | Pass |
| T-08 | Unit | `AnimalService.DeleteAsync` | Отказ удаления животного со связанными записями | AnimalId = 2 (есть заявка) | `ServiceStatus.Conflict` (409) | Pass |
| T-09 | Unit | `CareRecordService.CreateAsync` | Для роли Volunteer `volonterId` берётся из JWT, подмена игнорируется | current.Id = 3, Role = Volunteer, req.VolonterId = 999 | Создано с `VolonterId = 3` | Pass |
| T-10 | Unit | `CareRecordService.UpdateAsync` | Запрет Volunteer изменять чужую запись ухода | Запись принадлежит VolonterId = 3, current.Id = 7 | `ServiceStatus.Forbidden` (403) | Pass |
| T-11 | API | `POST /api/auth/login` | Успешный вход и выдача JWT | login = `admin1`, password = `password123` | 200 OK, есть `token`, `user.role = Admin` | Pass |
| T-12 | API | `POST /api/auth/login` | Неверный пароль | login = `admin1`, password = `wrong` | 401 Unauthorized | Pass |
| T-13 | API | `GET /api/animals` | Запрос без токена | Без заголовка Authorization | 401 Unauthorized | Pass |
| T-14 | API | `POST /api/animals` | Чужая роль (Visitor) | Валидный JSON + JWT роли Visitor | 403 Forbidden | Pass |
| T-15 | API | `POST /api/animals` | Создание животного (Admin) | Валидный JSON + JWT роли Admin | 201 Created, `id > 0` | Pass |
| T-16 | API | `POST /api/animals` | Ошибка валидации DTO / статуса | name = `A`, status = `invalid` | 400 Bad Request | Pass |
| T-17 | API | `GET /api/animals/9999` | Несуществующая запись | id = 9999 + JWT Admin | 404 Not Found | Pass |
| T-18 | API | `POST /api/adoption-applications` | Visitor подаёт заявку с попыткой подмены `visitorId` | JWT Visitor (id=4), body: `animalId=3, visitorId=999` | 201 Created, `visitorId = 4` | Pass |
| T-19 | API | `GET /api/reports/animals-by-species-status` | Статистика по видам и статусам | JWT Admin | 200 OK, сгруппированные `count` | Pass |