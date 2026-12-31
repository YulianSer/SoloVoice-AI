## What's New in v1.0.19 (EN)

### Important Note for Linux `v1.0.18` Users
* **Manual Update from Original `v1.0.18` on Linux:** If you already installed the original Linux `v1.0.18` build, automatic update installation to `v1.0.19` will not complete automatically (the update downloads properly, but the administrator password prompt closes immediately due to the bug fixed in this release), so please install `v1.0.19` manually once. Starting from `v1.0.19`, automatic updates to all future versions work properly. Alternatively, if you want automatic updates to work right from `v1.0.18` -> `v1.0.19`, simply reinstall `v1.0.18` from the updated Linux package files now uploaded to the `v1.0.18` GitHub Release.

### Fixed
* **Ubuntu 26+ & Future-Proof `.deb` Package Dependency Fix (`SoloVoice.LinuxPackager` & `solovoice-ai-launcher.sh`):** Removed the version-capped `libicu76` hard constraint from `DEBIAN/control` `Depends:` in favor of `Recommends: libssl3t64 | libssl3 | libssl1.1, libicu85 .. libicu66` plus dynamic `libicu*` repository resolution and `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT` fallback in `/usr/bin/solovoice-ai`. Fixes `sudo apt install ./SoloVoice_AI_v1.0.19_amd64.deb` and 1-click Software Center installation on Ubuntu 26+ (`libicu78+`) and prevents future `libicu` ABI bumps from ever blocking `.deb` installation.
* **Linux Auto-Update Password Prompt & Seamless Relaunch Fix (`LinuxAutoUpdater`):** Fixed an issue on Ubuntu and other Linux distributions where the Polkit (`pkexec`) administrator password dialog flashed briefly and disappeared without installing the update. Previously, SoloVoice AI exited immediately after spawning `pkexec`, triggering Polkit's `PR_SET_PDEATHSIG` dead-parent protection and terminating the authentication dialog. SoloVoice AI now remains alive while awaiting `pkexec` (so the system password dialog stays open calmly until authentication and `.deb` / `.rpm` installation complete, or keeps the app running with a 1-click retry button if cancelled), atomically updates `.AppImage` files via `rename` without `ETXTBSY`, and cleanly releases the single-instance IPC socket before relaunching the updated version directly in the user's graphical Wayland/X11 and PipeWire/PulseAudio session.

---

## Что нового в v1.0.19 (RU)

### Важное примечание для пользователей Linux `v1.0.18`
* **Обновление с установленной `v1.0.18` на Linux:** Если у вас уже установлена изначальная Linux-сборка `v1.0.18`, обновиться до `v1.0.19` необходимо вручную: в старой сборке `v1.0.18` пакет обновления скачивается, но автоматическая установка не завершается из-за проблемы с закрытием окна ввода пароля. Начиная с `v1.0.19`, автоматическое обновление на все будущие версии работает полностью корректно. Если же вы хотите, чтобы автообновление работало уже с `v1.0.18` на `v1.0.19`, просто переустановите `v1.0.18` — файлы Linux-установщиков в релизе `v1.0.18` на GitHub уже обновлены.

### Исправлено
* **Исправлена установка `.deb`-пакета на Ubuntu 26+ и будущих версиях дистрибутивов (`SoloVoice.LinuxPackager` и `solovoice-ai-launcher.sh`):** Из жёсткой строки `Depends:` в `DEBIAN/control` убрана привязка к потолку версии `libicu76` (перенесена в `Recommends: libssl3t64 | libssl3 | libssl1.1, libicu85 .. libicu66` с автоматическим подбором актуального пакета `libicu*` в стартовом скрипте `/usr/bin/solovoice-ai` и резервным `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT`). Теперь установка через `sudo apt install ./SoloVoice_AI_v1.0.19_amd64.deb` и двойным кликом через Магазин приложений работает сразу на Ubuntu 26+ (`libicu78+`) и не будет ломаться при выходе новых версий `libicu` в будущих релизах Ubuntu и Debian.
* **Исправлено окно ввода пароля и перезапуск при автообновлении на Linux Ubuntu / Debian / Fedora (`LinuxAutoUpdater`):** Устранена ошибка, из-за которой после скачивания обновления на Ubuntu системное окно ввода пароля администратора (`pkexec` / Polkit) появлялось на долю секунды и сразу исчезало, а приложение закрывалось без обновления. Ранее процесс SoloVoice AI завершался сразу после вызова `pkexec`, из-за чего защита Polkit (`PR_SET_PDEATHSIG` при завершении родительского процесса) мгновенно закрывала диалог ввода пароля. Теперь приложение дожидается ввода пароля и завершения установки `.deb` / `.rpm` пакета (а при отмене ввода пароля не закрывается и оставляет кнопку повторной установки в верхней панели без повторного скачивания), обновляет `.AppImage` атомарно без блокировки `Text file busy` и корректно освобождает IPC-сокет перед автоматическим запуском обновлённой версии прямо в текущей пользовательской сессии Wayland/X11 и PipeWire/PulseAudio.

---

## What's New in v1.0.18 (EN)

### Fixed & Unified
* **Linux Bottom HUD Overlay Fix on Wayland, GNOME Mutter, KDE & OpenGL Desktops (`OsdOverlayWindow`):** Rebuilt the Linux bottom OSD notification as a dedicated single-surface 32-bit ARGB X11 `override_redirect` HUD (`XCreateWindow` + CPU vector `RenderTargetBitmap` + `XPutImage` + empty `XShape` `ShapeInput` click-through region + `XRandR` primary monitor positioning, with 24-bit rounded `ShapeBounding` fallback for non-composited X11). Fixes complete invisibility caused by nested OpenGL subwindow `ConfigureNotify` suppression under GNOME Mutter / XWayland and eliminates window-manager focus-stealing suppression when SoloVoice AI is minimized to the system tray.
* **GNOME / Ubuntu Wayland Global Hotkey Command Registration Fix (`LinuxGlobalHotkeyManager`):** Fixed a `g_variant_parse` command-quoting error when registering custom shortcuts via `gsettings` (`org.gnome.settings-daemon.plugins.media-keys.custom-keybinding`), ensuring global hotkeys reliably trigger mode switching and the bottom OSD popup on GNOME Wayland even when the app is hidden in the system tray or when an AppImage path contains spaces.
* **Windows 10 Exit Button Missing-Glyph Fix (`⏻`) & 1:1 Cross-Platform Vector Icon Unification:** Replaced all OS-font-dependent Unicode symbols and emoji glyphs (`⏻`, `⚙`, `▾`, `—`, `□`, `✕`, `🎙`, `⚡`, `🧠`, `🎭`, `↻`, `🎧`, `🔴`, `▶`, `↺`, `🌐`, `⌨`, `🎛`, `⬇`, `📋`, and all 12 Voice Changer icons) with crisp `#FFFFFF` monochrome vector `<Path>` geometry and unified button/dropdown templates 1:1 across Windows 10, Windows 11, and Linux across all 26 languages—eliminating the missing-glyph box (`□`) on the top-right Exit button in Windows 10 while keeping all Windows audio, DSP, hotkey, and OSD logic untouched.

