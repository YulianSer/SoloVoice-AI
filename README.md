# SoloVoice AI

**Real-Time Neural Target-Speaker Voice Isolation & Studio Voice Processing for Windows**  
*Нейросетевое выделение целевого голоса и шумоподавление в реальном времени для Windows*

---

## English

**SoloVoice AI** is a lightweight native Windows desktop application that isolates **your specific voice** from background conversations, loud room voices, and ambient noise in real time (~2% CPU usage).

### Key Features
- **Target-Speaker Extraction (`VoxLock TSE-BSRNN` + `ECAPA-TDNN` via ONNX Runtime):** Record a single 12-second sample of your voice once. **Balanced** and **Gentle** modes run pure single-AI isolation for organic vocal warmth, while **Maximum** mode activates a dual-AI stage (`TSE-BSRNN` + `RNNoise`) for extreme noise crushing.
- **4 Microphone Calibration Profiles:** Tailored acoustic EQ, high-pass filtering, and soft de-essing for **Headset**, **Condenser**, **Dynamic**, and **Laptop / Webcam** microphones.
- **Broadcast Auto-Gain & 10-Second A/B Mic Test:** Smoothly balances quiet and loud speech without boosting silence, with a built-in 10-second Original vs. Processed recorder.
- **Built-in One-Click Voice Changer:** 12 pre-tuned real-time voice effects (*Deep Baritone, Radio Broadcaster, Dark Overlord, Chipmunk, High Voice, Cyborg Robot, Tactical Radio, Vintage Phone, Megaphone, Cave Giant, Alien UFO, Haunting Ghost*).
- **Automatic GitHub Updates & Smart In-Place Setup:** Automatically checks GitHub Releases on launch, downloads new versions in the background, and updates in-place with zero data loss (`SoloVoice_AI_Setup.exe` also supports manual GUI Update Mode). Automatically installs **VB-Audio Virtual Cable** on first launch and switches/restores Windows microphone input cleanly.
- **Bilingual Dark UI (`EN` / `RU`):** Full English and Russian support across installer, app, and system tray.

### Requirements
- Windows 10 / 11 (64-bit)
- [.NET 9.0 Desktop Runtime (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/9.0) *(automatically detected and installed by `SoloVoice_AI_Setup.exe` if missing)*

### Building from Source
```powershell
dotnet build SoloVoice.csproj -c Release
# Or build the standalone single-file installer/updater:
powershell -ExecutionPolicy Bypass -File .\Installer\build_installer.ps1
```

---

## Русский

**SoloVoice AI** — лёгкое нативное приложение для Windows, которое в реальном времени выделяет **именно ваш голос**, отсекая постороннюю речь в помещении и фоновые шумы (~2% нагрузки ЦП).

### Основные возможности
- **Целевое выделение голоса (`VoxLock TSE-BSRNN` + опциональный `RNNoise` в режиме «Максимум»):** Достаточно один раз записать 12-секундный образец своего голоса. Режимы **«Сбалансированный»** и **«Мягкий»** используют только основную нейросеть без искажения тембра, а режим **«Максимум»** дополнительно подключает второй ИИ (`RNNoise`) для максимального подавления тяжёлого шума.
- **4 профиля калибровки под тип микрофона:** Акустическая настройка частот и де-эссера под **Гарнитуру**, **Конденсаторный**, **Динамический** микрофон и **Ноутбук / Веб-камеру**.
- **Выравнивание громкости (`Auto Gain`) и 10-секундный тест:** Плавное выравнивание тихой и громкой речи и встроенная запись теста на 10 секунд («Оригинал» / «С обработкой»).
- **Встроенный модулятор голоса в 1 клик:** 12 сбалансированных готовых эффектов без лишней возни с ручными ползунками.
- **Автообновление с GitHub и умный установщик:** При запуске программа сама проверяет выход новых релизов на GitHub, автоматически скачивает свежую версию и тихо обновляется за пару секунд с сохранением профиля и настроек (а при ручном запуске `SoloVoice_AI_Setup.exe` работает режим графического обновления поверх текущей версии).
- **Два языка (`RU` / `EN`) и полная тёмная тема.**

### Системные требования
- Windows 10 / 11 (64-bit)
- [.NET 9.0 Desktop Runtime (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/9.0) *(установщик `SoloVoice_AI_Setup.exe` сам проверит его наличие и установит при необходимости)*
