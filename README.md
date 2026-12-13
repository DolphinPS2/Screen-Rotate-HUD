<p align="center"><img src="banner_hud_v2.png" width="100%" alt="НеоКруг / NeoKrug HUD Banner" /></p>

<h1 align="center">НеоКруг — Поворот экрана | NeoKrug — Screen Rotate HUD</h1>

<p align="center">
  <a href="https://github.com/DolphinPS2/Screen-Rotate-HUD/releases/download/v3.4.3/NeoKrug_Setup_v3.4.3.exe"><img src="https://img.shields.io/badge/Download-Windows-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Download Windows"/></a>
  <a href="https://github.com/DolphinPS2/Screen-Rotate-HUD/releases/tag/v3.4.3#user-content-assets-list"><img src="https://img.shields.io/badge/All-Releases-2ea44f?style=for-the-badge&logo=github&logoColor=white" alt="All Releases"/></a>
</p>

<p align="center">
  <b>Футуристичный неоновый контроллер ориентации дисплеев, умной адаптации осей мыши и панели задач для Windows 10 / Windows 11.</b><br/>
  <i>A futuristic neon glass HUD controller for instant screen rotation, smart mouse axis compensation, and Windows 11 taskbar positioning.</i>
</p>

---

## 🇷🇺 О проекте: Когда экран меняет гравитацию, но рука остаётся свободной

Обычные утилиты поворота экрана живут в прошлом веке: они прячутся в глубоких меню драйверов, путают мониторы и оставляют пользователя один на один с самой раздражающей проблемой — **когда монитор перевёрнут на 90°, 180° или 270°, курсор мыши начинает жить в зазеркалье**, и приходится буквально переворачивать мышку в руке, чтобы попасть в нужную кнопку.

**«НеоКруг» (NeoKrug HUD)** создан как голографический прибор на стыке эстетики «Матрицы» и точной системной инженерии. Он появляется точно по центру активного экрана с учётом его DPI, мягко светится неоновыми дугами и берёт управление физикой пространства на себя.

### Главные главы «НеоКруга»

1. **Умная физика мыши — курсор, который понимает вашу руку**
   - Внутри «НеоКруга» работает выделенный высокоприоритетный фоновый поток (`MouseAxisCompensationThread`), полностью изолированный от отрисовки интерфейса.
   - Как только экран поворачивается на `90°`, `180°` или `270°`, программа в реальном времени пересчитывает вектор движения мыши через обратную матрицу поворота. Вы двигаете рукой вверх по столу — и курсор идёт вверх по перевёрнутому экрану. **Никакого зазеркалья, никаких рывков и никакой необходимости крутить мышку в руке.**
   - Курсор бесшовно пересекает границы между мониторами с разной ориентацией и остаётся ровно под пальцем после каждого клика поворота.
   - **Аппаратный предохранитель (Bypass):** зажмите любую клавишу-модификатор (`Shift`, `Ctrl`, `Alt` или `Win`), и компенсация мгновенно уступит место нативному драйверу Windows.

2. **Живой неоновый круг и компас верха (`0°`, `90°`, `180°`, `270°`)**
   - Клик по левой полусфере вращает дисплей против часовой стрелки, клик по правой — по часовой.
   - Дуговые стрелки заранее подсказывают цветом, какой режим ждёт вас при нажатии: матричный лайм (`0° ↑`), ультра-синий (`90° ←`), неоновый малиновый (`180° ↓`) или электрик-жёлтый (`270° →`).
   - Центральная стрелка-компас всегда указывает на физический верх матрицы вашего монитора.

3. **Мультимониторное кольцо с прямым чтением EDID**
   - Программа напрямую расшифровывает бинарный блок **EDID** из реестра Windows и выводит настоящие имена подключённых дисплеев (`MI`, `BENQ` и др.) на контрастных неоновых бейджах.
   - Переключение активного монитора происходит в один клик по внешнему кольцу или клавишей `Tab`.

4. **Пульт новой панели задач Windows 11 (по правому клику)**
   - Правый клик мыши открывает режим управления оболочкой: по четырём сторонам экрана вспыхивают **4 неоновых стеклянных дока** (верх, низ, лево, право), каждый из которых разделён на две секции выравнивания значков (`Слева` или `По центру`). Панель задач перелетает на выбранный край мгновенно и без перезапуска `explorer.exe`.
   - По центру вспыхивает красно-голубой неоновый обод: красный сектор завершает работу, голубой возвращает к вращению экрана.

### Горячие клавиши и CLI