---

## Что нового в v1.0.18 (RU)

### Исправлено и приведено к единому стилю
* **Исправлен нижний HUD-оверлей на Linux (Wayland, GNOME Mutter, KDE и OpenGL-окружения, `OsdOverlayWindow`):** Нижнее всплывающее уведомление на Linux полностью переписано на прямое однослойное 32-битное ARGB-окно X11 с `override_redirect` (`XCreateWindow` + векторный рендер `RenderTargetBitmap` на CPU + `XPutImage` + сквозная для кликов маска `XShape` `ShapeInput` + позиционирование по `XRandR`, а также скруглённая маска `ShapeBounding` для X11 без композитора). Полностью устранена проблема, из-за которой вложенное OpenGL-подокно не получало `ConfigureNotify` в GNOME Mutter / XWayland и оставалось прозрачным, а также гарантирован показ плашки поверх любых окон, когда приложение свёрнуто в системный трей.
* **Исправлена регистрация глобальных горячих клавиш в GNOME / Ubuntu Wayland (`LinuxGlobalHotkeyManager`):** Устранена ошибка экранирования `g_variant_parse` при записи команды в `gsettings` (`org.gnome.settings-daemon.plugins.media-keys.custom-keybinding`), благодаря чему глобальные комбинации клавиш стабильно переключают режимы и вызывают нижний оверлей в GNOME Wayland даже при свёрнутом в трей окне и при наличии пробелов в пути к `.AppImage`.
* **Исправлен квадратик (`□`) вместо значка выхода на Windows 10 и приведён к единому виду дизайн всех кнопок и пиктограмм (Windows 10/11 и Linux):** Все зависящие от системных шрифтов символы Unicode и эмодзи (`⏻`, `⚙`, `▾`, `—`, `□`, `✕`, `🎙`, `⚡`, `🧠`, `🎭`, `↻`, `🎧`, `🔴`, `▶`, `↺`, `🌐`, `⌨`, `🎛`, `⬇`, `📋` и все 12 значков модулятора голоса) заменены на идентичную чёткую белую (`#FFFFFF`) векторную графику `<Path>`, а стили кнопок и выпадающих списков полностью выровнены 1-в-1 между Windows 10, Windows 11 и Linux на всех 26 языках без малейшего вмешательства в звуковой движок, горячие клавиши и оверлей Windows.

---

## What's New in v1.0.17 (EN)

### Added — Full Native Linux Port (`.deb`, `.rpm`, `.AppImage`)
* **Native Linux Application (`Avalonia UI` + `PipeWire / PulseAudio`, `Linux Source Code/`):** Full native Linux port sharing 100% of SoloVoice AI's `48 kHz` neural DSP pipeline (`VoxLock TSE-BSRNN` + `RNNoise` + `AcousticEchoCanceller` + `StudioVoiceLeveler` + 12 Voice Changer presets + 10-second A/B Mic Test + 26 languages) using strictly permissive open-source libraries (**MIT / Apache 2.0 / BSD 3-Clause**).
* **Zero-Driver Native Virtual Microphone (`SoloVoice AI Microphone`):** Automatically creates and manages a genuine Linux input source (`module-null-sink` + `module-remap-source` `Audio/Source`, not a raw `.monitor`) on **PipeWire** and **PulseAudio**, recognized natively as a real microphone in *Discord*, *Telegram*, *Chrome / Firefox (WebRTC)*, *OBS Studio*, and *Steam / CS2*—with automatic per-app `source-output` routing, speaker `.monitor` loopback capture for real-time speaker echo cancellation, and automatic restoration of your physical microphone on exit or uninstall.
* **1-Click Graphical Software Center Installers (`.deb`, `.rpm`, `.AppImage`) without Terminal:**
  * `SoloVoice_AI_v1.0.17_amd64.deb` — double-click installation in **Ubuntu App Center**, **GNOME Software**, **KDE Discover**, or **GDebi** on Ubuntu, Debian, Linux Mint, Pop!_OS, and Zorin OS (complete with AppStream metadata, desktop entry, and icons).
  * `SoloVoice_AI_v1.0.17_x86_64.rpm` — double-click installation in **Fedora**, **RHEL / Rocky / AlmaLinux**, and **openSUSE** Software Centers.
  * `SoloVoice_AI_v1.0.17_x86_64.AppImage` — self-contained single-file universal package for **Arch Linux**, **Manjaro**, **EndeavourOS**, **SteamOS**, and any `x86_64` Linux distro.
* **Automatic Missing-Component Detection & Official-Repository Auto-Installer:** Both package metadata (`Depends` / `Requires`), the smart `/usr/bin/solovoice-ai` pre-flight launcher, and the built-in **Linux Component Checker** inside the app automatically detect any missing system libraries or audio tools (`libpulse0`, `pactl`, `pipewire-pulse`, `libX11`, `libXi`, `fontconfig`), notify the user clearly, and download/install them from the distribution's official repositories (`apt`, `dnf`, `pacman`, `zypper`, `apk`) via graphical Polkit (`pkexec`) without requiring terminal commands.
* **Linux System Tray, XInput2 Global Hotkeys, Translucent Bottom OSD & Verified Auto-Updates:** Includes native Freedesktop system tray controls, pass-through X11 `XInput2` global hotkeys, translucent bottom HUD notifications, `~/.config/autostart` support, and `SHA-256`-verified GitHub auto-updates for `.deb`, `.rpm`, and `.AppImage`.

