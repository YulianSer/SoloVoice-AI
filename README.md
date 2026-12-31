<a href="https://buymeacoffee.com/solovoiceai" target="_blank">
  <img src="https://cdn.buymeacoffee.com/buttons/v2/default-yellow.png" alt="Buy Me A Coffee" style="height: 45px !important; width: 162px !important;">
</a>

[![ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/yuliansersolovoice)

<img width="1200" height="950" alt="Annotation 2026-12-31 121706" src="https://github.com/user-attachments/assets/d6b67f82-16bd-448a-a789-462c58196196" />
<img width="1200" height="950" alt="Annotation 2026-12-31 121719" src="https://github.com/user-attachments/assets/b612481f-98a6-4f53-9686-5affc90884af" />
<img width="1200" height="950" alt="Annotation 2026-12-31 121733" src="https://github.com/user-attachments/assets/4ad63d37-c65e-4b2d-82f5-ccd74f624a94" />
<img width="222" height="150" alt="Annotation 2026-12-31 121921" src="https://github.com/user-attachments/assets/9f3e422b-d3c2-40b1-9db8-cbc8da9b2b74" />


🎥 [Video Demonstration — SoloVoice AI in Action (Before & After)]
(https://github.com/user-attachments/assets/a90e8793-2489-484a-9dbd-fae24c12fc71)

# SoloVoice AI


[English](#english) | [Русский](#русский)

---

<a name="english"></a>
## SoloVoice AI (EN)

**SoloVoice AI** is a lightweight, real-time target speaker extraction and microphone processing tool for **Windows** and **Linux**, built for dormitories, shared rooms, and noisy environments. Unlike standard noise suppressors that only filter out static background noise, SoloVoice AI locks onto **your specific voice** from a 12-second sample and mutes other people talking nearby, along with ambient room noise and PC speaker echo.

Built for daily calls, streaming, and gaming, it runs locally on CPU at **~2% usage** with **~21–45 ms latency** and zero manual audio routing.

### Key Features

* **Cross-Platform (Windows & Native Linux):**
  * **Windows 10 / 11 (x64):** Single-file graphical installer (`SoloVoice_AI_Setup_v*.exe`) with automatic `.NET 9` & `VB-Cable` setup and optional direct `Voicemeeter SDK` integration.
  * **Linux (x86_64 — Ubuntu, Debian, Mint, Fedora, openSUSE, Arch, SteamOS & more):** Native **Avalonia UI** + **PipeWire / PulseAudio** application distributed as 1-click Software Center installers (`.deb`, `.rpm`, and universal `.AppImage`)—**no terminal required** and **no external virtual-cable driver needed**.
* **12-Second Voice Enrollment:** Record a quick 12-second sample speaking normally to calibrate the model to your voice profile. No scripted text required—just say anything.
* **3 AI Isolation Modes (Smart Single & Dual-AI Pipeline):**
  * **Soft (Gentle):** Runs purely on the primary `VoxLock TSE-BSRNN` model without `RNNoise`, preserving natural vocal warmth with lower latency.
  * **Balanced:** Uses the primary `TSE-BSRNN` model for clean vocal timbre and strong background speech rejection without over-processing.
  * **Maximum:** Combines **two neural networks (`VoxLock TSE-BSRNN` + `RNNoise`)** for aggressive isolation that cuts out heavy noise and loud background conversations completely.
* **Real-Time Speaker & System Audio Cancellation (Loopback AEC):** Built-in `48 kHz` `AcousticEchoCanceller` captures system speaker playback (via WASAPI Loopback on Windows and `<sink>.monitor` on Linux PipeWire/PulseAudio) to cancel music, YouTube videos, game audio, and incoming voices from desktop or laptop speakers across all modes.
* **4 Acoustic Microphone Calibration Profiles:**
  * **Headset / Lavalier:** Cuts close-mic breath plosives (105 Hz), restores warm chest body, and smooths harsh midrange peaks.
  * **Condenser:** Cleans low desk rumble and room boxiness while gently taming bright sibilance (`s`, `sh`).
  * **Dynamic:** Controls close-talk proximity mud and opens up upper frequencies for crisp articulation.
  * **Laptop / Webcam:** Cuts chassis fan hum (120 Hz), removes hollow room resonance, and boosts distant speech clarity.
* **Built-In Studio DSP & 10-Second A/B Mic Test:** Includes Auto Gain volume leveling, Voice & Tone EQ / De-Esser, clear in-app explanations for every setting, and a **10-second Original vs. Processed test recorder** with live countdown so you can hear exact changes before joining a call.
* **One-Click Voice Changer (12 Presets):** Instant pre-tuned voice effects (including *Radio Broadcaster*, *High Voice*, *Vintage Phone*, *Haunting Ghost*, and more) with no complicated sliders.
* **Automatic Linux Missing-Component Detection & Official-Repo Auto-Download:** On Linux, both the graphical package installers, the smart pre-flight launcher, and the in-app **Linux Component Checker** automatically verify whether any required system packages (`libpulse0`, `pactl`, `pipewire-pulse`, `libX11`, `libXi`, `fontconfig`) are missing on your distro, notify you clearly, and download them automatically from your distribution's official repositories via graphical Polkit (`pkexec`).
* **Automatic Online Updates (`SHA-256` Verified):** Checks GitHub Releases on launch, verifies cryptographic `SHA-256` checksums (plus `Authenticode` signatures on Windows), downloads updates with live progress, and updates in-place while preserving your voice profile and settings.
* **Global Hotkeys & Bottom HUD Overlay:** Bind custom background shortcuts in **⚙ Settings** to toggle Voice Isolation ON/OFF or jump straight to *Maximum*, *Balanced*, or *Gentle* mode, complete with a non-intrusive translucent OSD pill at the bottom of the screen.
* **Direct Voicemeeter Audio SDK Integration (`⚙ Settings`, Windows):** Users of **Voicemeeter** (*Standard*, *Banana*, or *Potato*) on Windows can enable direct in-mixer DSP via the official **Voicemeeter Remote Audio Callback API** on Hardware Input `Strip #1–#5` with automatic `Patch.insert` routing.
* **Optional OS Autostart (Off by Default) & 26-Language Support:** Optional autostart toggle (launches quietly into the system tray) and full localization across **all 24 official European Union languages + Ukrainian + Russian (26 languages total)**.

### Requirements

* **Windows:** Windows 10 / 11 (`x64`) — `.NET Desktop Runtime 9.0` is checked and installed automatically by `SoloVoice_AI_Setup.exe`.
* **Linux:** Any `64-bit (x86_64)` Linux distribution with **PipeWire** (`pipewire-pulse`) or **PulseAudio** (Ubuntu 20.04+, Debian 11+, Linux Mint 21+, Pop!_OS, Fedora 38+, openSUSE, Arch Linux, Manjaro, SteamOS). The Linux packages are **self-contained** (no `.NET` installation needed), and any missing system audio/X11 libraries are automatically fetched from official distro repositories.

### Installation & Quick Start

#### Windows (`SoloVoice_AI_Setup_v*.exe`)
1. Download and run `SoloVoice_AI_Setup_v*.exe` from the **Releases** page.
2. Launch **SoloVoice AI**—on first run, the app automatically downloads and sets up the **VB-Cable** driver from the official VB-Audio website.
3. Select your physical microphone and **Microphone Type** profile, record a **12-second sample** of your voice, and pick an isolation mode (*Soft*, *Balanced*, or *Maximum*).

#### Linux (`.deb` / `.rpm` / `.AppImage` — No Command Line Needed)
1. Download the package matching your Linux distribution from the **Releases** page:
   * **Ubuntu / Debian / Linux Mint / Pop!_OS / Zorin OS:** `SoloVoice_AI_v*_amd64.deb` — simply **double-click** the `.deb` file to open it in **Ubuntu App Center / GNOME Software / KDE Discover / GDebi** and click **Install** (just like Google Chrome or Steam). Missing dependencies are resolved automatically from official Ubuntu/Debian repositories.
   * **Fedora / RHEL / Rocky / AlmaLinux / openSUSE:** `SoloVoice_AI_v*_x86_64.rpm` — **double-click** the `.rpm` file to install via **GNOME Software / KDE Discover**.
   * **Arch Linux / Manjaro / SteamOS / Universal Linux:** `SoloVoice_AI_v*_x86_64.AppImage` — allow executing as a program in file properties and double-click to run anywhere (if any system audio library is missing, SoloVoice AI will offer to install it automatically via a graphical prompt).
2. Open **SoloVoice AI** from your applications menu. It automatically creates a native virtual microphone named **`SoloVoice AI Microphone`**, switches active voice apps (*Discord*, *Telegram*, *OBS*, browsers, games) to it, and restores your physical microphone automatically when you exit.

### Windows Sound Settings (Important for Windows Users)

Once **VB-Cable** is installed on Windows, three virtual devices appear in Windows Sound settings (`CABLE In 16ch` and `CABLE Input` under **Output**, and `CABLE Output` under **Input**):

* **Do NOT switch your Windows Output to VB-Cable:** Keep your Windows playback/output device set to your actual headphones or speakers.
* **Do NOT disable or remove the virtual devices:** SoloVoice AI relies on `CABLE Input`, `CABLE In 16ch`, and `CABLE Output` internally to route and filter your voice.
* **Everything is automatic:** SoloVoice AI switches your default mic on launch and restores it on exit (both on Windows and on Linux via PipeWire/PulseAudio).

### Repository Source Code Layout

All source code for both platforms lives inside this single repository:

* **Repository Root (`/`, `SoloVoice.csproj`, `Audio/`, `Dsp/`, `Services/`, `Models/`, `Installer/`):** Complete Windows WPF / WASAPI / `Setup.exe` source code + shared cross-platform `48 kHz` neural DSP engine (`Dsp/`), ONNX weights (`Models/`), atomic profile storage, and 26-language catalogs (`Services/Loc*.cs`).
* **[`Linux Source Code/`](Linux%20Source%20Code) (`SoloVoice.Linux.csproj`, `Audio/`, `Services/`, `Native/`, `Packaging/`):** Complete native Linux port built with **Avalonia UI** and **PipeWire / PulseAudio**, including the Linux dependency auto-installer (`LinuxDependencyChecker.cs`), X11 `XInput2` global hotkeys, and the cross-platform `.deb` / `.rpm` / `.AppImage` package builder (`Packaging/`).

### License & Third-Party Components

SoloVoice AI is built exclusively on permissive open-source software and documented public audio SDKs. Complete license texts and copyright notices are distributed in [`THIRD_PARTY_NOTICES.txt`](THIRD_PARTY_NOTICES.txt) and [`CREDITS.md`](CREDITS.md):

* **SoloVoice AI** — released under the **MIT License**.
* **VoxLock (`TSE-BSRNN` & Distilled `int8` Streaming Weights)** — Copyright (c) Arbaz Siddiqui ([arbazsiddiqui/voxlock](https://github.com/arbazsiddiqui/voxlock)) and YamiSukkehirho ([YamiSukkehirho/voxlock-distill](https://github.com/YamiSukkehirho/voxlock-distill)), licensed under the **Apache License 2.0**.
* **REAL-TSE / WeSep & SpeechBrain ECAPA-TDNN** — Copyright (c) Ke Zhang / WeNet Community ([wenet-e2e/wesep](https://github.com/wenet-e2e/wesep)) and SpeechBrain Authors ([speechbrain/speechbrain](https://github.com/speechbrain/speechbrain)), licensed under the **Apache License 2.0**.
* **Xiph.Org RNNoise** — Copyright (c) Jean-Marc Valin / Xiph.Org Foundation / Mozilla Corporation ([xiph/rnnoise](https://github.com/xiph/rnnoise)), licensed under the **BSD 3-Clause License** (used in *Maximum* isolation mode).
* **Microsoft ONNX Runtime** — Copyright (c) Microsoft Corporation ([microsoft/onnxruntime](https://github.com/microsoft/onnxruntime)), licensed under the **MIT License**.
* **Avalonia UI & AppImage Type-2 Runtime (Linux Port)** — Copyright (c) AvaloniaUI OÜ ([AvaloniaUI/Avalonia](https://github.com/AvaloniaUI/Avalonia)) and The AppImage Project ([AppImage/type2-runtime](https://github.com/AppImage/type2-runtime)), licensed under the **MIT License**.
* **VB-Audio Voicemeeter Remote API (`Voicemeeter-SDK`) & VB-Cable (Windows only)** — Copyright (c) Vincent Burel / [VB-Audio Software](https://vb-audio.com/) ([vburel2018/Voicemeeter-SDK](https://github.com/vburel2018/Voicemeeter-SDK)). Loaded dynamically on Windows without redistributing proprietary VB-Audio binaries.

### Code Signing
Free code signing provided by [SignPath.io](https://signpath.io/), using a certificate by [SignPath Foundation](https://signpath.org/).

---

<a name="русский"></a>
## SoloVoice AI (RU)

**SoloVoice AI** — это лёгкое приложение для выделения целевого голоса и обработки микрофона в реальном времени для **Windows** и **Linux**, созданное для общежитий, общих комнат и шумных помещений. В отличие от обычных шумодавов, которые убирают только монотонный фоновый шум, SoloVoice AI привязывается к **вашему голосу** по 12-секундному образцу и отсекает разговоры других людей рядом, бытовой шум и звук из колонок ПК.

Приложение рассчитано на повседневные звонки, стримы и игры: оно работает локально на CPU с нагрузкой **~2%**, задержкой **~21–45 мс** и без ручной настройки звука.

### Основные возможности

* **Кроссплатформенность (Windows и нативный Linux):**
  * **Windows 10 / 11 (x64):** Умный установщик из одного файла (`SoloVoice_AI_Setup_v*.exe`) с автопроверкой `.NET 9`, автоустановкой `VB-Cable` и поддержкой `Voicemeeter SDK`.
  * **Linux (x86_64 — Ubuntu, Debian, Mint, Fedora, openSUSE, Arch, SteamOS и др.):** Нативное приложение на **Avalonia UI** + **PipeWire / PulseAudio** с готовыми графическими установщиками (`.deb`, `.rpm` и универсальный `.AppImage`) — **устанавливается двойным кликом через Магазин приложений без командной строки** и **не требует сторонних драйверов виртуального кабеля**.
* **Калибровка голоса за 12 секунд:** Запишите короткий 12-секундный образец обычной речи, чтобы модель запомнила ваш профиль голоса. Специальный текст читать не нужно — просто скажите что угодно.
* **3 режима ИИ-изоляции (одиночная и двойная нейросеть):**
  * **Soft (Мягкий):** Работает только на основной нейросети `VoxLock TSE-BSRNN` без `RNNoise` — сохраняет живой тембр голоса и снижает задержку.
  * **Balanced (Сбалансированный):** Использует основную модель `TSE-BSRNN` для чистого звучания и уверенного отсечения посторонней речи.
  * **Maximum (Максимальный):** Объединяет **две нейросети (`VoxLock TSE-BSRNN` + `RNNoise`)** для максимально жёсткого подавления сильного шума и громких разговоров вокруг.
* **Подавление звука из колонок и системных звуков ПК (Loopback AEC):** Встроенный `48 кГц` модуль эхоподавления `AcousticEchoCanceller` захватывает системный звук (через WASAPI Loopback на Windows и `<sink>.monitor` в PipeWire/PulseAudio на Linux) и глушит музыку, видео, игры и голоса собеседников из колонок во всех режимах.
* **4 профиля калибровки под тип микрофона:**
  * **Гарнитура / Петличка:** Отсекает взрывные задувания от дыхания у рта (105 Гц), возвращает грудной низ и сглаживает резкую середину.
  * **Конденсаторный:** Убирает низкий гул стола и комнатное эхо, а мягкий де-эссер сдерживает свистящие звуки («с», «ц», «ш»).
  * **Динамический:** Прибирает бубнеж вблизи капсюля (эффект близости) и раскрывает верхние частоты для чёткой дикции.
  * **Ноутбук / Веб-камера:** Срезает гул кулеров (120 Гц), убирает эффект «бочки» на расстоянии и усиливает тихую речь.
* **Студийная обработка и 10-секундный тест микрофона:** Выравнивание громкости (Auto Gain), эквализация тембра, понятные описания каждой настройки в интерфейсе и встроенная **10-секундная запись «Оригинал / С обработкой»** с обратным отсчётом.
* **Модулятор голоса в 1 клик (12 пресетов):** Готовые сбалансированные эффекты (*Радиоведущий*, *Высокий голос*, *Старый телефон*, *Призрак* и др.) без громоздких ползунков.
* **Автопроверка и докачка недостающих компонентов Linux из официальных источников:** На Linux как сам установщик пакета, так и умный лаунчер и встроенный в интерфейс **Мастер проверки компонентов** автоматически проверяют наличие всех нужных системных библиотек (`libpulse0`, `pactl`, `pipewire-pulse`, `libX11`, `libXi`, `fontconfig`), предупреждают, если в системе чего-то нет, и сами докачивают недостающие пакеты из официальных репозиториев вашего дистрибутива через стандартное графическое окно Polkit (`pkexec`) без терминала.
* **Автоматические онлайн-обновления с проверкой `SHA-256`:** При запуске программа проверяет новые релизы на GitHub, сверяет криптографическую сумму `SHA-256` (и подпись `Authenticode` на Windows), скачивает обновление с индикатором загрузки и обновляется с сохранением вашего голосового профиля и настроек.
* **Глобальные горячие клавиши и всплывающий индикатор (OSD):** В окне **«⚙ Настройки»** можно назначить комбинации клавиш на быстрое включение/выключение фильтра и переключение режимов (*Максимум*, *Сбалансированный*, *Мягкий*) с полупрозрачным уведомлением внизу экрана поверх окон.
* **Прямая интеграция с Voicemeeter Audio SDK (`⚙ Настройки`, Windows):** Пользователи **Voicemeeter** на Windows могут включить прямую обработку входной полосы `Strip #1–#5` внутри микшера без виртуального кабеля.
* **Опциональный автозапуск и поддержка 26 языков:** Тихий автозапуск в системный трей (по умолчанию выключен) и полный перевод интерфейса на **все 24 официальных языка ЕС + украинский + русский (26 языков)**.

### Требования

* **Windows:** Windows 10 / 11 (`x64`) — `.NET Desktop Runtime 9.0` проверяется и устанавливается автоматически установщиком `SoloVoice_AI_Setup.exe`.
* **Linux:** Любой `64-битный (x86_64)` дистрибутив Linux с **PipeWire** (`pipewire-pulse`) или **PulseAudio** (Ubuntu 20.04+, Debian 11+, Linux Mint 21+, Pop!_OS, Fedora 38+, openSUSE, Arch Linux, Manjaro, SteamOS). Среда `.NET` уже встроена внутрь пакетов (устанавливать её отдельно не нужно), а любые недостающие системные аудиобиблиотеки автоматически докачиваются из официальных репозиториев дистрибутива.

### Установка и быстрый старт

#### Windows (`SoloVoice_AI_Setup_v*.exe`)
1. Скачайте и запустите `SoloVoice_AI_Setup_v*.exe` со страницы **Releases**.
2. Откройте **SoloVoice AI** — при первом запуске программа автоматически скачает с официального сайта VB-Audio и настроит драйвер **VB-Cable**.
3. Выберите свой физический микрофон и его тип, запишите **12-секундный образец** вашего голоса и выберите режим изоляции (*Soft*, *Balanced* или *Maximum*).

#### Linux (`.deb` / `.rpm` / `.AppImage` — без командной строки)
1. Скачайте со страницы **Releases** установщик под ваш дистрибутив Linux:
   * **Ubuntu / Debian / Linux Mint / Pop!_OS / Zorin OS:** `SoloVoice_AI_v*_amd64.deb` — просто **дважды кликните** по `.deb`-файлу и нажмите **«Установить»** в **Магазине приложений (Ubuntu App Center / GNOME Software / KDE Discover / GDebi)**, точно так же, как устанавливаются Google Chrome или Steam. Все недостающие системные пакеты автоматически подтянутся из официальных серверов Ubuntu/Debian.
   * **Fedora / RHEL / Rocky / AlmaLinux / openSUSE:** `SoloVoice_AI_v*_x86_64.rpm` — **дважды кликните** по `.rpm`-файлу для установки через **Центр приложений (GNOME Software / KDE Discover)**.
   * **Arch Linux / Manjaro / SteamOS / любые другие дистрибутивы:** `SoloVoice_AI_v*_x86_64.AppImage` — разрешите запуск файла в свойствах и откройте двойным кликом (если в системе не окажется нужной аудиобиблиотеки, программа сама сообщит об этом в графическом окне и предложит автоматически докачать её из официального репозитория).
2. Запустите **SoloVoice AI** из меню приложений. Программа сама создаст системный виртуальный микрофон **`SoloVoice AI Microphone`**, автоматически переключит на него голосовые приложения (*Discord*, *Telegram*, *OBS*, браузеры, игры), а при выходе вернёт ваш физический микрофон обратно.

### Параметры звука Windows (Важно для пользователей Windows)

После установки **VB-Cable** на Windows в параметрах звука появятся три виртуальных устройства (`CABLE In 16ch` и `CABLE Input` в разделе **Вывод**, а также `CABLE Output` в разделе **Ввод**):

* **Не переключайте вывод звука на виртуальные кабели:** В разделе «Вывод» должны оставаться выбраны ваши обычные наушники или колонки.
* **Не отключайте и не удаляйте виртуальные устройства:** Программа использует `CABLE Input`, `CABLE In 16ch` и `CABLE Output` для внутренней маршрутизации.
* **Всё настраивается автоматически:** Менять что-либо вручную не нужно — и на Windows, и на Linux (через PipeWire/PulseAudio) программа сама переключает микрофон при запуске и возвращает обратно при выходе.

### Структура исходного кода в репозитории

Весь исходный код обеих платформ хранится в едином репозитории:

* **Корень репозитория (`/`, `SoloVoice.csproj`, `Audio/`, `Dsp/`, `Services/`, `Models/`, `Installer/`):** Исходный код Windows-версии (WPF / WASAPI / установщик `Setup.exe`), а также общий для обеих ОС `48 кГц` нейросетевой DSP-движок (`Dsp/`), модели ONNX (`Models/`), атомарное хранилище профилей и словари 26 языков (`Services/Loc*.cs`).
* **Папка [`Linux Source Code/`](Linux%20Source%20Code) (`SoloVoice.Linux.csproj`, `Audio/`, `Services/`, `Native/`, `Packaging/`):** Полный исходный код нативной Linux-версии на **Avalonia UI** и **PipeWire / PulseAudio**, включая модуль автопроверки и докачки системных пакетов (`LinuxDependencyChecker.cs`), глобальные хоткеи `XInput2` и сборщик пакетов `.deb` / `.rpm` / `.AppImage` (`Packaging/`).

### Лицензия и сторонние компоненты

SoloVoice AI построен исключительно на открытых компонентах со свободными лицензиями и официальном публичном SDK. Полные тексты лицензий и уведомления об авторских правах включены в файлы [`THIRD_PARTY_NOTICES.txt`](THIRD_PARTY_NOTICES.txt) и [`CREDITS.md`](CREDITS.md):

* **SoloVoice AI** — распространяется под лицензией **MIT License**.
* **VoxLock (`TSE-BSRNN` и дистиллированные `int8`-веса)** — Copyright (c) Arbaz Siddiqui ([arbazsiddiqui/voxlock](https://github.com/arbazsiddiqui/voxlock)) и YamiSukkehirho ([YamiSukkehirho/voxlock-distill](https://github.com/YamiSukkehirho/voxlock-distill)), лицензия **Apache License 2.0**.
* **REAL-TSE / WeSep и SpeechBrain ECAPA-TDNN** — Copyright (c) Ke Zhang / WeNet Community ([wenet-e2e/wesep](https://github.com/wenet-e2e/wesep)) и авторы SpeechBrain ([speechbrain/speechbrain](https://github.com/speechbrain/speechbrain)), лицензия **Apache License 2.0**.
* **Xiph.Org RNNoise** — Copyright (c) Jean-Marc Valin / Xiph.Org Foundation / Mozilla Corporation ([xiph/rnnoise](https://github.com/xiph/rnnoise)), лицензия **BSD 3-Clause License** (используется в режиме максимального подавления).
* **Microsoft ONNX Runtime** — Copyright (c) Microsoft Corporation ([microsoft/onnxruntime](https://github.com/microsoft/onnxruntime)), лицензия **MIT License**.
* **Avalonia UI и AppImage Type-2 Runtime (Linux-порт)** — Copyright (c) AvaloniaUI OÜ ([AvaloniaUI/Avalonia](https://github.com/AvaloniaUI/Avalonia)) и The AppImage Project ([AppImage/type2-runtime](https://github.com/AppImage/type2-runtime)), лицензия **MIT License**.
* **VB-Audio Voicemeeter Remote API (`Voicemeeter-SDK`) и VB-Cable (только Windows)** — Copyright (c) Vincent Burel / [VB-Audio Software](https://vb-audio.com/) ([vburel2018/Voicemeeter-SDK](https://github.com/vburel2018/Voicemeeter-SDK)). Подключаются динамически на Windows без распространения проприетарных бинарных файлов VB-Audio.

### Цифровая подпись кода
Бесплатная цифровая подпись кода предоставлена [SignPath.io](https://signpath.io/) с использованием сертификата [SignPath Foundation](https://signpath.org/).
