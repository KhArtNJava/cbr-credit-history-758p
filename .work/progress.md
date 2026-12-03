# Прогресс — выгрузка обращений в XML по XSD ТТ 5.1

## Правило (2026-12-02, от пользователя)
**По окончанию выполнения задачи и успешного запуска приложения — ВСЕГДА делать коммит и пуш**
(без отдельной просьбы).

## Статус: ✅ Готово (сборка чистая, приложение работает, XML валиден)
## Статус 2026-12-02: ✅ Экспортер переделан на xscgen-классы + XmlSerializer (XML идентичен по смыслу, валиден, задеплоен)

### Что сделано
1. **Модель и формы** — `Models/CreditApplication.cs` (CreditApplication + PersonData + OrgData + Guarantor),
   Razor-страницы Applications/ApplicationNew/ApplicationDetails переписаны под поля ТТ 5.1,
   справочники кодов — `Services/References.cs`, УИД по алгоритму ЦБ — `Services/UidGenerator.cs`.
2. **Хранилище** — `Services/ApplicationStore.cs`: CRUD, миграция старой схемы (детект по ключу "BankName",
   маппинг Тимер Банк/Иванов + поручитель — запись `ab6f3145-37cc-4da4-b322-a78ed1d1a30e` сохранена).
3. **Экспортер** — `Services/ApplicationsXmlExporter.cs`: 1 обращение = 1 XML, корень `Document` (schemaVersion="5.1"),
   Source (блок 46) → Data → Subject_FL/UL (Title + Events → FL_Event_1_1 → FL_55_Application, operationCode="A").
   Общий УИД у всех субъектов, роль: 1=заявитель, 2=поручитель.
4. **Валидатор** — `Services/XsdValidator.cs`: `XmlReaderSettings{ ValidationType=Schema, Schemas=XmlSchemaSet }`
   + `ValidationEventHandler`. **Критично (.NET 10): `XmlSchemaSet.Add` НЕ подтягивает `xs:include` автоматически**
   (проверено тестами в /tmp/opencode/xmlsev) — в набор добавляются ВСЕ `*.xsd` каталога `tt_5_1/`
   (Main, BKIApiCommonTypes, ReferencesTypes, Blocks, Events, BlocksCur, Notification*).
   Дубликатов типов между файлами нет (проверено). `MaxCharactersFromEntities=0` не ломает `&amp;` (проверено).
5. **Эндпоинт** — `GET /api/applications/{id:guid}/xml`: 404 если нет, 422+ошибки XSD при невалидном,
   200 `application/xml` + `Content-Disposition: attachment; filename=APP-*.xml`.

### Найденные и исправленные ошибки
- `XsdValidator`: .NET 10 API — `XmlReaderSettings.ValidationType/ValidationFlags/Schemas/ValidationEventHandler`,
  `e.Exception.LineNumber`, `MaxCharactersFromEntities` (старые `reader.Validating/ValidationType/Line/MaxCharactersInEntities` удалены).
- `ApplicationsXmlExporter(94)`: лишняя обёртка `<Title><Title>` (BuildSubject оборачивал результат BuildTitleFl,
  который сам создаёт Title) → убрана.
- `CreditApplication.cs`: добавлено `PersonData.PrevDocIssuer` (есть в XSD FL_5_PrevDoc).
- `ApplicationStore.cs`: CS0136 (конфликт `var g` в MigrateLegacy) → `gEl`; CS1106 (extension-метод в static-классе `LegacyJson`).

### Проверено
- Сборка: 0 ошибок, 0 warnings.
- `GET /api/applications/ab6f3145-37cc-4da4-b322-a78ed1d1a30e/xml` → **HTTP 200**, XML валиден по XSD (0 ошибок).
- 404 для несуществующего ID работает. Главная страница открывается.
- Приложение: http://localhost:5072 (pid см. `ss -tlnp | grep 5072`), лог `/tmp/opencode/blazor_app.log`.

### Тестовые площадки (вне репо)
- `/tmp/opencode/xmlsev/` — пробы .NET 10 XML API (reflection, валидация, MaxCharactersFromEntities).
- `/tmp/opencode/xmlexp/` — консолька: генерация XML через экспортер + валидация (XsdCatalogService, XsdValidator).
- `/tmp/opencode/uid_c/` — референс алгоритма УИД ЦБ.

### 2026-12-01: новое обращение «Вектор Сталь»
Добавлена запись `f961c7eb-3159-4bb9-bdad-7291e4602818`: заявитель ЮЛ ООО «Вектор Сталь» (кредит 25 000 000,00 RUB),
поручители: ФЛ Смирнов А.С. + ЮЛ ООО «ПромГарант»; источник — АО «Тимер Банк» (ИНН 1653016689, ОГРН 1021600000146,
лицензия № 1581 — с timerbank.ru/about/details). Общий УИД `79dab160-f550-185e-bcb4-294a643f6587-e`.
XML валиден (0 ошибок), эндпоинт 200. В data/applications.json — 2 записи.