---

## Что нового в v1.0.17 (RU)

### Добавлено — Полное нативное портирование под Linux (`.deb`, `.rpm`, `.AppImage`)
* **Нативная версия для Linux (`Avalonia UI` + `PipeWire / PulseAudio`, папка `Linux Source Code/`):** Полноценный порт SoloVoice AI под Linux на базе исключительно открытых библиотек со свободными лицензиями (**MIT / Apache 2.0 / BSD 3-Clause**) с полным сохранением `48 кГц` нейросетевого движка (`VoxLock TSE-BSRNN` + `RNNoise` + эхоподавление колонок `AcousticEchoCanceller` + `StudioVoiceLeveler` + 12 пресетов модулятора голоса + 10-секундный A/B тест + все 26 языков).
* **Встроенный виртуальный микрофон без внешних драйверов (`SoloVoice AI Microphone`):** Автоматически создаёт в **PipeWire** или **PulseAudio** полноценный виртуальный микрофон (`module-null-sink` + `module-remap-source` класса `Audio/Source`), который видится как настоящий микрофон в *Discord*, *Telegram*, *браузерах Chrome / Firefox (WebRTC)*, *OBS Studio* и играх *Steam / CS2* — с автоматическим переключением активных голосовых приложений, захватом системного звука колонок (`.monitor`) для подавления эха и гарантированным возвратом физического микрофона при выходе или удалении программы.
* **Графические установщики в 1 клик через Магазин приложений без командной строки (`.deb`, `.rpm`, `.AppImage`):**
  * `SoloVoice_AI_v1.0.17_amd64.deb` — установка двойным кликом через **Ubuntu App Center**, **GNOME Software**, **KDE Discover** или **GDebi** на Ubuntu, Debian, Linux Mint, Pop!_OS (как Chrome или Steam, с иконками и метаданными AppStream).
  * `SoloVoice_AI_v1.0.17_x86_64.rpm` — графическая установка двойным кликом на **Fedora**, **RHEL / Rocky / AlmaLinux** и **openSUSE**.
  * `SoloVoice_AI_v1.0.17_x86_64.AppImage` — универсальный автономный пакет из одного файла для **Arch Linux**, **Manjaro**, **SteamOS** и любых других дистрибутивов `x86_64`.
* **Автоматическая проверка недостающих компонентов Linux и докачка из официальных репозиториев:** На уровне зависимостей пакета (`Depends` / `Requires`), умного стартового скрипта `/usr/bin/solovoice-ai` и встроенного в интерфейс **Мастера проверки компонентов Linux** приложение само проверяет наличие всех нужных системных библиотек (`libpulse0`, `pactl`, `pipewire-pulse`, `libX11`, `libXi`, `fontconfig`), сообщает пользователю, если в дистрибутиве чего-то не хватает, и автоматически докачивает их из официальных источников дистрибутива (`apt`, `dnf`, `pacman`, `zypper`, `apk`) через стандартное графическое окно пароля Polkit (`pkexec`) без единой команды в терминале.
* **Системный трей Linux, глобальные горячие клавиши XInput2, плашка OSD и проверка `SHA-256` при автообновлении:** Поддержка иконки в системном трее Linux, глобальных сочетаний клавиш без перехвата управления в приложениях, всплывающего полупрозрачного HUD-уведомления внизу экрана, автозапуска через `~/.config/autostart` и безопасного автообновления `.deb`/`.rpm`/`.AppImage` с GitHub с проверкой `SHA-256`.

---

## What's New in v1.0.16 (EN)

### Fixed & Hardened
* **Windows 10 `22H2` Startup Crash Fix (`IAudioPolicyConfigFactoryDownlevel` Vtable Alignment):** Fixed a `0xC0000005` (`AccessViolationException`) crash immediately after launch on Windows 10 (`1809–22H2`) caused by two missing `ChatContextChanged` vtable slots (`R17`, `R18`) before `SetPersistedDefaultAudioEndpoint` in `IAudioPolicyConfigFactoryDownlevel`.
* **Clean Uninstaller Microphone Restoration & Self-Deletion Fix (`Uninstall.exe`):** Uninstalling SoloVoice AI now gracefully signals any running tray/window instance (`Local\SoloVoiceAI_GracefulExit_Event`) and runs `--restore-mic` before removing binaries—ensuring Windows default recording roles and per-app `AudioPolicyConfig` bindings always revert cleanly to your physical microphone instead of staying stuck on `CABLE Output`. Fixed a race condition where `Uninstall.exe` triggered directory removal before its completion dialog was dismissed, and added an optional 26-language prompt to remove saved voice profile data.
* **Cryptographic `SHA-256` & `Authenticode` Digital Signature Verification on Updates:** `GitHubAutoUpdater` and `VbCableInstaller` now enforce strict HTTPS origin validation, PE header verification, `SHA-256` release digest matching, and Win32 `WinVerifyTrust` Authenticode signature validation before running any installer.
* **Crash-Safe Atomic Voice Profile Storage & `.bak` Recovery (`AppStorage`):** Voiceprint tensors and settings in `solovoice_tse_v2.json` are now written atomically via flushed temporary files with automatic `.bak` fallback recovery on corruption, and `SoloVoice_AI_Setup.exe` passes initial preferences via an atomic `setup_seed.json` file instead of regex-editing neural tensor JSON.
* **Respect OS Default Microphone Selection:** Removed hardcoded brand prioritization in `AudioDeviceManager.SelectBestInputMicrophone` so fresh launches always respect your active Windows default physical microphone.
* **Lock-Free Zero-Allocation `SeqLock` Telemetry, Non-Blocking AudioPolicy Exit & Complete 26-Language Error Localization:** Eliminated cross-thread struct tearing on `RealtimeTelemetry` via a zero-allocation `SeqLock`, replaced unbounded `Task.GetResult()` waits in `AppMicrophoneRouter` with bounded MTA execution and async UI helpers, localized all remaining WASAPI/ONNX/installer error strings across all 26 languages, and unified version stamping from `SoloVoice.csproj`.

---

## Что нового в v1.0.16 (RU)

