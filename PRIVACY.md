# Typelit privacy policy

[Русская версия ниже](#политика-конфиденциальности-typelit)

Last updated: 24 December 2026

Typelit is a free program by IbraGims that turns text typed in Latin letters into Cyrillic and other alphabets. This policy covers the Microsoft Store version, the Windows version from GitHub and the macOS version.

**In short:** Typelit does not send what you type anywhere. There are no accounts, no ads, no analytics and no tracking. I do not receive, sell or share your data.

## What Typelit sees while it works

- **Keys you press.** To change letters as you type, Typelit reads key presses and keeps only the current word or combination in memory. This text is not saved, except for the learned words described below. On Windows, key presses are read with a Windows keyboard hook. On macOS, Typelit is an ordinary input method.
- **The active program and keyboard layout (Windows).** Typelit checks which program is in front and which layout it uses, to know whether to convert the text and whether the program is on your exclusion list.
- **Selected text and the clipboard (Windows).** Only when you press the "convert selected text" shortcut, Typelit copies the selected text, converts it, pastes the result and then puts back what was on the clipboard. If Windows clipboard history or sync is turned on, Windows itself may keep this text.

## What Typelit stores on your computer

- **Settings:** layouts, languages, shortcuts, the list of excluded programs and other options.
- **Learned words.** If you undo a combination with Escape, Typelit remembers the beginning of that word so that it does not join those letters again. In the Windows version you can turn this off with "Learn from Escape" and delete the words with "Forget learned words" in Settings → General.
- **Language files,** including any you create or change.
- **A small technical log (Windows)** with errors and events such as switching the language. It does not contain the text you type. Versions up to 3.0.6 also wrote learned words to this log; you can delete the file `log.txt` at any time.

If you export your settings to a file, that file contains your settings and learned words. You decide where to keep it and whom to give it to.

| Version | Where the data is | What happens when you uninstall |
|---|---|---|
| Microsoft Store | The app's own data folder, opened with Settings → General → "Settings folder" | Windows deletes the data together with the app |
| Windows, from GitHub | `%APPDATA%\Typelit` | The folder stays; you can delete it yourself |
| macOS | `~/Library/Application Support/Typelit` | You can delete the folder yourself |

## Internet connections

- **Microsoft Store version:** Typelit makes no internet connections of its own. Microsoft Store delivers the updates.
- **Windows version from GitHub:** starting with 3.0.6, Typelit asks GitHub once a day whether a new version is available. GitHub sees your IP address and the version of Typelit, as with any web request. You can turn this off in Settings → General. If the free .NET Desktop Runtime is missing, the installer downloads it from Microsoft.
- **macOS version:** Typelit makes no internet connections.

GitHub and Microsoft handle these requests under their own privacy policies. Microsoft may also show me general statistics and crash reports for the Store version. They do not contain the text you type.

## Children

Typelit does not knowingly collect personal information from anyone, including children.

## Changes and questions

If this policy changes, the new text and date will appear on this page. Questions: [github.com/ibragims/Typelit/issues](https://github.com/ibragims/Typelit/issues). Issues are public, so please do not include personal information.

---

# Политика конфиденциальности Typelit

Последнее обновление: 24 декабря 2026 года

Typelit - бесплатная программа от IbraGims, которая превращает текст, набранный латиницей, в кириллицу и другие алфавиты. Эта политика относится к версии из Microsoft Store, версии для Windows с GitHub и версии для macOS.

**Коротко:** Typelit никуда не отправляет то, что вы печатаете. В программе нет учётных записей, рекламы, аналитики и слежки. Я не получаю, не продаю и не передаю ваши данные.

## Что Typelit видит во время работы

- **Нажатия клавиш.** Чтобы менять буквы при наборе, Typelit читает нажатия и держит в памяти только текущее слово или сочетание. Этот текст не сохраняется, кроме выученных слов, о которых сказано ниже. В Windows нажатия читаются через клавиатурный перехватчик Windows. В macOS Typelit работает как обычный метод ввода.
- **Активная программа и раскладка (Windows).** Typelit проверяет, какая программа сейчас открыта и какая в ней раскладка, чтобы понять, нужно ли переводить текст и нет ли программы в исключениях.
- **Выделенный текст и буфер обмена (Windows).** Только когда вы нажимаете сочетание «перевести выделенный текст», Typelit копирует выделенное, переводит, вставляет результат и возвращает в буфер то, что там было. Если в Windows включены журнал или синхронизация буфера обмена, этот текст может сохранить сама Windows.

## Что Typelit хранит на вашем компьютере

- **Настройки:** раскладки, языки, сочетания клавиш, список программ-исключений и другие параметры.
- **Выученные слова.** Если отменить сочетание клавишей Escape, Typelit запоминает начало этого слова, чтобы больше не сливать в нём эти буквы. В версии для Windows это можно выключить переключателем «Учиться на Escape», а слова удалить кнопкой «Забыть выученные слова» в разделе «Настройки» → «Общее».
- **Файлы языков,** в том числе созданные или изменённые вами.
- **Небольшой технический журнал (Windows)** с ошибками и событиями, например переключением языка. Набранного текста в нём нет. Версии до 3.0.6 включительно записывали в него и выученные слова; файл `log.txt` можно удалить в любой момент.

Если сохранить настройки в файл, в нём будут ваши настройки и выученные слова. Где его хранить и кому передавать, решаете вы.

| Версия | Где лежат данные | Что будет при удалении программы |
|---|---|---|
| Microsoft Store | Собственная папка программы, открывается кнопкой «Папка настроек» в «Общем» | Windows удалит данные вместе с программой |
| Windows, с GitHub | `%APPDATA%\Typelit` | Папка останется, её можно удалить вручную |
| macOS | `~/Library/Application Support/Typelit` | Папку можно удалить вручную |

## Подключения к интернету

- **Версия из Microsoft Store:** Typelit сам к интернету не подключается. Обновления доставляет Microsoft Store.
- **Версия для Windows с GitHub:** начиная с 3.0.6, Typelit раз в сутки спрашивает у GitHub, нет ли новой версии. GitHub видит ваш IP-адрес и версию Typelit, как при любом веб-запросе. Это можно выключить в «Общем». Если на компьютере нет бесплатной среды .NET Desktop Runtime, установщик скачает её с сайта Microsoft.
- **Версия для macOS:** Typelit к интернету не подключается.

GitHub и Microsoft обрабатывают эти запросы по своим политикам конфиденциальности. Microsoft может также показывать мне общую статистику и отчёты о сбоях версии из Store. Набранного вами текста в них нет.

## Дети

Typelit сознательно не собирает личные данные ни у кого, в том числе у детей.

## Изменения и вопросы

Если политика изменится, новый текст и дата появятся на этой странице. Вопросы: [github.com/ibragims/Typelit/issues](https://github.com/ibragims/Typelit/issues). Обращения там видны всем, поэтому не пишите в них личные данные.