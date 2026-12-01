# Положение Банка России № 758-П «О порядке формирования кредитной истории»

Исходный документ: отсканированный PDF (182 стр., без текстового слоя, 200/300 dpi)
— [cbr.ru/ckki/poryadok-formirovaniya-kreditnoy-istorii/](https://www.cbr.ru/ckki/poryadok-formirovaniya-kreditnoy-istorii/)

**Реквизиты:** Положение Банка России от 11.05.2021 № 758-П (протокол СД ЦБ РФ от 23.04.2021 № ПСД-9),
принято на основании 218-ФЗ «О кредитных историях», вступило в силу 01.01.2022.
Отменяет Указания ЦБ 3465-У (2014) и 5251-У (2019).
Это исходная версия 2021 г. (действующая редакция имеет поправки, последняя — ред. от 29.09.2025).

## Структура каталога

| Файл / каталог | Назначение |
|---|---|
| `cbr_doc.pdf` | Исходный отсканированный PDF (14,4 МБ, 182 стр.) |
| `full_ocr.txt` | **Полный OCR всего документа** (tesseract, rus+eng; стр. 118–172 — с поворотом, см. `txts_rot/`) |
| `txts/p-001.txt … p-182.txt` | OCR постранично (200 dpi) |
| `pages/p-001.pgm … p-182.pgm` | Растры страниц 200 dpi (pdftoppm), вход для tesseract |
| `hi1-001.pgm … hi6-006.pgm`, `hi182-182.pgm` | Ключевые страницы в 300 dpi (титул, основной текст, последняя) |
| `h1.txt … h6.txt`, `h182.txt` | OCR основного текста (10 пунктов Положения) в 300 dpi |
| `p1.txt`, `dbg.txt`, `dbg-002.pgm` | Вспомогательные промежуточные прогоны OCR |
| `cbr_doc.txt` | Попытка извлечения встроенного текста (182 байта — PDF без текстового слоя) |
| `txts_rot/p-118.txt … p-172.txt` | **Повторное распознавание страниц 118–172 с поворотом** (в исходнике повёрнуты на 90° CW: Разделы 5–6); заменены в `full_ocr.txt` |
| `u7186.pdf` | Указание ЦБ от 29.09.2025 № 7186-У (29 стр.) — изменения 758-П и 5791-У |
| `u7186.txt` | **Чистый OCR 7186-У** (tesseract rus+eng 200/300 dpi, титул/преамбула сверены визуально) |
| `u7186_embedded.txt` | Встроенный слой 7186-У (мусор Canon OCR, оставлен для справки) |
| `u7186_pages/`, `u7186_txts/`, `u7186_new.txt` | Промежуточные материалы OCR 7186-У |
| `tt_5_1.pdf` | ТТ 5.1 «Технические требования к формированию показателей кредитной информации» (с 01.07.2026, 123 стр.) |
| `tt_5_1.txt` | OCR ТТ 5.1 |
| `tt_5_1.zip`, `tt_5_1/` | **Официальные XSD-схемы 5.1** (сборка 17.11.2025): Main.xsd, BKIApiCommonTypes.xsd, ReferencesTypes.xsd, Blocks.xsd, BlocksCur.xsd, Events.xsd, NotificationOfAcceptance.xsd, NotificationOfReceipt.xsd |

## Как повторяемо получить OCR

```bash
pdftoppm -r 200 cbr_doc.pdf pages/p -pgm
for i in $(seq -w 1 182); do tesseract pages/p-$i.pgm txts/p-$i -l rus+eng; done
# Страницы 118–172 в скане повёрнуты на 90° CW — распознавать после Image.rotate(-90):
for i in $(seq 118 172); do
  pdftoppm -r 200 -png -f $i -l $i cbr_doc.pdf rot_$i
  python3 -c "from PIL import Image; Image.open('rot_$i-$i.png').rotate(-90, expand=True).save('rot_${i}cw.png')"
  tesseract rot_${i}cw.png txts_rot/p-$i -l rus+eng
done
cat txts/p-00{1..9}.txt txts/p-0{1,2}*.txt … > full_ocr.txt   # str. 1–117
cat txts_rot/p-{118..172}.txt >> full_ocr.txt                  # str. 118–172 (поворот)
cat txts/p-17[3-9].txt txts/p-18[0-2].txt >> full_ocr.txt      # str. 173–182
```

## Описание XML-формата кредитной истории (ТТ и XSD)

XML-формат **не описан** в самом 758-П: пункт 1.6 раздела 1 приложения 3 ссылается
на «раздел 6 приложения 3» (ТТ к показателям), глава 4 приложения 3 — на
форматно-логический контроль. Официальное описание формата — в документе ЦБ
**«Технические требования к формированию показателей кредитной информации» (ТТ)**,
разработанных по п. 1.6 р. 1 приложения 3 к 758-П, + архив XSD-схем.

Официальный каталог со всеми версиями:
[https://www.cbr.ru/ckki/poryadok-formirovaniya-kreditnoy-istorii/](https://www.cbr.ru/ckki/poryadok-formirovaniya-kreditnoy-istorii/)
(раздел «Технические требования к формированию показателей кредитной информации»).

| Версия ТТ | Период действия | PDF | XSD |
|---|---|---|---|
| **5.1** (ред. 7186-У) | с 01.07.2026 | [185177](https://www.cbr.ru/Content/Document/File/185177/tech_5_1_19112025.pdf) | [185178](https://www.cbr.ru/Content/Document/File/185178/tech_5_1_19112025.zip) |
| 5.0 | с 01.04.2026 | [185175](https://www.cbr.ru/Content/Document/File/185175/) | [185176](https://www.cbr.ru/Content/Document/File/185176/) |
| 4.1 (ред. 6878-У) | 01.10.2025 – 30.06.2026 | [176885](https://www.cbr.ru/Content/Document/File/176885/) | [176886](https://www.cbr.ru/Content/Document/File/176886/) |
| 3.0 | 01.03.2025 – 30.09.2025 | [170444](https://www.cbr.ru/Content/Document/File/170444/) | [170445](https://www.cbr.ru/Content/Document/File/170445/) |
| 2.2 | 01.10.2024 – 30.09.2025 | [162425](https://www.cbr.ru/Content/Document/File/162425/) | [162426](https://www.cbr.ru/Content/Document/File/162426/) |
| 1.2 | 01.10.2023 – 30.09.2024 | [156576](https://www.cbr.ru/Content/Document/File/156576/) | [156577](https://www.cbr.ru/Content/Document/File/156577/) |
| 2.0 (тест) | — | [156391](https://www.cbr.ru/Content/Document/File/156391/) | JSON-формат: [156392](https://www.cbr.ru/Content/Document/File/156392/), XSD: [156393](https://www.cbr.ru/Content/Document/File/156393/) |

**Состав XSD 5.1** (`tt_5_1/`, сборка 17.11.2025):

| Схема | Роль |
|---|---|
| `Main.xsd` | Корневой элемент `<Document>`: choice по источнику (46/47/48 → Организация / ФЛ / Арендный менеджер), `Subject_FL` / `Subject_UL`, `Title`, `Events`; версии в атрибутах, `xs:annotation` — описания |
| `BKIApiCommonTypes.xsd` | Общие типы API БКИ |
| `ReferencesTypes.xsd` | Типы справочников |
| `Blocks.xsd` | Блоки показателей (112 типов, 1254 `xs:element`) |
| `BlocksCur.xsd` | Текущие блоки |
| `Events.xsd` | События: ~30 `FL_Event_*` / `UL_Event_*` (суффиксы `_current` / `_new`) |
| `NotificationOfAcceptance.xsd` | Извещение БКИ о принятии / частичном принятии / непринятии |
| `NotificationOfReceipt.xsd` | Уведомление о получении |

Требования к файлу (раздел 4 ТТ): XML, соответствие `Main.xsd`, кодировка UTF-8,
лимит 5 Мбайт (2,5 Мбайт в архиве) для событий 2.13.12.13.5, 3.1.1, 4.1.1.

**Связь с нормативными актами:** 758-П (п. 1.6 р. 1 прил. 3; раздел 6 прил. 3) →
7186-У (изменения 758-П и **5791-У**) → ТТ 5.1 (формат + XSD).

**5791-У** — Указание Банка России от 11.05.2021 «О требованиях к составу и формату
запроса о предоставлении кредитного отчета» (изменено 7186-У):
- пункт 2: «Запрос… должен быть сформирован в виде файла, имеющего формат **XML**»;
- приложение 1: состав сведений запроса;
- пункт 3: правила поиска информации БКИ (сопоставление набора сведений
  из запроса и титульных частей кредитных историй).