### Исправлено и улучшено
* **Устранён вылет при запуске на Windows 10 `22H2` (выравнивание COM-таблицы `IAudioPolicyConfigFactoryDownlevel`):** Исправлено падение приложения с ошибкой `0xC0000005` (`AccessViolation`) сразу после появления иконки в трее на Windows 10 (`1809–22H2`), вызванное пропуском двух слотов `R17`/`R18` перед `SetPersistedDefaultAudioEndpoint` в таблице методов `IAudioPolicyConfigFactoryDownlevel`.
* **Корректный возврат физического микрофона и полное удаление папки в `Uninstall.exe`:** Деинсталлятор теперь плавно завершает запущенный в трее экземпляр (`Local\SoloVoiceAI_GracefulExit_Event`) и выполняет `--restore-mic` перед удалением файлов — микрофон Windows по умолчанию и привязки приложений (`AudioPolicyConfig`) гарантированно возвращаются на ваш физический микрофон, а не остаются на пустом `CABLE Output`. Устранена гонка самоудаления папки, из-за которой `rmdir` срабатывал до нажатия «ОК» в финальном окне, и добавлен локализованный на 26 языков выбор удаления сохранённого голосового профиля.
* **Криптографическая проверка `SHA-256` и цифровой подписи `Authenticode` при автообновлении:** В `GitHubAutoUpdater` и `VbCableInstaller` добавлена строгая проверка доверенных HTTPS-доменов, PE-заголовка, контрольной суммы `SHA-256` релиза и цифровой подписи Windows `WinVerifyTrust` (`Authenticode`) непосредственно перед запуском установщика.
* **Атомарное сохранение голосового профиля с автовосстановлением из `.bak` (`AppStorage`):** Файл настроек и голосового отпечатка `solovoice_tse_v2.json` теперь сохраняется атомарно со сбросом буферов на диск и автоматическим резервным восстановлением из `.bak` при сбое питания, а установщик передаёт выбранный язык через отдельный атомарный `setup_seed.json` без правки JSON регулярными выражениями.
* **Приоритет системного микрофона пользователя:** Из `AudioDeviceManager.SelectBestInputMicrophone` убран жёсткий приоритет конкретного бренда микрофона — при первом запуске программа всегда уважает выбранный вами в Windows физический микрофон по умолчанию.
* **Потокобезопасная телеметрия `SeqLock` (0 аллокаций), неблокирующий роутер и 100% перевод ошибок на 26 языков:** Чтение `RealtimeTelemetry` в 30-FPS таймере защищено от частичного чтения полей через неблокирующий `SeqLock` без выделения памяти, в `AppMicrophoneRouter` убраны блокировки UI-потока при переключении настроек, все оставшиеся системные ошибки WASAPI/ONNX переведены на 26 языков, а номер версии синхронизирован из единого источника `SoloVoice.csproj`.

---

## What's New in v1.0.15 (EN)

### Performance & Memory Optimization
* **Dramatically Lower RAM Footprint (`enroll.onnx` Lazy Unloading & Compact ONNX Arena):** `enroll.onnx` is now loaded on demand strictly during 12-second voice profile calibration and immediately unloaded afterwards, while ONNX Runtime's CPU memory arena is configured for exact-size allocation (`kSameAsRequested`) alongside `.NET 9` DATAS adaptive Workstation GC—eliminating multi-hundred-MB memory bloat over long sessions.
* **Zero-Allocation Streaming Neural Inference & AVX2 Vectorized Speaker AEC:** Switched `VoxLockTseEngine` streaming inference to pre-bound pinned `OrtValue` ping-pong buffers (0 heap allocations and 0 LSTM state copies per 32 ms step) + ring-buffered symmetric polyphase FIR resampling, and accelerated `AcousticEchoCanceller` with `AVX2 / SIMD` vectorization and a zero-FFT algebraic WOLA sleep fast-path when Windows playback is silent—preserving **100% bit-identical audio quality, isolation, and speaker suppression**.
* **Zero-Allocation Process Snapshot & Lightweight 30-FPS UI Rendering:** Replaced `Process.GetProcesses()` polling in `AppMicrophoneRouter` with a zero-allocation Win32 `CreateToolhelp32Snapshot` reader, and eliminated per-frame `SolidColorBrush` allocations and redundant button template repaints on the 30-FPS meter timer—cutting CPU & iGPU load on mobile laptops (such as Ryzen AI 5 series) roughly in half while keeping meters identically smooth.

---

## Что нового в v1.0.15 (RU)

### Оптимизация памяти и процессора
* **Резкое снижение потребления оперативной памяти (ленивая выгрузка `enroll.onnx` и компактный пул ONNX):** Калибровочная нейросеть `enroll.onnx` больше не висит в памяти постоянно — она подгружается только на время сохранения 12-секундного образца голоса и сразу выгружается, а аллокатор ONNX Runtime переведён в режим точного выделения памяти без пустого резервирования сотен мегабайт (вместе с адаптивным сборщиком мусора `.NET 9 DATAS`).
* **Потоковый инференс без мусора в памяти (Zero-Copy `OrtValue`) и `AVX2`-ускорение подавления колонок:** Потоковая нейросеть `VoxLockTseEngine` переведена на закреплённые ping-pong буферы `OrtValue` (0 выделений памяти и 0 копирований состояний LSTM каждые 32 мс) и кольцевой симметричный FIR-ресемплер, а модуль эхоподавления `AcousticEchoCanceller` ускорен векторными инструкциями процессора `AVX2 / SIMD` и переведён в режим нулевой нагрузки (0 FFT/сек), когда в колонках тишина — **с сохранением на 100% идентичного качества изоляции голоса и глушения системных звуков**.
* **Фоновый роутер без аллокаций и лёгкая отрисовка окна 30 FPS:** Опрос процессов в `AppMicrophoneRouter` переведён с тяжёлого `Process.GetProcesses()` на прямой системный снимок Win32 `CreateToolhelp32Snapshot` без выделения памяти, а в 30-FPS таймере индикаторов убрана холостая перекраска карточек кнопок и пересоздание кистей `SolidColorBrush`, что заметно снижает нагрузку на слабых ноутбучных процессорах при той же плавности интерфейса.

---

## What's New in v1.0.14 (EN)

