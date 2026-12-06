# Credits & Open-Source Licenses / Используемые открытые технологии

## English

**SoloVoice AI** is built using the following open-source projects, neural network models, and runtimes:

1. **VoxLock & Distilled TSE-BSRNN Models** (`Models/enroll.onnx`, `Models/chunk_q8_mlp.onnx`)
   - Upstream Model: [arbazsiddiqui/voxlock](https://github.com/arbazsiddiqui/voxlock)
   - Distilled & Quantized Checkpoints: [YamiSukkehirho/voxlock-distill](https://huggingface.co/YamiSukkehirho/voxlock-distill)
   - Architecture Foundation: [WeSep (`wenet-e2e/wesep`)](https://github.com/wenet-e2e/wesep) & SpeechBrain ECAPA-TDNN
   - License: **Apache License 2.0**

2. **Xiph.Org RNNoise** (`Native/rnnoise.dll` — *used optionally as the secondary neural filter in Maximum Isolation mode*)
   - Repository: [xiph/rnnoise](https://github.com/xiph/rnnoise) (Jean-Marc Valin / Xiph.Org Foundation)
   - License: **BSD 3-Clause License**

3. **Microsoft ONNX Runtime** (`Microsoft.ML.OnnxRuntime`)
   - Repository: [microsoft/onnxruntime](https://github.com/microsoft/onnxruntime)
   - License: **MIT License**

4. **VB-Audio Virtual Cable** *(Not bundled; downloaded on demand from the official vendor website on first run)*
   - Official Website: [https://vb-audio.com/Cable/](https://vb-audio.com/Cable/) (Vincent Burel / VB-Audio Software)

---

## Русский

В проекте **SoloVoice AI** используются следующие открытые библиотеки и нейросетевые модели:

1. **Модели целевого выделения голоса VoxLock / TSE-BSRNN** (`Models/enroll.onnx`, `Models/chunk_q8_mlp.onnx`)
   - Базовая модель: [arbazsiddiqui/voxlock](https://github.com/arbazsiddiqui/voxlock)
   - Дистиллированные и квантованные ONNX-веса: [YamiSukkehirho/voxlock-distill](https://huggingface.co/YamiSukkehirho/voxlock-distill)
   - Архитектура: [WeSep (`wenet-e2e/wesep`)](https://github.com/wenet-e2e/wesep) и ECAPA-TDNN
   - Лицензия: **Apache License 2.0**

2. **Xiph.Org RNNoise** (`Native/rnnoise.dll` — *подключается как вторая нейросеть только в режиме «Максимум»*)
   - Репозиторий: [xiph/rnnoise](https://github.com/xiph/rnnoise) (Jean-Marc Valin / Xiph.Org Foundation)
   - Лицензия: **BSD 3-Clause License**

3. **Microsoft ONNX Runtime** (`Microsoft.ML.OnnxRuntime`)
   - Репозиторий: [microsoft/onnxruntime](https://github.com/microsoft/onnxruntime)
   - Лицензия: **MIT License**

4. **VB-Audio Virtual Cable** *(не входит в архив исходников; скачивается напрямую с официального сайта разработчика при первом запуске)*
   - Официальный сайт: [https://vb-audio.com/Cable/](https://vb-audio.com/Cable/)
