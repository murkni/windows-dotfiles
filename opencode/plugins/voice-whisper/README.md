# voice-whisper — голосовой ввод для OpenCode Desktop

Локальный whisper.cpp: запись с микрофона в окне, распознавание в главном процессе,
текст вставляется в промпт на позицию курсора. Без облака и API-ключей.

## Использование

- `Ctrl+Shift+Space` — начать запись, ещё раз — остановить и распознать.
- `/voice` в промпте — то же самое.
- Пока идёт запись, тост напоминает про хоткей; авто-стоп через 120 секунд.
- Перепривязать клавишу: **Settings → Shortcuts**, команда `Voice input (Whisper)`.
- Текст вставляется в composer, ничего не отправляется автоматически.

## Что установлено

```
%USERPROFILE%\.config\opencode\
├── opencode.json                     "plugins": ["...\\plugins\\voice-whisper"]
└── plugins\voice-whisper\
    └── gui-experimental.cjs          сам плагин (CJS, без сборки)
└── whisper\
    ├── bin\Release\whisper-cli.exe   whisper.cpp b5907 (CPU)
    └── models\ggml-small.bin         мультиязычная модель, 465 МБ
```

Плагин — один файл: загрузчик GUI не разрешает относительные `require`, а код окна
не должен трогать `process`/`fs` (они доступны только в главном процессе).

## Настройки (переменные окружения)

| Переменная | По умолчанию | Смысл |
| --- | --- | --- |
| `VOICE_WHISPER_LANG` | `ru` | язык распознавания (`auto` — определять) |
| `VOICE_WHISPER_MODEL` | `...\models\ggml-small.bin` | путь к модели |
| `VOICE_WHISPER_BIN` | `...\bin\Release\whisper-cli.exe` | путь к `whisper-cli.exe` |
| `VOICE_WHISPER_DIR` | `%USERPROFILE%\.config\opencode\whisper` | корень движка |

Сменить модель: положить `ggml-*.bin` в `models` и указать `VOICE_WHISPER_MODEL`.
`tiny`/`base` — быстрее и легче, `medium` — точнее, но заметно медленнее на CPU.

## Если что-то не работает

1. **Тост «Microphone permission denied»** — приложение не получило доступ к микрофону.
   Проверьте Windows: Параметры → Конфиденциальность → Микрофон → разрешить приложениям
   рабочего стола, и что выбрано верное устройство ввода.
2. **«whisper-cli.exe not found» / «model not found»** — проверьте пути выше.
3. **whisper запускается и сразу падает** — не хватает DLL рантайма. На этой машине
   в `bin\Release` дополнительно скопированы `vcruntime140_1.dll`, `vcomp140.dll` и
   `api-ms-win-crt-*.dll` (в системе отсутствовал UCRT и OpenMP-рантайм). При переезде
   на другую машину скопируйте папку `bin\Release` целиком.
4. **«whisper heard nothing»** — тихая запись; проверьте уровень микрофона.

## Удаление

Убрать путь из `plugins` в `%USERPROFILE%\.config\opencode\opencode.json` и удалить
`plugins\voice-whisper` и `whisper` (движок + модель).