### Added
* **Real-Time Speaker & PC System-Sound Cancellation Across All Modes (WASAPI Loopback AEC):** Added a built-in `48 kHz` **Acoustic Echo Canceller (`AcousticEchoCanceller`)** powered by live **WASAPI Loopback** capture across all active physical Windows playback devices. When enabled in **⚙ Settings** (*Suppress speaker audio and PC system sounds*), SoloVoice AI continuously cancels all PC system notifications, music, YouTube videos, game audio, and incoming call voices coming from desktop, monitor, or laptop speakers across **all isolation modes** (*Soft*, *Balanced*, *Maximum*, and *Custom*). When unchecked in **⚙ Settings** (for example, when wearing headphones), speaker echo cancellation is completely bypassed.

---

## Что нового в v1.0.14 (RU)

### Добавлено
* **Полное подавление звука из колонок и системных звуков ПК во всех режимах (WASAPI Loopback AEC):** Добавлен встроенный `48 кГц` модуль **акустического эхоподавления (`AcousticEchoCanceller`)** с захватом системного аудиопотока Windows через **WASAPI Loopback** со всех активных физических устройств вывода звука. При включённой настройке в **«⚙ Настройки → Системные параметры»** (*«Подавлять звук из колонок и любые системные звуки компьютера»*) программа полностью глушит любые системные звуки Windows, музыку, видео, звуки игр и голоса собеседников из колонок **одинаково во всех режимах изоляции** (*Мягкий*, *Сбалансированный*, *Максимум* и *Свой*). Если галочка выключена (например, при использовании наушников), подавление звука колонок полностью отключается и не вмешивается в сигнал.

---

## What's New in v1.0.13 (EN)

### Improved & Fixed
* **Smart Filtering of Raw-Microphone Bypass Warnings (Configurable Voice & Recording Apps Only):** Suppressed false raw-microphone warnings in all web browsers (*Google Chrome* voice search / voice input, *Edge*, *Firefox*, *Opera*, *Brave*, *Vivaldi*, *Yandex Browser*, *Arc*, etc.) and all built-in Windows OS components (*Windows Sound Settings*, *Control Panel Sound*, *Windows Voice Typing / Speech*, *Xbox Game Bar*, and system services). Direct-microphone warnings now appear strictly for applications that actually provide dedicated microphone/audio-input settings—messengers (*Discord*, *Telegram*, *WhatsApp*, *Viber*, *Signal*, *Element*, etc.), video conferencing & VoIP clients (*Microsoft Teams*, *Zoom*, *Skype*, *Slack*, *Webex*, *TeamSpeak*, *Mumble*, etc.), audio/video recording & streaming tools (*OBS Studio*, *Streamlabs*, *Audacity*, *REAPER*, *Adobe Audition*, *Bandicam*, etc.), and multiplayer voice-chat games.

---

## Что нового в v1.0.13 (RU)

### Улучшено и исправлено
* **Умная фильтрация предупреждений об обходе виртуального кабеля (только для программ с настройками микрофона):** Полностью убраны ложные всплывающие предупреждения во всех веб-браузерах (голосовой ввод в *Google Chrome*, *Edge*, *Firefox*, *Opera*, *Brave*, *Vivaldi*, *Яндекс Браузер*, *Arc* и др.) и во всех встроенных системных приложениях и компонентах Windows (*Параметры звука Windows*, *Панель управления звуком*, *Голосовой ввод Windows*, *Xbox Game Bar* и системные службы). Теперь предупреждение о прямом захвате физического микрофона показывается только для тех программ, где действительно есть собственные настройки выбора микрофона: мессенджеров (*Discord*, *Telegram*, *WhatsApp*, *Viber*, *Signal*, *Element* и др.), программ для созвонов и конференций (*Microsoft Teams*, *Zoom*, *Skype*, *Slack*, *Webex*, *TeamSpeak*, *Mumble* и др.), программ для записи звука, видео и стриминга (*OBS Studio*, *Streamlabs*, *Audacity*, *REAPER*, *Adobe Audition*, *Bandicam* и др.), а также игр с голосовым чатом.

---

## What's New in v1.0.12 (EN)

### Added & Fixed
* **Instant Race-Free OSD Popup Replacement & 4-Second Display Duration:** Fixed a WPF animation race in `OsdOverlayWindow` where rapidly toggling Voice Isolation ON/OFF or switching modes (*Maximum*, *Balanced*, *Gentle*) while a previous popup was still visible or fading out could freeze on the old state or hide the new popup prematurely. Status popups now stay readable for **4 seconds**, and any new popup immediately replaces the previous one and resets the timer.
* **Persistent On-Screen Virtual Cable Warnings:** Warnings when an application (`Discord`, games, browsers) bypasses the virtual cable directly—or when SoloVoice AI itself is running without a virtual cable selected/connected—now appear reliably (including during short Push-To-Talk / VAD speech bursts and regardless of hotkey OSD preferences) with multi-line wrapping and stay visible for **6.5 seconds** so they can be comfortably read.
* **Reliable Rapid Modifier Hotkey Combinations:** Extended Raw Input modifier tracking so holding `Ctrl`/`Alt`/`Shift` across rapid back-to-back shortcut presses (including inside elevated fullscreen games) never drops repeated toggles.

---

## Что нового в v1.0.12 (RU)

### Добавлено и исправлено
* **Мгновенная замена всплывающих плашек (OSD) без залипаний и показ 4 секунды:** Устранена гонка анимаций в `OsdOverlayWindow`, из-за которой при быстром переключении режимов (*Максимум*, *Сбалансированный*, *Мягкий*) или быстром выключении и повторном включении изоляции голоса на экране могла оставаться старая надпись либо не появлялась новая плашка. Теперь плашки состояний отображаются **4 секунды**, а любое новое действие мгновенно заменяет текущую плашку на экране и перезапускает таймер.
* **Надёжные и читаемые предупреждения об обходе или отсутствии виртуального кабеля:** Всплывающие предупреждения о том, что сторонняя программа (`Discord`, игра, браузер) берёт микрофон напрямую мимо виртуального кабеля — либо что сам `SoloVoice AI` работает без выбранного виртуального кабеля (`CABLE Input`) — теперь надёжно срабатывают даже на коротких репликах Push-To-Talk / активации по голосу и удерживаются на экране **6.5 секунды** с аккуратным переносом строк (и так же мгновенно уступают место новой плашке при нажатии горячих клавиш).
* **Стабильные серии быстрых нажатий горячих клавиш с модификаторами:** Улучшено удержание состояния `Ctrl`/`Alt`/`Shift` в Raw Input, чтобы при быстром повторном нажатии комбинаций (в том числе поверх игр, запущенных от имени администратора) переключения никогда не пропускались.