| Клавиша / Команда | Действие |
| :--- | :--- |
| **`←` / `→`** | Поворот активного экрана на `90°` влево / вправо |
| **`↑`** | Мгновенный возврат в стандартную ориентацию `0°` |
| **`↓`** | Быстрый переворот на `180°` и обратно |
| **`Tab`** | Переключение между подключёнными мониторами |
| **`Esc`** | Мгновенный выход из программы |
| **`F12`** | Экстренный сброс всех мониторов в `0°` и выход |
| **`NeoKrug.exe 0 / 90 / 180 / 270`** | Запуск из командной строки с мгновенным поворотом без GUI |

---

## 🇬🇧 English: When the Screen Changes Gravity, Your Hand Stays Free

Traditional screen rotation tools belong to the past: they hide deep inside driver menus, confuse multi-monitor setups, and leave you with the most frustrating issue of all — **once a monitor is rotated by 90°, 180°, or 270°, the mouse cursor enters a mirror world**, forcing you to physically twist the mouse in your hand just to click a button.

**NeoKrug (Screen Rotate HUD)** was crafted as a holographic instrument blending *The Matrix*-inspired neon aesthetics with precision Windows engineering. It spawns dead-center on your active display (with full per-monitor DPI awareness) and takes care of spatial physics automatically.

### Key Chapters of NeoKrug

1. **Smart Mouse Physics — A Cursor That Understands Your Hand**
   - Powered by a dedicated high-priority background thread (`MouseAxisCompensationThread`) completely isolated from UI rendering.
   - Whenever a display is rotated (`90°`, `180°`, or `270°`), NeoKrug applies an inverse rotation matrix to mouse deltas in real time. Move your hand up on your desk, and the cursor moves up on the rotated screen. **Zero jitter, zero mirror confusion, no twisting your mouse.**
   - Seamless cross-monitor transitions between normal and rotated displays, keeping the cursor anchored right where you clicked.
   - **Hardware Bypass:** Hold `Shift`, `Ctrl`, `Alt`, or `Win` at any moment to temporarily pass raw input directly to Windows.

2. **Living Neon HUD & Top-Edge Compass (`0°`, `90°`, `180°`, `270°`)**
   - Click the left hemisphere to rotate counter-clockwise, or the right hemisphere to rotate clockwise.
   - Dual curved preview arrows glow in the exact color of the upcoming orientation: Matrix Lime (`0° ↑`), Ultra Blue (`90° ←`), Neon Magenta (`180° ↓`), or Electric Yellow (`270° →`).
   - The central compass arrow always points toward the physical top edge of the monitor panel.

3. **Multi-Monitor Ring with Native EDID Parsing**
   - Decodes raw binary **EDID** descriptors directly from the Windows Registry to display real monitor model names (`MI`, `BENQ`, etc.) on high-contrast neon badges.
   - Switch active displays with a single click on the outer ring or by pressing `Tab`.

4. **Windows 11 Taskbar Positioner (Right-Click Menu)**
   - Right-clicking opens the shell control mode: **4 neon glass docks** appear around the perimeter (Top, Bottom, Left, Right), each split into two icon alignment zones (`Left` or `Center`). Move the Windows 11 taskbar to any screen edge instantaneously without restarting `explorer.exe`.
   - A red-and-blue neon rim lets you exit cleanly (Red) or return to screen rotation (Blue).

### Hotkeys & CLI

| Key / Command | Action |
| :--- | :--- |
| **`←` / `→`** | Rotate active display `90°` counter-clockwise / clockwise |
| **`↑`** | Instant reset to standard `0°` landscape orientation |
| **`↓`** | Quick toggle between `180°` upside-down and `0°` |
| **`Tab`** | Switch between connected monitors |
| **`Esc`** | Instant exit |
| **`F12`** | Emergency reset of all displays to `0°` and exit |
| **`NeoKrug.exe 0 / 90 / 180 / 270`** | Headless CLI mode for instant rotation without GUI |

---

## Скачать и запустить | Download & Run
1. Скачайте автономный файл **`NeoKrug.exe`** во вкладке [**Releases**](https://github.com/DolphinPS2/Screen-Rotate-HUD/releases/tag/v3.4.3#user-content-assets-list) (установка .NET не требуется).
2. Download the standalone **`NeoKrug.exe`** from [**Releases**](https://github.com/DolphinPS2/Screen-Rotate-HUD/releases/tag/v3.4.3#user-content-assets-list) — no .NET runtime installation required.






### 5. Иконка в системном трее (v3.4.0)
- Прозрачный значок **«НеоКруг»** рядом с часами: левый клик мгновенно вызывает или сворачивает неоновый круг, правый клик открывает быстрое меню поворотов ( °, 90°, 180°, 270°) и экстренного сброса всех мониторов.