### Git (запушено)
- `4ccdddb` — переделка ТТ 5.1 (модель, формы, экспортер, валидатор, УИД, справочники, эндпоинт, миграция)
- `2798a6c` — data/applications.json + .work/progress.md в репозитории (ignore снят)
- `ccf9f21` — данные: обращение «Вектор Сталь» (HEAD, main)

---

## 2026-12-02: переделка экспортера на xscgen-классы + XmlSerializer

Задание: «переделать проект CbrCreditHistoryApp на использование классов, сгенерированных
с помощью xscgen, вместо создания XML с нуля посредством XElement».

### Что сделано
1. **Сгенерированные классы** (первоначально отдельный проект `Tt51Models/` в корне репо,
   позже перенесены внутрь приложения — см. ниже):
   - `CbrCreditHistoryApp/Models/TT51/CbrCreditHistoryApp.Models.TT51.cs` — 564 класса,
     namespace `CbrCreditHistoryApp.Models.TT51`
     (сгенерировано: `xscgen -n CbrCreditHistoryApp.Models.TT51 --es tt_5_1/*.xsd`;
      `--es` — enumAsString, т.к. коды `"1.1"`/`"11"` дают коллизии имён enum).
   - net10.0.
3. **`Services/ApplicationsXmlExporter.cs` — переписан целиком** (был XElement, 311 строк → строит граф
   `Document` из `Tt51Models` и сериализует `XmlSerializer`):
   - `Document` (attr SchemaVersion="5.1", Inn, Ogrn, SourceId, RegNumberDoc, DateTimeDoc, SubjectsCount,
     GroupBlocksCount) → `Source.Fl46Ul36OrgSource` (блок 46) → `Data.SubjectFl[]/SubjectUl[]`
     (Title + Events → FlEvent11/UlEvent11 → Fl55Application/Ul45Application, operationCode="A").
   - existType-пары (`*_0`/`*_1`): выбранная = `string.Empty` (пустой элемент), другая = null (опущена).
   - `sum`/`loanSum` — `decimal.Parse(Invariant)` + `SumSpecified/LoanSumSpecified=true` (оба с currency — либо оба, либо ни одного).
   - `PurposeCode` — коллекция, `Add` на каждый код.
   - `XsdValidator.cs` — без изменений (валидация по XSD остаётся на сервере).
4. **Пост-процессинг xs:date** — `XmlSerializer` пишет `DateTime` как `yyyy-MM-ddTHH:mm:ss` (Kind=Unspecified,
   без offset), что не проходит валидацию `xs:date` (нужна только дата). Regex `XsdDateFix` по белому списку
   элементов (`applicationDate|stageDate|approvalEndDate|stageEndDate|endDate|sourceCreditInfoDate|date`)
   обирает `T00:00:00` **только если за датой нет `+`/`-`** (lookahead `(?![+-])`) — не задевает `eventDateTime`/`dateTimeDoc`,
   у которых Kind=Local → с offset.
   **Примечание:** `eventDateTimeType` (BKIApiCommonTypes.xsd:330) требует строго 25 символов
   `(19|20)\d{2}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}[+-]\d{2}:\d{2}` — без дробных секунд. `AsLocal()` обирает
   миллисекунды, иначе `.737453` ломает паттерн.

### Найденные и исправленные ошибки
- `CS0246 XmlSerializer` — не хватало `using System.Xml.Serialization;`.
- `CS0200 TaxNumGroupFl46Ul36OrgSource read-only` — в `Fl46Ul36OrgSourceType` это `Collection<T>` с `private set`;
  исправлено: `.Add(new ...)` вместо `= new ...`.
- `eventDateTimeType` Pattern: `DateTime.Now` несёт микросекунды (`.737453`) → `AsLocal()` обирает до секунд.
- **Кодировка:** `XmlWriter` в `StringBuilder` всегда пишет `encoding="utf-16"` в декларацию (даже с
  `Settings.Encoding=UTF8` — проверено тестом в `/tmp/opencode/xmlenc/`), при этом эндпоинт отдаёт UTF-8 →
  несовпадение. Исправлено: сериализация в **`MemoryStream`** (писатель реально кодирует в UTF-8),
  `Encoding.UTF8.GetString(...)` → декларация `utf-8` = фактическая кодировка.

### Проверено
- Сборка: **0 ошибок, 0 warnings**.
- Валидация XSD обеих записей (харнес `/tmp/opencode/xmlexp/`): **ФЛ `ab6f3145…` — valid=True errors=0;
  ЮЛ `f961c7eb…` — valid=True errors=0**.