---

## What's New in v1.0.11 (EN)

### Added & Fixed
* **Automatic Per-Application Virtual Microphone Routing (`Discord`, Games, Browsers & All Apps):** Added a continuous background WASAPI session & Windows `AudioPolicyConfig` router (`AppMicrophoneRouter`) that automatically binds `Discord` and all microphone-using applications directly to `CABLE Output` across `Console`, `Multimedia`, and `Communications` roles—preventing apps from unexpectedly switching back to the raw physical microphone and cleanly restoring system defaults on exit.
* **24/7 Background Audio Pipeline & Virtual Cable Watchdog:** Added continuous background health checks (every ~2.8s, including while minimized to the system tray) verifying that SoloVoice's DSP stream is actively delivering processed audio to `CABLE Input`, keeping all Windows default recording roles locked to `CABLE Output`, displaying active apps receiving processed voice, and warning via HUD overlay if an app explicitly hardcodes the raw hardware mic in its own settings.

---

## Что нового в v1.0.11 (RU)

### Добавлено и исправлено
* **Автоматическое переключение микрофона на виртуальный кабель для всех приложений (`Discord`, игры, браузеры и мессенджеры):** Добавлен фоновый маршрутизатор аудиосессий WASAPI и системной политики Windows `AudioPolicyConfig` (`AppMicrophoneRouter`), который автоматически привязывает `Discord` и любые использующие микрофон программы напрямую к `CABLE Output` во всех ролях (`Console`, `Multimedia`, `Communications`), не давая им сбрасываться на физический микрофон без обработки (при выходе из SoloVoice привязки чисто возвращаются в исходное состояние).
* **Постоянный фоновый контроль виртуального кабеля и потока обработки (24/7 Watchdog):** Каждые ~2.8 секунды (даже в свёрнутом в трей состоянии) программа проверяет, что обработанный звук стабильно подаётся в виртуальный кабель, удерживает `CABLE Output` микрофоном по умолчанию в Windows без ограничения по времени, отображает получающие очищенный голос приложения и предупреждает всплывающим OSD-уведомлением, если в настройках какой-либо программы жёстко выбран физический микрофон вместо `Default` / `CABLE Output`.

---

## What's New in v1.0.10 (EN)

### Fixed
* **Reliable Virtual Cable & Microphone Auto-Switching on Windows Startup:** Added real-time WASAPI endpoint & default-device monitoring (`IMMNotificationClient`), delayed post-boot stabilization, and sleep/wake recovery so late-initializing USB microphones or Windows Plug-and-Play no longer revert the default recording device back to the raw unprocessed microphone.
* **Strict Silent Tray Launch on Autostart:** Autostart (`--autostart`) now always launches quietly into the system tray without opening the main window or taskbar button (including across Windows 11 app-restart policies, single-instance protection, and silent background auto-updates).

---

## Что нового в v1.0.10 (RU)

### Исправлено
* **Надёжное автопереключение на виртуальный кабель при автозапуске Windows:** Добавлен WASAPI-мониторинг аудиоустройств в реальном времени (`IMMNotificationClient`), серия фоновых проверок после загрузки системы и восстановление после сна — теперь поздняя инициализация USB-микрофона больше не сбрасывает микрофон Windows обратно на необработанный физический вход.
* **Строгий запуск только в системный трей при автозапуске:** При старте вместе с Windows (`--autostart`) программа всегда запускается тихо в системный трей без открытия окна на экране (включая защиту от повторного запуска второй копии, перезапуска окном в Windows 11 и фоновых автообновлений).

---

## What's New in v1.0.9 (EN)

### Fixed
* **Non-Blocking Pass-Through Global Hotkeys:** Replaced Win32 `RegisterHotKey` with a pass-through **Raw Input (`WM_INPUT`)** keyboard listener so binding single letter keys, `PageUp`, `PageDown`, function keys, or combinations no longer blocks or swallows those keys while typing, scrolling in browsers, or playing games.

---

## Что нового в v1.0.9 (RU)

### Исправлено
* **Сквозная работа глобальных горячих клавиш без блокировки ввода:** Система глобальных горячих клавиш переведена с `RegisterHotKey` на сквозной слушатель **Raw Input (`WM_INPUT`)** — теперь при назначении любой буквы, `PageUp`, `PageDown` или других клавиш они больше не перехватываются и продолжают штатно печатать текст, прокручивать страницы и работать в играх и программах.

---

## What's New in v1.0.8 (EN)

### Added
* **Direct Voicemeeter Audio SDK Integration (`⚙ Settings`):** Added native support for processing microphone channels (`Strip #1–#5`) directly inside **Voicemeeter** (*Standard*, *Banana*, and *Potato*) via the official **Voicemeeter Remote Audio Callback API (`Voicemeeter-SDK`)**—automatically activating the strip insert (`Patch.insert`) with zero VB-Cable routing needed.
* **Optional Launch on Windows Startup (Disabled by Default):** Added a **Start SoloVoice AI automatically when Windows starts** checkbox in both **⚙ Settings** and the **Setup Installer** (unchecked / disabled by default on fresh installs and updates; starts quietly in the system tray when enabled).
* **Complete Open-Source License & Developer Attribution Notices:** Added full third-party open-source license texts and developer credits in [`THIRD_PARTY_NOTICES.txt`](THIRD_PARTY_NOTICES.txt) and [`CREDITS.md`](CREDITS.md) (bundled in both the repository and installed application directory).

---

## Что нового в v1.0.8 (RU)

