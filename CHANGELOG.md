# SoloVoice AI — Список изменений / Changelog (v1.0.2)

## Русский — Что нового в v1.0.2

### 🆕 Добавлено
- **Выбор типа микрофона (4 профиля акустической калибровки):**
  - **🎧 Гарнитура / Петличка** — отсекает взрывные задувания от дыхания у рта (105 Гц), возвращает голосу тёплый грудной низ и сглаживает резкую «пластиковую» середину.
  - **🎙 Конденсаторный** — убирает низкий гул стола и комнатное эхо, а мягкий де-эссер аккуратно сдерживает звонкие свистящие звуки («с», «ц», «ш»).
  - **🎤 Динамический** — прибирает бубнеж вблизи капсюля (эффект близости) и раскрывает верхние частоты для чёткой, разборчивой дикции.
  - **💻 Ноутбук / Веб-камера** — срезает гул корпуса и кулеров (120 Гц), убирает эффект «бочки» на расстоянии и усиливает тихую речь.
- **Подробные текстовые пояснения ко всем настройкам:** под каждым пресетом, типом микрофона, ползунком и переключателем добавлены понятные описания работы параметра (включая *Выравнивание громкости Auto Gain* и *Выравнивание голоса и тембра*).
- **Автоматическое онлайн-обновление через GitHub Releases:** при каждом запуске приложение автоматически проверяет выход новой версии в репозитории `YulianSer/SoloVoice-AI`. Если найден свежий релиз, `SoloVoice_AI_Setup.exe` автоматически скачивается в фоне с индикатором загрузки, тихо обновляет файлы программы за пару секунд и перезапускает обновлённое приложение без потери голосового профиля и настроек (также есть кнопка «Позже»).
- **Умный режим обновления в `SoloVoice_AI_Setup.exe`:** если запустить новый установщик вручную поверх установленной копии, он автоматически открывается в режиме **«Обновление»** и обновляет файлы программы на месте без переустановки с нуля.
- **Новые готовые пресеты модулятора голоса (теперь 12 образов):** добавлены *🎙 Радиоведущий*, *🌸 Высокий голос*, *☎️ Старый телефон* и *👻 Призрак*.

### 🔄 Изменено и улучшено
- **Разделение логики ИИ по режимам шумоподавления:**
  - **«Максимум»:** возвращена связка двух нейросетей (**`VoxLock TSE-BSRNN` + `RNNoise`**) для максимально жёсткого подавления сильного шума и громких разговоров вокруг.
  - **«Сбалансированный» и «Мягкий»:** работают исключительно на основной нейросети целевого голоса **без второго ИИ (`RNNoise`)** — голос звучит максимально естественно, живо и с меньшей задержкой.
- **Проверка микрофона увеличена до 10 секунд:** запись теста «Оригинал / С обработкой» теперь длится полноценные **10 секунд** с обратным отсчётом времени.
- **Модулятор голоса в 1 клик:** убраны громоздкие ручные ползунки эффектов — все 12 пресетов сбалансированы по умолчанию для мгновенного включения.
- **Полная тёмная тема с чисто белым текстом (`#FFFFFF`):** перекрашены контекстное меню иконки в системном трее, чекбоксы, всплывающие подсказки (`ToolTip`), диалоговые окна и заголовки установщика; все подписи сделаны чётким белым цветом.
- **Фиксированный комфортный минимум окна (`1180 × 940`):** окно больше нельзя сжать так, чтобы часть настроек или пояснений скрывалась за границей, при этом сохранена кнопка быстрого сворачивания **«▾ В трей»**.

---

## English — What's New in v1.0.2

### 🆕 Added
- **4 Microphone Calibration Profiles:**
  - **🎧 Headset / Lavalier** — filters close-mic breath plosives (105 Hz), restores warm chest body, and smooths harsh midrange peaks.
  - **🎙 Condenser** — cleans low desk rumble and room boxiness while gently taming bright sibilance (`s`, `sh`).
  - **🎤 Dynamic** — controls close-talk proximity mud and opens up upper frequencies for crisp articulation.
  - **💻 Laptop / Webcam** — cuts chassis fan hum (120 Hz), removes hollow room resonance, and boosts distant speech clarity.
- **Clear In-App Setting Explanations:** Every preset, microphone profile, slider, and toggle (*Target Voice Isolation*, *Auto Gain Volume Leveling*, *Voice & Tone Leveling EQ / De-Esser*, *Silence Cleanup*, *Output Gain*) now includes a clear built-in description.
- **Automatic Online Updates via GitHub Releases:** Checks `YulianSer/SoloVoice-AI` for newer releases on every launch, automatically downloads the latest `SoloVoice_AI_Setup.exe` with live progress, silently updates binaries in-place, and restarts the updated app without losing your voice profile or settings (includes a *Later* option).
- **Smart In-Place Updater (`SoloVoice_AI_Setup.exe`):** When launched manually on a PC where SoloVoice AI is already installed, automatically switches to **Update Mode**, updating application binaries in-place while preserving user data.
- **Expanded One-Click Voice Changer (12 Presets):** Added *🎙 Radio Broadcaster*, *🌸 High Voice*, *☎️ Vintage Phone*, and *👻 Haunting Ghost*.

### 🔄 Changed & Improved
- **Dual-AI vs. Single-AI Mode Separation:**
  - **Maximum Mode:** Uses the full dual-AI pipeline (**`VoxLock TSE-BSRNN` + `RNNoise`**) for extreme suppression of heavy background noise and nearby speech.
  - **Balanced & Gentle Modes:** Run purely on the primary `TSE-BSRNN` model **without `RNNoise`**, preserving natural human vocal warmth and lowering latency by 10 ms.
- **10-Second A/B Microphone Test:** Increased the built-in Original vs. Processed test recorder from 5s to **10 seconds** with a live countdown.
- **Streamlined Voice Changer UI:** Removed manual effect sliders — all 12 voice effects are pre-tuned out of the box for instant one-click switching.
- **Unified Dark Theme with Crisp White Text (`#FFFFFF`):** Styled the system tray right-click menu, checkboxes, tooltips, modal dialogs, and installer title bars in deep dark theme with pure white text.
- **Locked Non-Clipping Minimum Window Size (`1180 × 940`):** Prevents resizing the window small enough to hide settings or text, while keeping the quick **▾ Tray** button in the header bar.
