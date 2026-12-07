# Credits & Open-Source Licenses / Используемые открытые технологии и лицензии

Full license texts and legal attribution notices are provided in [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt) (also included alongside `SoloVoice.exe` in every installation).

---

## English

**SoloVoice AI** is released under the **MIT License** ([LICENSE](LICENSE)) and builds upon the following open-source projects, neural network models, runtimes, and public SDKs:

1. **VoxLock, `voxlock-distill` & REAL-TSE / WeSep Neural Models** (`Models/enroll.onnx`, `Models/chunk_q8_mlp.onnx`)
   - Upstream Project: [arbazsiddiqui/voxlock](https://github.com/arbazsiddiqui/voxlock) (Arbaz Siddiqui & VoxLock Contributors)
   - Distilled & Quantized ONNX Checkpoints: [YamiSukkehirho/voxlock-distill](https://huggingface.co/YamiSukkehirho/voxlock-distill) (YamiSukkehirho)
   - Baseline Model & Architecture: **REAL-TSE** (`tfmap_context_causal_100`, trained by **Ke Zhang**) / [WeSep (`wenet-e2e/wesep`)](https://github.com/wenet-e2e/wesep) & [SpeechBrain ECAPA-TDNN](https://github.com/speechbrain/speechbrain)
   - License: **Apache License 2.0**

2. **Xiph.Org RNNoise** (`Native/rnnoise.dll` — *used exclusively as the secondary neural post-filter in Maximum Isolation mode*)
   - Repository: [xiph/rnnoise](https://github.com/xiph/rnnoise) (**Jean-Marc Valin** / **Xiph.Org Foundation** / Mozilla)
   - License: **BSD 3-Clause License**

3. **Microsoft ONNX Runtime & .NET Desktop Runtime** (`Microsoft.ML.OnnxRuntime`)
   - Repository: [microsoft/onnxruntime](https://github.com/microsoft/onnxruntime) (**Microsoft Corporation**)
   - License: **MIT License**

4. **VB-Audio Voicemeeter Remote API / Audio Callback SDK** *(No VB-Audio binaries bundled)*
   - Official SDK Specification: [vburel2018/Voicemeeter-SDK](https://github.com/vburel2018/Voicemeeter-SDK) (**Vincent Burel** / **VB-Audio Software**)
   - Notice: `VoicemeeterRemote64.dll` is loaded dynamically from the end-user's existing local Voicemeeter installation to provide direct in-mixer microphone insert processing.

5. **VB-Audio Virtual Cable** *(Not bundled; downloaded on demand directly from the official vendor website)*
   - Official Website: [https://vb-audio.com/Cable/](https://vb-audio.com/Cable/) (**Vincent Burel** / **VB-Audio Software**)

---

## Русский

Полные тексты всех открытых лицензий и уведомлений об авторских правах приведены в файле [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt) (также автоматически копируется в папку установленной программы рядом с `SoloVoice.exe`).

**SoloVoice AI** распространяется под лицензией **MIT License** ([LICENSE](LICENSE)) и использует следующие открытые библиотеки, нейросетевые модели и публичные SDK:

1. **Нейросетевые модели выделения целевого голоса VoxLock, `voxlock-distill` и REAL-TSE / WeSep** (`Models/enroll.onnx`, `Models/chunk_q8_mlp.onnx`)
   - Базовый проект: [arbazsiddiqui/voxlock](https://github.com/arbazsiddiqui/voxlock) (Arbaz Siddiqui и авторы VoxLock)
   - Дистиллированные и квантованные ONNX-веса: [YamiSukkehirho/voxlock-distill](https://huggingface.co/YamiSukkehirho/voxlock-distill) (YamiSukkehirho)
   - Базовый чекпоинт и архитектура: **REAL-TSE** (`tfmap_context_causal_100`, автор обучения — **Ke Zhang**) / [WeSep (`wenet-e2e/wesep`)](https://github.com/wenet-e2e/wesep) и [SpeechBrain ECAPA-TDNN](https://github.com/speechbrain/speechbrain)
   - Лицензия: **Apache License 2.0**

2. **Xiph.Org RNNoise** (`Native/rnnoise.dll` — *подключается как вторая нейросеть исключительно в режиме «Максимум»*)
   - Репозиторий: [xiph/rnnoise](https://github.com/xiph/rnnoise) (**Jean-Marc Valin** / **Xiph.Org Foundation** / Mozilla)
   - Лицензия: **BSD 3-Clause License**

3. **Microsoft ONNX Runtime и .NET Desktop Runtime** (`Microsoft.ML.OnnxRuntime`)
   - Репозиторий: [microsoft/onnxruntime](https://github.com/microsoft/onnxruntime) (**Microsoft Corporation**)
   - Лицензия: **MIT License**

4. **VB-Audio Voicemeeter Remote API / Audio Callback SDK** *(сторонние бинарные файлы в проект не включены)*
   - Официальный SDK: [vburel2018/Voicemeeter-SDK](https://github.com/vburel2018/Voicemeeter-SDK) (**Vincent Burel** / **VB-Audio Software**)
   - Примечание: официальная библиотека `VoicemeeterRemote64.dll` подгружается динамически из уже установленного у пользователя микшера Voicemeeter для прямой обработки микрофонного канала внутри микшера.

5. **VB-Audio Virtual Cable** *(не входит в репозиторий и установщик; при необходимости скачивается напрямую с официального сайта разработчика)*
   - Официальный сайт: [https://vb-audio.com/Cable/](https://vb-audio.com/Cable/) (**Vincent Burel** / **VB-Audio Software**)