### Добавлено
* **Прямая поддержка Voicemeeter Audio SDK (`⚙ Настройки`):** Добавлена нативная обработка микрофонного канала (`Strip #1–#5`) напрямую внутри микшера **Voicemeeter** (*Standard*, *Banana*, *Potato*) через официальный **Voicemeeter Remote Audio Callback API (`Voicemeeter-SDK`)** с автоматическим включением точки разрыва (`Patch.insert`) без необходимости использовать виртуальный кабель VB-Cable.
* **Опциональный автозапуск вместе с Windows (по умолчанию выключен):** В окно **«⚙ Настройки»** и в **установщик (`SoloVoice_AI_Setup.exe`)** добавлена галочка автоматического запуска SoloVoice AI при входе в систему (по умолчанию **выключена** как после чистой установки, так и после обновления; при включении тихо запускает приложение в трей).
* **Полный перечень открытых лицензий и благодарностей авторам:** В репозиторий и в папку установленной программы добавлены полные тексты лицензий (`Apache 2.0`, `BSD 3-Clause`, `MIT`) и упоминания всех разработчиков используемых открытых библиотек, моделей и SDK в файлах [`THIRD_PARTY_NOTICES.txt`](THIRD_PARTY_NOTICES.txt) и [`CREDITS.md`](CREDITS.md).

---

## What's New in v1.0.7 (EN)

### Added
* **Global Keyboard Shortcuts (`⚙ Settings`):** Added customizable background hotkeys for instant **Toggle Voice Isolation ON / OFF** and direct one-key switching to **Maximum**, **Balanced**, or **Gentle** modes from anywhere in Windows.
* **Translucent Bottom On-Screen HUD Overlay (OSD):** Switching isolation or modes via hotkeys displays a sleek, click-through translucent status pill at the bottom of the screen (gaming-laptop HUD style) without stealing focus from desktop apps or borderless games (can be toggled on/off in Settings).

---

## Что нового в v1.0.7 (RU)

### Добавлено
* **Глобальные горячие клавиши в настройках (`⚙ Настройки`):** Добавлена возможность задать свои клавиши или сочетания клавиш на быстрое **включение / выключение изоляции голоса**, а также на прямое переключение в режимы **«Максимум»**, **«Сбалансированный»** и **«Мягкий»** одной кнопкой в фоне.
* **Полупрозрачная всплывающая табличка состояния внизу экрана (OSD):** При нажатии горячих клавиш поверх окон внизу экрана плавно появляется аккуратное полупрозрачное окошко (как индикация режимов на игровых ноутбуках), показывающее текущий включённый режим без перехвата фокуса и кликов мыши (при желании отключается галочкой в настройках).

---

## What's New in v1.0.6 (EN)

### Added
* **26-Language Support (All EU Official Languages + Ukrainian + Russian):** Full localization across the **application**, **installer (`SoloVoice_AI_Setup.exe`)**, and **uninstaller (`Uninstall.exe`)** in **26 languages** (`English`, `Українська`, `Čeština`, `Slovenčina`, `Polski`, `Deutsch`, `Français`, `Español`, `Italiano`, `Português`, `Nederlands`, `Română`, `Magyar`, `Ελληνικά`, `Български`, `Hrvatski`, `Slovenščina`, `Lietuvių`, `Latviešu`, `Eesti`, `Suomi`, `Svenska`, `Dansk`, `Malti`, `Gaeilge`, `Русский`), including native 12-second voice enrollment reading passages for every language.
* **GitHub Release Changelog in Update Window:** When a new release is detected, the update dialog now fetches and displays the release notes (what was added, changed, and fixed) directly from the GitHub Release page.

### Changed & Fixed
* **Rewritten Minimize-to-Tray Toggle Card:** Redesigned the *Minimize to system tray when closing the window* checkbox card beneath Pause Attenuation & Output Gain so the entire card and description row click and toggle reliably at any DPI scaling.
* **Removed Duplicate Tray Setting from `⚙ Settings`:** Removed the duplicate *Minimize to system tray* checkbox from the Settings modal so the preference lives in a single clear place without duplication.

---

## Что нового в v1.0.6 (RU)

### Добавлено
* **Поддержка 26 языков (все официальные языки стран Евросоюза + украинский + русский):** Полный перевод **приложения**, **установщика (`SoloVoice_AI_Setup.exe`)** и **деинсталлятора (`Uninstall.exe`)** на **26 языков** (`English`, `Українська`, `Čeština`, `Slovenčina`, `Polski`, `Deutsch`, `Français`, `Español`, `Italiano`, `Português`, `Nederlands`, `Română`, `Magyar`, `Ελληνικά`, `Български`, `Hrvatski`, `Slovenščina`, `Lietuvių`, `Latviešu`, `Eesti`, `Suomi`, `Svenska`, `Dansk`, `Malti`, `Gaeilge`, `Русский`), включая примеры текста для 12-секундной калибровки голоса на каждом языке.
* **Отображение списка изменений (Changelog) из GitHub в окне обновления:** При выходе новой версии окно обновления автоматически подтягивает и показывает описание релиза с GitHub (что добавлено, изменено и исправлено).

### Изменено и исправлено
* **Переписан блок галочки «Сворачивать в область уведомлений при закрытии окна»:** Карточка под регуляторами «Приглушение пауз» и «Усиление» переработана — теперь галочка чётко ставится и снимается при нажатии в любом месте строки и описания.
* **Убрано дублирование настройки трея в «⚙ Настройки»:** Из окна настроек убрана дублирующая галочка сворачивания в область уведомлений при нажатии на крестик.

---

## What's New in v1.0.5 (EN)

### Added
* **Auto-Update Toggle in Settings (`⚙ Settings`):** Added an on/off checkbox for automatic startup updates alongside the manual **Check for Updates** button:
  * **When Enabled (Default):** Automatically downloads and installs new GitHub releases on launch.
  * **When Disabled:** Prompts **Update Now** or **Update Later** on launch without downloading automatically until confirmed.

---

## Что нового в v1.0.5 (RU)

### Добавлено
* **Переключатель автообновления в настройках (`⚙ Настройки`):** Рядом с кнопкой **«Проверить обновления»** добавлена галочка автоматического обновления при запуске:
  * **Если включено (по умолчанию):** при запуске программа сама скачивает и устанавливает новую версию с GitHub.
  * **Если выключено:** при запуске программа спрашивает — **«Обновить сейчас»** или **«Обновить позже»** (до следующего запуска или ручного обновления).

---

## What's New in v1.0.4 (EN)

