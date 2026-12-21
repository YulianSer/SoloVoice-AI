[![ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/yuliansersolovoice)

<img width="1200" height="950" alt="Screenshot 2026-12-21 141612" src="https://github.com/user-attachments/assets/ccf24aff-2953-45cc-b279-609439e0e00a" />
<img width="1200" height="950" alt="Screenshot 2026-12-21 141821" src="https://github.com/user-attachments/assets/8e3d5675-3b81-42bd-a680-1366b1a50fb8" />
<img width="1200" height="950" alt="Screenshot 2026-12-21 141717" src="https://github.com/user-attachments/assets/3bbd2031-076a-4c27-96c8-1eba002a000a" />
<img width="1200" height="950" alt="Screenshot 2026-12-21 141733" src="https://github.com/user-attachments/assets/dca6f871-bf53-473a-a198-a7f7535dd72b" />
<img width="245" height="145" alt="Screenshot 2026-12-21 141804" src="https://github.com/user-attachments/assets/04e4af5f-7cdb-481a-a6a0-3518ee9e7e79" />


🎥 [Video Demonstration — SoloVoice AI in Action (Before & After)]
(https://github.com/user-attachments/assets/a90e8793-2489-484a-9dbd-fae24c12fc71)

# SoloVoice AI


[English](#english) | [Русский](#русский)

---

<a name="english"></a>
## SoloVoice AI (EN)

**SoloVoice AI** is a lightweight, real-time target speaker extraction and microphone processing tool for Windows, built for dormitories, shared rooms, and noisy environments. Unlike standard noise suppressors that only filter out static background noise, SoloVoice AI locks onto **your specific voice** from a 12-second sample and mutes other people talking nearby, along with ambient room noise.

Built for daily calls, streaming, and gaming, it runs locally on CPU at **~2% usage** with **~40–50 ms latency** and zero manual audio routing.

### Key Features

* **12-Second Voice Enrollment:** Record a quick 12-second sample speaking normally to calibrate the model to your voice profile. No scripted text required—just say anything.
* **3 AI Isolation Modes (Smart Single & Dual-AI Pipeline):**
  * **Soft (Gentle):** Runs purely on the primary `VoxLock TSE-BSRNN` model without `RNNoise`, preserving natural vocal warmth with lower latency.
  * **Balanced:** Uses the primary `TSE-BSRNN` model for clean vocal timbre and strong background speech rejection without over-processing.
  * **Maximum:** Combines **two neural networks (`VoxLock TSE-BSRNN` + `RNNoise`)** for aggressive isolation that cuts out heavy noise and loud background conversations completely.
* **4 Acoustic Microphone Calibration Profiles:**
  * **Headset / Lavalier:** Cuts close-mic breath plosives (105 Hz), restores warm chest body, and smooths harsh midrange peaks.
  * **Condenser:** Cleans low desk rumble and room boxiness while gently taming bright sibilance (`s`, `sh`).
  * **Dynamic:** Controls close-talk proximity mud and opens up upper frequencies for crisp articulation.
  * **Laptop / Webcam:** Cuts chassis fan hum (120 Hz), removes hollow room resonance, and boosts distant speech clarity.
* **Built-In Studio DSP & 10-Second A/B Mic Test:** Includes Auto Gain volume leveling, Voice & Tone EQ / De-Esser, clear in-app explanations for every setting, and a **10-second Original vs. Processed test recorder** with live countdown so you can hear exact changes before joining a call.
* **One-Click Voice Changer (12 Presets):** Instant pre-tuned voice effects (including *Radio Broadcaster*, *High Voice*, *Vintage Phone*, *Haunting Ghost*, and more) with no complicated sliders.
* **Automatic Online Updates & Smart Installer:**
  * Checks GitHub Releases on launch, downloads new versions automatically with live progress, silently updates binaries in-place, and restarts without losing your voice profile or settings (with a *Later* option).
  * Automatically checks for **.NET Desktop Runtime 9.0 (x64)** and downloads/configures the **VB-Cable** virtual audio driver on first launch.
  * Running `SoloVoice_AI_Setup.exe` manually over an existing installation also triggers **Update Mode** without wiping your data.
* **Global Hotkeys & Bottom HUD Overlay:** Bind custom background shortcuts in **⚙ Settings** to toggle Voice Isolation ON/OFF or jump straight to *Maximum*, *Balanced*, or *Gentle* mode, complete with a non-intrusive, click-through translucent OSD pill at the bottom of the screen.
* **Direct Voicemeeter Audio SDK Integration (`⚙ Settings`):** Users of **Voicemeeter** (*Standard*, *Banana*, or *Potato*) can enable direct in-mixer DSP via the official **Voicemeeter Remote Audio Callback API** on Hardware Input `Strip #1–#5` with automatic `Patch.insert` routing—no virtual audio cable needed.
* **Optional Windows Autostart (Off by Default):** Optional **Start with Windows** toggle available during setup and inside **⚙ Settings** (disabled by default on fresh installs and updates; launches quietly into the system tray when turned on).
* **26-Language Support & In-App Settings (`⚙ Settings`):** Full localization across **all 24 official European Union languages + Ukrainian + Russian (26 languages total)** in the installer, app, and uninstaller—choose your language during setup or switch anytime instantly inside **⚙ Settings** (which also includes an **Auto-Update on Launch** toggle and manual update checker).
* **Smart Windows Mic Auto-Switching & Tray Controls:** Automatically sets `CABLE Output` as your default Windows recording device on launch and restores your physical mic on exit. Runs quietly in the system tray with a dark UI.

### Requirements

* **OS:** Windows 10 / 11 (x64)
* **Runtime:** .NET Desktop Runtime 9.0 (x64) (installed automatically by the setup)

### Installation & Quick Start

1. Download and run `SoloVoice_AI_Setup.exe` from the **Releases** page.
2. Launch **SoloVoice AI**—on first run, the app will automatically download and set up the **VB-Cable** driver from the official VB-Audio website.
3. Select your physical microphone and choose your **Microphone Type** profile (*Headset*, *Condenser*, *Dynamic*, or *Laptop/Webcam*).
4. Record a **12-second sample** of your voice and pick an isolation mode (*Soft*, *Balanced*, or *Maximum*).
5. Use the built-in **10-second mic test** to preview your processed voice, then minimize to the system tray.

### Windows Sound Settings (Important)

Once **VB-Cable** is installed, three virtual devices appear in Windows Sound settings (`CABLE In 16ch` and `CABLE Input` under **Output**, and `CABLE Output` under **Input**):

* **Do NOT switch your Windows Output to VB-Cable:** Keep your Windows playback/output device set to your actual headphones or speakers.
* **Do NOT disable or remove the virtual devices:** SoloVoice AI relies on `CABLE Input`, `CABLE In 16ch`, and `CABLE Output` internally to route and filter your voice.
* **Everything is automatic:** You do not need to change anything manually in Windows Sound settings—SoloVoice AI switches your default mic on launch and restores it on exit.

### License & Third-Party Components

SoloVoice AI is built exclusively on permissive open-source software and documented public audio SDKs. Complete license texts and copyright notices are distributed in [`THIRD_PARTY_NOTICES.txt`](THIRD_PARTY_NOTICES.txt) and [`CREDITS.md`](CREDITS.md):

* **SoloVoice AI** — released under the **MIT License**.
* **VoxLock (`TSE-BSRNN` & Distilled `int8` Streaming Weights)** — Copyright (c) Arbaz Siddiqui ([arbazsiddiqui/voxlock](https://github.com/arbazsiddiqui/voxlock)) and YamiSukkehirho ([YamiSukkehirho/voxlock-distill](https://github.com/YamiSukkehirho/voxlock-distill)), licensed under the **Apache License 2.0**.
* **REAL-TSE / WeSep & SpeechBrain ECAPA-TDNN** — Copyright (c) Ke Zhang / WeNet Community ([wenet-e2e/wesep](https://github.com/wenet-e2e/wesep)) and SpeechBrain Authors ([speechbrain/speechbrain](https://github.com/speechbrain/speechbrain)), licensed under the **Apache License 2.0**.
* **Xiph.Org RNNoise** — Copyright (c) Jean-Marc Valin / Xiph.Org Foundation / Mozilla Corporation ([xiph/rnnoise](https://github.com/xiph/rnnoise)), licensed under the **BSD 3-Clause License** (used in *Maximum* isolation mode).
* **Microsoft ONNX Runtime** — Copyright (c) Microsoft Corporation ([microsoft/onnxruntime](https://github.com/microsoft/onnxruntime)), licensed under the **MIT License** (used for local `int8` neural inference).
* **VB-Audio Voicemeeter Remote API (`Voicemeeter-SDK`) & VB-Cable** — Copyright (c) Vincent Burel / [VB-Audio Software](https://vb-audio.com/) ([vburel2018/Voicemeeter-SDK](https://github.com/vburel2018/Voicemeeter-SDK)). SoloVoice AI connects dynamically to an existing local Voicemeeter installation (`VoicemeeterRemote64.dll`) via the official C Audio Callback API (and downloads VB-Cable directly from the official VB-Audio website when needed) without redistributing proprietary VB-Audio binaries.

### Code Signing
Free code signing provided by [SignPath.io](https://signpath.io/), using a certificate by [SignPath Foundation](https://signpath.org/).

---

<a name="русский"></a>
## SoloVoice AI (RU)

**SoloVoice AI** — это лёгкое приложение для выделения целевого голоса и обработки микрофона в реальном времени для Windows, созданное для общежитий, общих комнат и шумных помещений. В отличие от обычных шумодавов, которые убирают только монотонный фоновый шум, SoloVoice AI привязывается к **вашему голосу** по 12-секундному образцу и отсекает разговоры других людей рядом.

Приложение рассчитано на повседневные звонки, стримы и игры: оно работает локально на CPU с нагрузкой **~2%**, задержкой **~40–50 мс** и без ручной настройки звука.

### Основные возможности

* **Калибровка голоса за 12 секунд:** Запишите короткий 12-секундный образец обычной речи, чтобы модель запомнила ваш профиль голоса. Специальный текст читать не нужно — просто скажите что угодно.
* **3 режима ИИ-изоляции (одиночная и двойная нейросеть):**
  * **Soft (Мягкий):** Работает только на основной нейросети `VoxLock TSE-BSRNN` без `RNNoise` — сохраняет живой тембр голоса и снижает задержку.
  * **Balanced (Сбалансированный):** Использует основную модель `TSE-BSRNN` для чистого звучания и уверенного отсечения посторонней речи.
  * **Maximum (Максимальный):** Объединяет **две нейросети (`VoxLock TSE-BSRNN` + `RNNoise`)** для максимально жёсткого подавления сильного шума и громких разговоров вокруг.
* **4 профиля калибровки под тип микрофона:**
  * **Гарнитура / Петличка:** Отсекает взрывные задувания от дыхания у рта (105 Гц), возвращает грудной низ и сглаживает резкую середину.
  * **Конденсаторный:** Убирает низкий гул стола и комнатное эхо, а мягкий де-эссер сдерживает свистящие звуки («с», «ц», «ш»).
  * **Динамический:** Прибирает бубнеж вблизи капсюля (эффект близости) и раскрывает верхние частоты для чёткой дикции.
  * **Ноутбук / Веб-камера:** Срезает гул кулеров (120 Гц), убирает эффект «бочки» на расстоянии и усиливает тихую речь.
* **Студийная обработка и 10-секундный тест микрофона:** Выравнивание громкости (Auto Gain), эквализация тембра, понятные описания каждой настройки в интерфейсе и встроенная **10-секундная запись «Оригинал / С обработкой»** с обратным отсчётом.
* **Модулятор голоса в 1 клик (12 пресетов):** Готовые сбалансированные эффекты (*Радиоведущий*, *Высокий голос*, *Старый телефон*, *Призрак* и др.) без громоздких ползунков.
* **Автоматические онлайн-обновления и умный установщик:**
  * При запуске программа сама проверяет выход новых релизов на GitHub, скачивает свежий `SoloVoice_AI_Setup.exe` с индикатором загрузки, тихо обновляет файлы на месте и перезапускается с сохранением вашего голосового профиля и настроек (есть кнопка «Позже»).
  * Установщик сам проверяет наличие **.NET Desktop Runtime 9.0 (x64)**, а при первом запуске программа автоматически скачивает и настраивает драйвер **VB-Cable**.
  * Ручной запуск `SoloVoice_AI_Setup.exe` поверх установленной программы также включает **режим обновления** без потери данных.
* **Глобальные горячие клавиши и всплывающий индикатор (OSD):** В окне **«⚙ Настройки»** можно назначить комбинации клавиш на быстрое включение/выключение фильтра и прямое переключение режимов (*Максимум*, *Сбалансированный*, *Мягкий*) с полупрозрачным уведомлением внизу экрана поверх окон без потери фокуса.
* **Прямая интеграция с Voicemeeter Audio SDK (`⚙ Настройки`):** Пользователи **Voicemeeter** (*Standard*, *Banana*, *Potato*) могут включить прямую обработку входной полосы `Strip #1–#5` внутри самого микшера через официальный **Voicemeeter Remote Audio Callback API** без виртуального кабеля VB-Cable.
* **Опциональный автозапуск с Windows (по умолчанию выключен):** При установке программы или в окне **«⚙ Настройки»** можно включить автоматический запуск вместе с Windows (по умолчанию выключен как при новой установке, так и после обновлений; при включении тихо стартует в системный трей).
* **Поддержка 26 языков (все языки ЕС + украинский + русский) и окно настроек (`⚙ Настройки`):** Полный перевод установщика, приложения и деинсталлятора на **все 24 официальных языка Европейского союза, а также украинский и русский (всего 26 языков)** — с выбором языка при установке и мгновенной сменой в любой момент через кнопку **«⚙ Настройки»** (где также находятся переключатель автообновления при запуске и ручная проверка обновлений).
* **Умное автопереключение микрофона в Windows и управление из трея:** При запуске автоматически делает `CABLE Output` микрофоном по умолчанию, а при выходе возвращает ваш физический микрофон обратно.

### Требования

* **ОС:** Windows 10 / 11 (x64)
* **Компоненты:** .NET Desktop Runtime 9.0 (x64) (устанавливается автоматически через установщик)

### Установка и быстрый старт

1. Скачайте и запустите `SoloVoice_AI_Setup.exe` со страницы **Releases**.
2. Откройте **SoloVoice AI** — при первом запуске программа автоматически скачает с официального сайта VB-Audio и настроит виртуальный аудиодрайвер **VB-Cable**.
3. Выберите свой физический микрофон и его тип (*Гарнитура/Петличка*, *Конденсаторный*, *Динамический* или *Ноутбук/Веб-камера*).
4. Запишите **12-секундный образец** вашего голоса и выберите режим изоляции (*Soft*, *Balanced* или *Maximum*).
5. Проверьте звучание через встроенный **10-секундный тест микрофона** и сверните приложение в трей.

### Параметры звука Windows (Важно)

После установки **VB-Cable** в параметрах звука Windows появятся три виртуальных устройства (`CABLE In 16ch` и `CABLE Input` в разделе **Вывод**, а также `CABLE Output` в разделе **Ввод**):

* **Не переключайте вывод звука на виртуальные кабели:** В разделе «Вывод» должны оставаться выбраны ваши обычные наушники или колонки.
* **Не отключайте и не удаляйте виртуальные устройства:** Нельзя удалять, отключать или запрещать доступ к `CABLE Input`, `CABLE In 16ch` и `CABLE Output` в настройках Windows — программа использует их для внутренней маршрутизации.
* **Всё настраивается автоматически:** Вручную менять что-либо в параметрах звука Windows не нужно — приложение само переключает микрофон при запуске и возвращает обратно при выходе.

### Лицензия и сторонние компоненты

SoloVoice AI построен исключительно на открытых компонентах со свободными лицензиями и официальном публичном SDK. Полные тексты лицензий и уведомления об авторских правах включены в файлы [`THIRD_PARTY_NOTICES.txt`](THIRD_PARTY_NOTICES.txt) и [`CREDITS.md`](CREDITS.md):

* **SoloVoice AI** — распространяется под лицензией **MIT License**.
* **VoxLock (`TSE-BSRNN` и дистиллированные `int8`-веса)** — Copyright (c) Arbaz Siddiqui ([arbazsiddiqui/voxlock](https://github.com/arbazsiddiqui/voxlock)) и YamiSukkehirho ([YamiSukkehirho/voxlock-distill](https://github.com/YamiSukkehirho/voxlock-distill)), лицензия **Apache License 2.0**.
* **REAL-TSE / WeSep и SpeechBrain ECAPA-TDNN** — Copyright (c) Ke Zhang / WeNet Community ([wenet-e2e/wesep](https://github.com/wenet-e2e/wesep)) и авторы SpeechBrain ([speechbrain/speechbrain](https://github.com/speechbrain/speechbrain)), лицензия **Apache License 2.0**.
* **Xiph.Org RNNoise** — Copyright (c) Jean-Marc Valin / Xiph.Org Foundation / Mozilla Corporation ([xiph/rnnoise](https://github.com/xiph/rnnoise)), лицензия **BSD 3-Clause License** (используется в режиме максимального подавления).
* **Microsoft ONNX Runtime** — Copyright (c) Microsoft Corporation ([microsoft/onnxruntime](https://github.com/microsoft/onnxruntime)), лицензия **MIT License** (используется для локального `int8`-инференса нейросети).
* **VB-Audio Voicemeeter Remote API (`Voicemeeter-SDK`) и VB-Cable** — Copyright (c) Vincent Burel / [VB-Audio Software](https://vb-audio.com/) ([vburel2018/Voicemeeter-SDK](https://github.com/vburel2018/Voicemeeter-SDK)). SoloVoice AI динамически подключается к локально установленному клиенту Voicemeeter (`VoicemeeterRemote64.dll`) через официальный C Audio Callback API (а драйвер VB-Cable при необходимости скачивает напрямую с официального сайта VB-Audio), не распространяя проприетарные бинарные файлы VB-Audio в своём составе.

### Цифровая подпись кода
Бесплатная цифровая подпись кода предоставлена [SignPath.io](https://signpath.io/) с использованием сертификата [SignPath Foundation](https://signpath.org/).
