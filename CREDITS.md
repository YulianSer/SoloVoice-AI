# Credits & Open-Source Licenses / Используемые открытые технологии и лицензии

Full license texts and legal attribution notices are provided in [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt) (also included alongside `SoloVoice.exe` / `/opt/solovoice-ai/SoloVoice` in every installation).

---

## English

**SoloVoice AI** is released under the **MIT License** ([LICENSE](LICENSE)) and builds strictly upon open-source projects, neural network models, runtimes, and public SDKs:

1. **VoxLock, `voxlock-distill` & REAL-TSE / WeSep Neural Models** (`Models/enroll.onnx`, `Models/chunk_q8_mlp.onnx`)
   - Upstream Project: [arbazsiddiqui/voxlock](https://github.com/arbazsiddiqui/voxlock) (Arbaz Siddiqui & VoxLock Contributors)
   - Distilled & Quantized ONNX Checkpoints: [YamiSukkehirho/voxlock-distill](https://huggingface.co/YamiSukkehirho/voxlock-distill) (YamiSukkehirho)
   - Baseline Model & Architecture: **REAL-TSE** (`tfmap_context_causal_100`, trained by **Ke Zhang**) / [WeSep (`wenet-e2e/wesep`)](https://github.com/wenet-e2e/wesep) & [SpeechBrain ECAPA-TDNN](https://github.com/speechbrain/speechbrain)
   - License: **Apache License 2.0**

2. **Xiph.Org RNNoise** (`Native/rnnoise.dll` on Windows, `Linux Source Code/Native/librnnoise.so` on Linux — *used exclusively as the secondary neural post-filter in Maximum Isolation mode*)
   - Repository: [xiph/rnnoise](https://github.com/xiph/rnnoise) (**Jean-Marc Valin** / **Xiph.Org Foundation** / Mozilla)
   - License: **BSD 3-Clause License**

3. **Microsoft ONNX Runtime & .NET Runtime** (`Microsoft.ML.OnnxRuntime`)
   - Repository: [microsoft/onnxruntime](https://github.com/microsoft/onnxruntime) (**Microsoft Corporation**)
   - License: **MIT License**

4. **Avalonia UI, AppImage Type-2 Runtime & Google Noto Fonts** *(Native Linux Desktop UI, Monochrome Vector Pictograms & Universal AppImage Launcher)*
   - Avalonia UI Repository: [AvaloniaUI/Avalonia](https://github.com/AvaloniaUI/Avalonia) (**AvaloniaUI OÜ**) — **MIT License**
   - AppImage Type-2 Runtime: [AppImage/type2-runtime](https://github.com/AppImage/type2-runtime) (**The AppImage Project**) — **MIT License**
   - Google Noto Emoji & Noto Sans Symbols 2: [google/fonts](https://github.com/google/fonts) (**Google LLC**) — **SIL Open Font License 1.1 (OFL-1.1)**
   - Linux System Audio & Display Integration: Dynamically interfaces with standard OS-provided **PipeWire / PulseAudio** (`libpulse-simple.so.0`, `pactl`) and **X11 / XInput2** (`libX11.so.6`, `libXi.so.6`) libraries from official Linux distribution repositories.

5. **VB-Audio Voicemeeter Remote API / Audio Callback SDK** *(Windows only — no VB-Audio binaries bundled)*
   - Official SDK Specification: [vburel2018/Voicemeeter-SDK](https://github.com/vburel2018/Voicemeeter-SDK) (**Vincent Burel** / **VB-Audio Software**)
   - Notice: `VoicemeeterRemote64.dll` is loaded dynamically from the end-user's existing local Voicemeeter installation to provide direct in-mixer microphone insert processing.

6. **VB-Audio Virtual Cable** *(Windows only — not bundled; downloaded on demand directly from the official vendor website)*
   - Official Website: [https://vb-audio.com/Cable/](https://vb-audio.com/Cable/) (**Vincent Burel** / **VB-Audio Software**)

---

## Русский

Полные тексты всех открытых лицензий и уведомлений об авторских правах приведены в файле [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt) (также автоматически копируется в папку установленной программы рядом с `SoloVoice.exe` и `/opt/solovoice-ai/SoloVoice`).

**SoloVoice AI** распространяется под лицензией **MIT License** ([LICENSE](LICENSE)) и использует исключительно открытые библиотеки со свободными лицензиями, нейросетевые модели и публичные SDK:

1. **Нейросетевые модели выделения целевого голоса VoxLock, `voxlock-distill` и REAL-TSE / WeSep** (`Models/enroll.onnx`, `Models/chunk_q8_mlp.onnx`)
   - Базовый проект: [arbazsiddiqui/voxlock](https://github.com/arbazsiddiqui/voxlock) (Arbaz Siddiqui и авторы VoxLock)
   - Дистиллированные и квантованные ONNX-веса: [YamiSukkehirho/voxlock-distill](https://huggingface.co/YamiSukkehirho/voxlock-distill) (YamiSukkehirho)
   - Базовый чекпоинт и архитектура: **REAL-TSE** (`tfmap_context_causal_100`, автор обучения — **Ke Zhang**) / [WeSep (`wenet-e2e/wesep`)](https://github.com/wenet-e2e/wesep) и [SpeechBrain ECAPA-TDNN](https://github.com/speechbrain/speechbrain)
   - Лицензия: **Apache License 2.0**

2. **Xiph.Org RNNoise** (`Native/rnnoise.dll` для Windows и `Linux Source Code/Native/librnnoise.so` для Linux — *подключается как вторая нейросеть исключительно в режиме «Максимум»*)
   - Репозиторий: [xiph/rnnoise](https://github.com/xiph/rnnoise) (**Jean-Marc Valin** / **Xiph.Org Foundation** / Mozilla)
   - Лицензия: **BSD 3-Clause License**

3. **Microsoft ONNX Runtime и .NET Runtime** (`Microsoft.ML.OnnxRuntime`)
   - Репозиторий: [microsoft/onnxruntime](https://github.com/microsoft/onnxruntime) (**Microsoft Corporation**)
   - Лицензия: **MIT License**

4. **Avalonia UI, AppImage Type-2 Runtime и шрифты Google Noto** *(графический интерфейс, векторные пиктограммы и упаковка нативной Linux-версии)*
   - Avalonia UI: [AvaloniaUI/Avalonia](https://github.com/AvaloniaUI/Avalonia) (**AvaloniaUI OÜ**) — **MIT License**
   - AppImage Type-2 Runtime: [AppImage/type2-runtime](https://github.com/AppImage/type2-runtime) (**The AppImage Project**) — **MIT License**
   - Google Noto Emoji и Noto Sans Symbols 2: [google/fonts](https://github.com/google/fonts) (**Google LLC**) — **SIL Open Font License 1.1 (OFL-1.1)**
   - Системный звук и окна Linux: динамическое подключение к штатным системным библиотекам **PipeWire / PulseAudio** (`libpulse-simple.so.0`, `pactl`) и **X11 / XInput2** (`libX11.so.6`, `libXi.so.6`) из официальных репозиториев дистрибутива.

5. **VB-Audio Voicemeeter Remote API / Audio Callback SDK** *(только для Windows — сторонние бинарные файлы в проект не включены)*
   - Официальный SDK: [vburel2018/Voicemeeter-SDK](https://github.com/vburel2018/Voicemeeter-SDK) (**Vincent Burel** / **VB-Audio Software**)
   - Примечание: официальная библиотека `VoicemeeterRemote64.dll` подгружается динамически из уже установленного у пользователя микшера Voicemeeter для прямой обработки микрофонного канала внутри микшера.

6. **VB-Audio Virtual Cable** *(только для Windows — не входит в репозиторий и установщик; при необходимости скачивается напрямую с официального сайта разработчика)*
   - Официальный сайт: [https://vb-audio.com/Cable/](https://vb-audio.com/Cable/) (**Vincent Burel** / **VB-Audio Software**)
