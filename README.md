# SoloVoice AI

[English](#solovoice-ai) | [Русский](#solovoice-ai-ru)

**SoloVoice AI** is a lightweight, real-time target speaker extraction tool designed for dormitories, shared rooms, and noisy environments. Unlike standard noise suppressors that only filter out static background sounds, SoloVoice AI locks onto **your specific voice** and filters out other people talking nearby, along with ambient room noise.

Built for daily use and gaming, it runs with **~2% CPU usage** and **~50 ms latency**, requiring zero manual audio routing.

## Key Features

- **12-Second Voice Enrollment:** Record a quick 12-second sample speaking normally to calibrate the model to your voice profile. No scripted text required—just say anything.
- **3 Isolation Presets:**
  - **Soft:** Preserves your natural voice quality with virtually zero artifacts while gently suppressing background voices and ambient noise.
  - **Balanced:** The middle ground between clean vocal timbre and strong background voice rejection.
  - **Maximum:** Aggressive isolation that cuts out surrounding speech and noise as much as possible, keeping only your voice.
- **Automated Setup (Runtime & VB-Cable):**
  - The installer automatically checks for **.NET Desktop Runtime 9.0 (x64)** and installs it if missing.
  - On first launch, the app automatically downloads and configures the **VB-Cable** virtual audio driver directly from the official VB-Audio website (a direct link to VB-Audio is also built into the interface).
- **Smart Windows Mic Auto-Switching:**
  - **On Launch:** Automatically switches your default Windows recording device to `CABLE Output` so Discord, games, and browsers immediately receive the cleaned audio.
  - **On Exit:** Automatically restores your physical microphone as the default Windows device when you close the app—so you never accidentally leave yourself muted in other apps.
- **System Tray Controls:** Runs quietly in the background with quick tray menu toggles for **Voice Isolation** and **Voice Changer**, plus one-click options to open the main window or exit the app.
- **Low Latency & Lightweight:** ~50 ms processing delay and ~2% CPU load, keeping frame rates intact during gaming.
- **Built-in Voice Changer:** Includes 8 classic voice presets added just for fun when you want to mess around on calls or in-game chat.

## Requirements

- **OS:** Windows 10 / 11 (x64)
- **Runtime:** **.NET Desktop Runtime 9.0 (x64)** (handled automatically by the installer)

## Installation & Quick Start

1. Download and run the **SoloVoice AI** installer from the **Releases** page (if **.NET Desktop Runtime 9.0 (x64)** is not on your PC, the installer will install it automatically).
2. Launch **SoloVoice AI**—on first run, the app will automatically download and set up the **VB-Cable** driver from the official VB-Audio website.
3. If you have multiple microphones connected, select the physical microphone you want to isolate inside **SoloVoice AI**.
4. Record a **12-second sample** of your voice.
5. Pick your isolation preset (**Soft**, **Balanced**, or **Maximum**).
6. Your cleaned voice is now active across Windows. Minimize the app to the system tray for quick toggles, and when you close it, Windows automatically switches back to your standard microphone.

## Windows Sound Settings (Important)

Once **VB-Cable** is installed, you will see three virtual devices in Windows Sound settings (`CABLE In 16ch` and `CABLE Input` under **Output**, and `CABLE Output` under **Input**).

- **Do NOT switch your Windows Output to VB-Cable:** Keep your Windows playback/output device set to your actual headphones or speakers (if you have multiple audio devices, you can freely switch between your headphones and speakers as usual).
- **Do NOT disable or remove the virtual devices:** Do not disable, uninstall, or deny audio access to `CABLE Input`, `CABLE In 16ch`, or `CABLE Output` in Windows settings—SoloVoice AI relies on them internally to route and filter your voice, and disabling them will break audio processing.
- **Everything is automatic:** You do not need to change anything manually in Windows Sound settings. Simply pick your target microphone inside **SoloVoice AI**, and the app handles all routing automatically on launch and exit.

## License & Third-Party Components

- **SoloVoice AI** is released under the **MIT License**.
- **ONNX Runtime** — licensed under the **MIT License** (used for quantized `int8` target speaker extraction inference).
- **RNNoise** — licensed under the **BSD 3-Clause License** (used for real-time noise suppression).
- **VB-Cable** — freeware virtual audio driver by [VB-Audio Software](https://vb-audio.com/Cable/) (downloaded directly from the official VB-Audio website).

---

# SoloVoice AI (RU)

**SoloVoice AI** — это лёгкое приложение для выделения целевого голоса в реальном времени, созданное для общежитий, общих комнат и шумных помещений. В отличие от обычных шумодавов, которые убирают только монотонный фоновый шум, SoloVoice AI привязывается именно к **вашему голосу** и отсекает голоса других людей рядом, а также посторонние звуки в комнате.

Приложение рассчитано на повседневное использование и игры: оно нагружает процессор всего на **~2%**, имеет задержку **~50 мс** и не требует ручной настройки звука.

## Основные возможности

- **Калибровка голоса за 12 секунд:** Запишите короткий 12-секундный образец обычной речи, чтобы модель запомнила ваш профиль голоса. Специальный текст читать не нужно — просто скажите что угодно.
- **3 пресета изоляции:**
  - **Soft (Мягкий):** Сохраняет естественное звучание голоса практически без искажений, мягко подавляя чужие голоса и фоновый шум.
  - **Balanced (Сбалансированный):** Золотая середина между чистым тембром голоса и сильным отсечением посторонней речи.
  - **Maximum (Максимальный):** Агрессивная изоляция, максимально вырезающая окружающие голоса и шумы — остаётся только ваш голос.
- **Полностью автоматическая установка (Runtime и VB-Cable):**
  - Установщик сам проверяет наличие **.NET Desktop Runtime 9.0 (x64)** на ПК и доустанавливает его, если компонент отсутствует.
  - При первом запуске программа автоматически скачивает и настраивает виртуальный аудиодрайвер **VB-Cable** напрямую с официального сайта VB-Audio (в интерфейсе также есть кнопка-ссылка на сайт VB-Audio).
- **Умное автопереключение микрофона в Windows:**
  - **При запуске:** Автоматически переключает устройство записи по умолчанию в Windows на `CABLE Output`, чтобы Discord, игры и браузеры сразу получали очищенный звук.
  - **При закрытии:** Автоматически возвращает ваш обычный микрофон как устройство по умолчанию при выходе из программы, чтобы вы случайно не остались без звука в других приложениях.
- **Управление из системного трея:** Приложение удобно сворачивается в трей — в меню иконки есть быстрое включение/выключение **выделения голоса** и **изменения голоса**, а также кнопки открытия главного окна и выхода.
- **Низкая задержка и минимальная нагрузка:** Задержка обработки ~50 мс и нагрузка на ЦП ~2% не просаживают FPS в играх.
- **Встроенный Voice Changer:** Включает 8 классических пресетов изменения голоса, добавленных ради фана для звонков или голосового чата в играх.

## Требования

- **ОС:** Windows 10 / 11 (x64)
- **Компоненты:** **.NET Desktop Runtime 9.0 (x64)** (устанавливается автоматически через установщик)

## Установка и быстрый старт

1. Скачайте и запустите установщик **SoloVoice AI** со страницы **Releases** (если на компьютере нет **.NET Desktop Runtime 9.0 (x64)**, установщик сам его поставит).
2. Откройте **SoloVoice AI** — при первом запуске программа автоматически скачает с официального сайта VB-Audio и настроит виртуальный аудиодрайвер **VB-Cable**.
3. Если к ПК подключено несколько микрофонов, выберите нужный физический микрофон прямо в окне **SoloVoice AI**.
4. Запишите **12-секундный образец** вашего голоса.
5. Выберите нужный пресет изоляции (**Soft**, **Balanced** или **Maximum**).
6. Очищенный голос сразу начнёт работать как основной микрофон во всей системе. Можно свернуть окно в трей для быстрого управления, а после закрытия приложения Windows автоматически вернёт ваш обычный микрофон.

## Параметры звука Windows (Важно)

После установки **VB-Cable** в параметрах звука Windows появятся три виртуальных устройства (`CABLE In 16ch` и `CABLE Input` в разделе **Вывод**, а также `CABLE Output` в разделе **Ввод**).

- **Не переключайте вывод звука на виртуальные кабели:** В разделе «Вывод» должны оставаться выбраны ваши обычные наушники или колонки (если к ПК подключено несколько устройств воспроизведения, вы можете как обычно переключаться между своими наушниками и колонками).
- **Не отключайте и не удаляйте виртуальные устройства:** Нельзя удалять, отключать или запрещать доступ к `CABLE Input`, `CABLE In 16ch` и `CABLE Output` в настройках Windows — программа использует их для внутренней маршрутизации и очистки звука. Если их отключить, обработка голоса перестанет работать.
- **Всё настраивается автоматически:** Вручную менять что-либо в параметрах звука Windows не нужно — просто выберите нужный микрофон внутри самого приложения **SoloVoice AI**, а всё остальное оно сделает само при запуске и закрытии.

## Лицензия и сторонние компоненты

- **SoloVoice AI** распространяется под лицензией **MIT License**.
- **ONNX Runtime** — лицензия **MIT License** (используется для работы квантованной `int8`-модели выделения голоса).
- **RNNoise** — лицензия **BSD 3-Clause License** (используется для шумоподавления в реальном времени).
- **VB-Cable** — бесплатный виртуальный аудиодрайвер от [VB-Audio Software](https://vb-audio.com/Cable/) (загружается напрямую с официального сайта разработчика).