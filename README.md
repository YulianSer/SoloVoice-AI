# SoloVoice AI

**Real-Time Neural Target-Speaker Voice Isolation & Studio Voice Processing for Windows**  
*Нейросетевое выделение целевого голоса и шумоподавление в реальном времени для Windows*

---

## English

**SoloVoice AI** is a lightweight native Windows desktop application that isolates **your specific voice** from background conversations, loud room voices, and ambient noise in real time (~1.8% CPU usage, ~16 ms algorithmic latency).

### Key Features
- **Target-Speaker Extraction (`VoxLock TSE-BSRNN` + `ECAPA-TDNN` via ONNX Runtime):** Record a single 12-second sample of your voice once. The streaming neural model separates your vocal signature from both background speech and room noise continuously without choppy noise gates.
- **Broadcast Auto-Gain & Tone Polish:** Smoothly balances quiet and loud speech to a consistent studio level with a built-in soft de-esser.
- **Built-in Real-Time Voice Changer:** Includes 8 real-time voice effects (*Deep Baritone, Dark Sub-Bass, Walkie-Talkie, Robot, Helium, Megaphone, Cavern Echo, Sci-Fi*) plus manual pitch/EQ sliders.
- **Zero-Hassle Virtual Audio Routing:** Automatically installs **VB-Audio Virtual Cable** on first launch, switches Windows microphone input while running, and restores your physical microphone automatically when closed.
- **Bilingual UI & Installer:** Full **English** and **Russian** interface support.

### Requirements
- Windows 10 / 11 (64-bit)
- [.NET 9.0 Desktop Runtime (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/9.0) *(automatically detected and installed by `SoloVoice_AI_Setup.exe` if missing)*

### Building from Source
```powershell
dotnet build SoloVoice.csproj -c Release
# Or build the standalone single-file installer:
powershell -ExecutionPolicy Bypass -File .\Installer\build_installer.ps1
```

---

## Русский

**SoloVoice AI** — лёгкое нативное приложение для Windows, которое в реальном времени выделяет **именно ваш голос**, отсекая постороннюю речь в помещении и фоновые шумы (~1.8% нагрузки ЦП, задержка ~16 мс).

### Основные возможности
- **Целевое выделение голоса (`VoxLock TSE-BSRNN` + `ECAPA-TDNN` на базе ONNX Runtime):** Достаточно один раз записать 12-секундный образец своего голоса — потоковая нейросеть непрерывно отделяет ваш тембр от чужих разговоров и бытового шума без рваных пороговых гейтов.
- **Плавное выравнивание громкости (`Auto Gain`):** Автоматически выравнивает тихую и громкую речь до комфортного студийного уровня.
- **Встроенный модулятор голоса (`Voice Changer`):** 8 готовых эффектов в реальном времени и ручная настройка тона, баса и реверберации.
- **Автоматика виртуального микрофона:** При первом запуске программа сама устанавливает драйвер **VB-Audio Virtual Cable**, автоматически переключает микрофон Windows при открытии и возвращает основной физический микрофон при выходе.
- **Два языка (`RU` / `EN`):** Полная поддержка русского и английского языков в установщике и самом приложении.

### Системные требования
- Windows 10 / 11 (64-bit)
- [.NET 9.0 Desktop Runtime (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/9.0) *(установщик `SoloVoice_AI_Setup.exe` сам проверит его наличие и установит при необходимости)*