### Added
* **8-Language Support (App, Installer & Uninstaller):** Full localization in **English**, **Ukrainian (`Українська`)**, **Czech (`Čeština`)**, **Russian (`Русский`)**, **Polish (`Polski`)**, **German (`Deutsch`)**, **Spanish (`Español`)**, and **French (`Français`)**, including native 12-second voice enrollment sample passages for each language.
* **Setup Language Selection:** The installer now lets you select your preferred installation and application language right on startup, automatically launching SoloVoice AI in that language.
* **New In-App Settings Window (`⚙ Settings`):** Added a dedicated Settings modal in the header bar for instant live language switching (no restart required), tray/Windows mic preferences, and manual GitHub update checks.

---

## Что нового в v1.0.4 (RU)

### Добавлено
* **Поддержка 8 языков (приложение, установщик и деинсталлятор):** Полный перевод на **украинский (`Українська`)**, **чешский (`Čeština`)**, **русский (`Русский`)**, **английский (`English`)**, **польский (`Polski`)**, **немецкий (`Deutsch`)**, **испанский (`Español`)** и **французский (`Français`)**, включая локализованные примеры текста для 12-секундной записи голоса.
* **Выбор языка при установке:** При запуске установщика выбирается язык установки и самого приложения — после завершения установки программа сразу открывается на выбранном языке.
* **Окно настроек в приложении (`⚙ Настройки`):** В верхнюю панель добавлена кнопка «Настройки» с мгновенной сменой языка интерфейса без перезапуска, системными параметрами и ручной проверкой обновлений на GitHub.

---

## What's New in v1.0.3 (EN)

### Fixed
* **Fullscreen / Maximized Drag-Down Restore & Aero Snap:** Enabled native Windows titlebar handling (`WindowChrome CaptionHeight`) on the custom header bar so maximized windows smoothly restore and follow the mouse cursor when dragged down, added a dedicated Maximize/Restore (`□` / `❐`) button, and removed fullscreen border overhang.

---

## Что нового в v1.0.3 (RU)

### Исправлено
* **Сдёргивание окна вниз из полноэкранного режима и Aero Snap:** Верхняя шапка окна переведена на нативный заголовок Windows — теперь развёрнутое на весь экран окно мгновенно сворачивается в оконный режим и едет за курсором при перетягивании мышкой вниз, добавлена кнопка разворачивания `□` / `❐` и убран вылет рамки за края монитора.

---

## What's New in v1.0.2 (EN)

### Added
* **Automatic Online Updates via GitHub Releases:** Checks `YulianSer/SoloVoice-AI` on every launch, downloads new releases with live progress, silently updates binaries in-place, and restarts without losing your voice profile or settings (includes a *Later* option).
* **Smart In-Place Updater (`SoloVoice_AI_Setup.exe`):** When run manually over an existing installation, automatically switches to **Update Mode**, updating app files in-place while preserving user data.
* **4 Microphone Calibration Profiles:** Dedicated acoustic presets for *Headset / Lavalier*, *Condenser*, *Dynamic*, and *Laptop / Webcam* mics (plosive filtering, proximity control, fan hum removal, and de-essing).
* **Built-In Setting Descriptions:** Added clear explanations under every preset, microphone type, slider, and toggle.
* **12 One-Click Voice Changer Presets:** Added *Radio Broadcaster*, *High Voice*, *Vintage Phone*, and *Haunting Ghost*, and streamlined the UI into instant one-click buttons.

### Changed & Fixed
* **Separated Single-AI vs. Dual-AI Modes:** *Maximum* mode uses the full dual-AI pipeline (`VoxLock TSE-BSRNN` + `RNNoise`) for extreme noise/speech rejection, while *Balanced* and *Gentle* run solely on `TSE-BSRNN` for natural vocal warmth and 10 ms lower latency.
* **10-Second A/B Mic Test:** Extended the Original vs. Processed mic test recorder from 5s to 10s with a live countdown.
* **UI & Dark Theme Fixes:** Applied a full dark theme with pure white text (`#FFFFFF`) across the tray menu, checkboxes, tooltips, and installer dialogs, and locked the minimum window size (`1180 × 940`) so controls never get clipped.

---

## Что нового в v1.0.2 (RU)

### Добавлено
* **Автоматическое онлайн-обновление через GitHub Releases:** При запуске приложение проверяет выход новой версии в репозитории `YulianSer/SoloVoice-AI`, скачивает свежий `SoloVoice_AI_Setup.exe` с индикатором загрузки, тихо обновляет файлы программы на месте и перезапускается без потери голосового профиля и настроек (есть кнопка «Позже»).
* **Умный режим обновления в `SoloVoice_AI_Setup.exe`:** При ручном запуске поверх уже установленной копии автоматически включается **режим обновления** без переустановки с нуля и с сохранением данных.
* **4 профиля калибровки микрофона:** Акустические пресеты для *Гарнитуры / Петлички*, *Конденсаторного*, *Динамического* микрофона и *Ноутбука / Веб-камеры* (подавление задуваний, гула кулеров, эффекта близости и свистящих звуков).
* **Подробные пояснения ко всем настройкам:** Добавлены понятные описания под каждым пресетом, типом микрофона, ползунком и переключателем.
* **12 пресетов модулятора голоса в 1 клик:** Добавлены *Радиоведущий*, *Высокий голос*, *Старый телефон* и *Призрак*; громоздкие ручные ползунки убраны в пользу мгновенного переключения.

### Изменено и исправлено
* **Разделение логики ИИ по режимам:** Режим *«Максимум»* использует связку двух нейросетей (`VoxLock TSE-BSRNN` + `RNNoise`) для максимального подавления шума и голосов вокруг, а *«Сбалансированный»* и *«Мягкий»* работают только на `TSE-BSRNN` для естественного тембра и меньшей задержки.
* **10-секундный тест микрофона:** Запись проверки «Оригинал / С обработкой» увеличена с 5 до 10 секунд с обратным отсчётом.
* **Исправления интерфейса и тёмной темы:** Добавлена полная тёмная тема с чисто белым текстом (`#FFFFFF`) для меню трея, подсказок и окон установщика, а минимальный размер окна зафиксирован (`1180 × 940`), чтобы элементы больше не обрезались.