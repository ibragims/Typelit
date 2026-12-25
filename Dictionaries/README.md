# Словари Typelit

Отсюда Typelit скачивает словари для проверки правописания, когда в настройках нажимают «Скачать» или «Обновить». Каждый словарь лежит в своём файле. Лицензия Typelit на словари не распространяется: у каждого свой автор и своя лицензия.

| Файл | Язык | Автор | Лицензия | Источник |
|---|---|---|---|---|
| `ru.zip` | русский | © 1997-2008 Alexander I. Lebedev | BSD, текст в `LICENSE.txt` внутри файла | [LibreOffice, ru_RU](https://github.com/LibreOffice/dictionaries/tree/master/ru_RU) |
| `inh.zip` | ингушский | PaydaDosh, ganizhevAmirkhan, участники Википедии | CC BY-SA 4.0 | [PaydaDosh](https://github.com/paydadosh/ingush-frequency) 2026.11 (© 2026 PaydaDosh, CC BY 4.0), [ingush-language](https://github.com/ganizhevAmirkhan/ingush-language) (MIT по README), [ингушская Википедия](https://inh.wikipedia.org) (CC BY-SA 4.0) |
| `ce.zip` | чеченский | NM-development, участники Википедии | CC BY-SA 4.0 | [nmd-ce-ru-171k-v0](https://huggingface.co/datasets/NM-development/nmd-ce-ru-171k-v0) (MIT по описанию издателя), [чеченская Википедия](https://ce.wikipedia.org) (CC BY-SA 4.0) |

Русский словарь взят без изменений, только файлы переименованы.

Ингушский и чеченский словари - это списки отдельных слов, собранные для Typelit; тексты и переводы из источников не взяты. Слова приведены к одному написанию палочки, очищены от явного мусора и объединены. Языки не смешаны: у каждого свои источники и свой файл. Списки неполные и не вычитаны носителями языка, поэтому у них в `catalog.json` стоит `partial`: Typelit отмечает незнакомое слово, только если знает похожее.

`catalog.json` - список словарей для программы: версия, размер и контрольная сумма SHA-256 каждого файла. При замене словаря эти три значения и `version.txt` внутри файла меняются вместе с ним.