- **Смысловое сравнение** старого (XElement) и нового (XmlSerializer) XML (Python, нормализация дерева,
  отброс деклараций): **ИВАНОВ — ИДЕНТИЧНЫ; ВЕКТОР — ИДЕНТИЧНЫ** (все элементы, атрибуты, текст 1-в-1).
- Приложение перезапущено (pid на :5072), `GET /api/applications/{id}/xml` для обеих записей → **HTTP 200**,
  `content-type: application/xml; charset=utf-8`, декларация `encoding="utf-8"`,
  `T00:00:00` остался только в атрибутах `dateTimeDoc`/`eventDateTime` (с offset `+03:00` — легально).
- В data/applications.json — 2 записи (Иванов ФЛ; Вектор Сталь ЮЛ + 2 поручителя).

### Git (запушено)
- `cf033b3` (HEAD, main) — Экспортер XML: XElement → xscgen-классы (Tt51Models) + XmlSerializer
  (Tt51Models/ закоммичена: CbrCreditHistoryApp.Models.TT51.cs + Tt51Models.csproj; bin/obj в .gitignore).

### 2026-12-02 (2): перенос сгенерированных классов в CbrCreditHistoryApp
Задание: «перенеси сгенерированные классы из проекта Tt51Models в проект CbrCreditHistoryApp».
- `git mv Tt51Models/CbrCreditHistoryApp.Models.TT51.cs CbrCreditHistoryApp/Models/TT51/`
  (папка соответствует namespace `CbrCreditHistoryApp.Models.TT51`).
- `Tt51Models/` удалён (csproj удалён, bin/obj зачищены); из `CbrCreditHistoryApp.csproj`
  убран `<ProjectReference Include="..\Tt51Models\Tt51Models.csproj" />`.
- Комментарий в `ApplicationsXmlExporter.cs` обновлён (указана новая папка `Models/TT51/`).
- Оба csproj были net10.0 + Nullable/ImplicitUsings — свойств не потеряно;
  `NoWarn CS1591` не понадобился (у сгенерированного кода есть XML-доки) — сборка 0 warnings.
- **Регенерация классов при правках XSD (новая процедура):**
  `cd CbrCreditHistoryApp/Models/TT51 && xscgen -n CbrCreditHistoryApp.Models.TT51 --es ../../../tt_5_1/*.xsd`
  (файл перезапишется на месте; старое имя файла `CbrCreditHistoryApp.Models.TT51.cs` сохраняется).
- Проверено: сборка 0 ошибок/0 warnings; валидация XSD обеих записей — valid=True errors=0;
  приложение перезапущено, эндпоинты → HTTP 200 (`application/xml; charset=utf-8`).
- Статус git: перенос закоммичен и запушен по правилу — `bceed65` (git rename на 100%).

### 2026-12-02 (3): SQL Server — БД проекта
- SQL Server 2025 (17.0.5065.9) на localhost:1433; логин `sa`, пароль — у пользователя (в репо НЕ записан).
- **Создана БД `CbrCreditHistoryApp`**: ONLINE, MULTI_USER, FULL recovery, compatibility_level 170.
- Тулза администрирования (C#, Microsoft.Data.SqlClient): `/tmp/opencode/mssql/`
  (команды: `list`, `create <имя>`, `info <имя>`, либо произвольный SELECT).
- Таблиц пока нет (только база). Приложение пока работает на JSON-хранилище `ApplicationStore`;
  строки подключения в проект не добавлялись — ждёт задачи по переносу данных на SQL Server.

### 2026-12-03: логин приложения + права на БД
- Создан серверный логин **`cbr_ch_app`** (пароль выдал пользователь; **в репозиторий НЕ записан**).
  Параметры: `CHECK_POLICY=OFF`, `CHECK_EXPIRATION=OFF`, `DEFAULT_DATABASE=CbrCreditHistoryApp`.
- В БД `CbrCreditHistoryApp` создан пользователь `cbr_ch_app` (`SQL_USER`, `DEFAULT_SCHEMA=dbo`)
  и добавлен в роль **`db_owner`** (полные права: CREATE/ALTER/DROP таблиц, DML, и т.д.).
- Проверено: логин активен (`is_disabled=0`), пользователь в `db_owner`,
  реальное подключение под `cbr_ch_app` работает и запись возможна
  (write-тест: CREATE/INSERT/SELECT/DROP таблицы → `TESTLOGIN OK`).
- Скрипт создания: `/tmp/opencode/mssql/create_login.sql` (локально, не в репо).
  Проверка: `/tmp/opencode/mssql/verify_login.sql` + `testlogin cbr_ch_app <пароль> CbrCreditHistoryApp`.
- Строка подключения для приложения (без пароля в репо, пароль — у пользователя):
  `Server=localhost,1433;Database=CbrCreditHistoryApp;User Id=cbr_ch_app;Password=<пароль>;TrustServerCertificate=True`
