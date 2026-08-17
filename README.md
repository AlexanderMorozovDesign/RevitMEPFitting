# RevitMEPFitting

[English](#english) | [Русский](#русский)

---

## English

**RevitMEPFitting** is a Grasshopper plugin for Autodesk Revit (running through [Rhino.Inside.Revit](https://www.rhino3d.com/inside/revit/)) that creates **MEP elements** — pipes, ducts and the fittings between them (elbow, tee, cross, transition, union) — in a Revit document directly from Grasshopper.

Inspired by the workflow shown in [Create MEP Pipes with Rhino.Inside.Revit](https://www.youtube.com/watch?v=8Fwczhnt15c) and structured after the RevitRebar example project.

### The components

All components live on the Grasshopper tab **RevitMEP**.

#### Panel **Elements**

| Component | Nick | Description |
|---|---|---|
| **Add Pipe** | `Pipe` | Creates a pipe from a line-like curve |
| **Add Duct** | `Duct` | Creates a duct from a line-like curve |

**Add Pipe inputs**

| Name | Nick | Description |
|---|---|---|
| Curve | `C` | Pipe axis (straight line; for a curved axis the end points are used) |
| Type | `T` | *(optional)* Pipe Type; defaults to the first Pipe Type in the document |
| System Type | `S` | *(optional)* Piping System Type; defaults to the first one in the document |
| Level | `L` | *(optional)* Reference level; defaults to the level nearest to the curve start |
| Diameter | `D` | *(optional)* Diameter in **millimeters**; defaults to the type default |

**Add Duct inputs**: same as Add Pipe plus optional `Width` / `Height` (rectangular ducts, in millimeters).

#### Panel **Fittings**

Each fitting component takes 2–4 already created MEP curves (pipes, ducts, cable trays, conduits), finds their **free end connectors** closest to the common junction and creates the fitting between them using the routing preferences of the elements.

| Component | Nick | Inputs | Revit API call |
|---|---|---|---|
| **Add Elbow Fitting** | `Elbow` | Element A, Element B | `NewElbowFitting` |
| **Add Tee Fitting** | `Tee` | Element A, Element B (main run), Branch | `NewTeeFitting` |
| **Add Cross Fitting** | `Cross` | Element A, Element B (main run), Branch A, Branch B | `NewCrossFitting` |
| **Add Transition Fitting** | `Transition` | Element A, Element B | `NewTransitionFitting` |
| **Add Union Fitting** | `Union` | Element A, Element B | `NewUnionFitting` |

All components use Rhino.Inside.Revit **element tracking**: re-running the definition updates the previously created element instead of producing duplicates.

Typical graph: `Line` → **Add Pipe** (per segment) → **Add Elbow Fitting** (per corner, wired to the two adjacent pipes).

### Requirements

- **Autodesk Revit 2026** (retargetable — see `RevitVersion` in `RevitMEPFitting.csproj`)
- **Rhino 8** with **Rhino.Inside.Revit** installed (new installs with the `R8\` assembly layout are supported)
- **.NET 8 SDK** — only needed to build from source

### Installation

Two files must go into `%AppData%\Grasshopper\Libraries`:

| File | Purpose |
|---|---|
| `RevitMEPFitting.gha` | The plugin itself |
| `!RevitMEPFittingLoader.gha` | Companion loader — **required**, see below |

Then start Revit → open a project → Rhino.Inside → Grasshopper. The **RevitMEP** tab appears on the Grasshopper ribbon.

> If you downloaded the files, right-click each one → Properties → **Unblock** before starting Revit.

#### Why two files?

Revit 2026 loads add-ins into **isolated AssemblyLoadContexts** (ALC). When Grasshopper scans plugin assemblies it cannot resolve `RhinoInside.Revit.GH` from its default context, so the plugin would be **silently skipped** — no error, no component. `!RevitMEPFittingLoader.gha` starts first (the leading `!` makes it alphabetically first) and registers an `AssemblyResolve` handler that redirects all `RhinoInside.Revit.*` requests to the copies already loaded by Rhino.Inside.Revit. Both files are required; the plugin will not load without the loader.

### Building from source

```powershell
# main plugin -> bin\Debug\net8.0-windows\RevitMEPFitting.gha
dotnet build RevitMEPFitting.csproj -c Debug

# loader -> loader\bin\Debug\net8.0-windows\RevitMEPFittingLoader.dll
dotnet build loader\loader.csproj -c Debug
```

Deploy:

```powershell
Copy-Item "bin\Debug\net8.0-windows\RevitMEPFitting.gha" "$env:APPDATA\Grasshopper\Libraries\"
Copy-Item "loader\bin\Debug\net8.0-windows\RevitMEPFittingLoader.dll" "$env:APPDATA\Grasshopper\Libraries\!RevitMEPFittingLoader.gha"
```

The Revit API and Grasshopper references come from NuGet (`Nice3point.Revit.Api.RevitAPI`, `Grasshopper`), so no Revit/Rhino install is needed just to compile. The `RhinoInside.Revit.*` assemblies are **not** on NuGet — the build resolves them automatically, first match wins:

1. `lib\RhinoInside.Revit\` next to the `.csproj` (copy the 3 assemblies there for a portable/CI build — see `lib\RhinoInside.Revit\README.txt`);
2. the actual Rhino.Inside.Revit install on the machine (`%ProgramData%`/`%AppData%\Autodesk\Revit\Addins\<year>\RhinoInside.Revit\`, `R8\` subfolder probed first).

To target another Revit year, change `<RevitVersion>` in `RevitMEPFitting.csproj`.

### Repository layout

| Path | Contents |
|---|---|
| `RevitMEPFitting.csproj` | Main plugin project (net8.0-windows) |
| `RevitMEPFitting\Components\` | Add Pipe, Add Duct and the fitting components |
| `RevitMEPFitting\Utils\` | Connector/level/unit helpers, tab registration, debug log |
| `Grasshopper\` | Support/extension code (`Params.TryGetData` etc.) |
| `loader\` | The companion loader project (`RevitMEPFittingLoader`) |
| `lib\RhinoInside.Revit\` | Optional drop-in folder for the RiR assemblies |

---

## Русский

**RevitMEPFitting** — плагин Grasshopper для Autodesk Revit (работает через [Rhino.Inside.Revit](https://www.rhino3d.com/inside/revit/)), который создаёт **MEP-элементы** — трубы, воздуховоды и фитинги между ними (отвод, тройник, крестовина, переход, муфта) — в документе Revit напрямую из Grasshopper.

Сделан по мотивам воркфлоу из видео [Create MEP Pipes with Rhino.Inside.Revit](https://www.youtube.com/watch?v=8Fwczhnt15c) и по образцу проекта RevitRebar.

### Компоненты

Все компоненты находятся на вкладке Grasshopper **RevitMEP**.

#### Панель **Elements**

| Компонент | Ник | Описание |
|---|---|---|
| **Add Pipe** | `Pipe` | Создаёт трубу по прямолинейной кривой |
| **Add Duct** | `Duct` | Создаёт воздуховод по прямолинейной кривой |

**Входы Add Pipe**

| Имя | Ник | Описание |
|---|---|---|
| Curve | `C` | Ось трубы (прямая линия; у криволинейной оси берутся конечные точки) |
| Type | `T` | *(необязательный)* Тип трубы; по умолчанию — первый Pipe Type в документе |
| System Type | `S` | *(необязательный)* Тип системы трубопровода; по умолчанию — первый в документе |
| Level | `L` | *(необязательный)* Уровень; по умолчанию — ближайший к началу кривой |
| Diameter | `D` | *(необязательный)* Диаметр в **миллиметрах**; по умолчанию — из типа |

**Входы Add Duct**: как у Add Pipe, плюс необязательные `Width` / `Height` (прямоугольные воздуховоды, в миллиметрах).

#### Панель **Fittings**

Каждый компонент фитинга принимает 2–4 уже созданных MEP-элемента (трубы, воздуховоды, кабельные лотки, короба), находит их **свободные торцевые коннекторы**, ближайшие к общему узлу, и создаёт между ними фитинг по настройкам трассировки элементов.

| Компонент | Ник | Входы | Вызов Revit API |
|---|---|---|---|
| **Add Elbow Fitting** | `Elbow` | Element A, Element B | `NewElbowFitting` |
| **Add Tee Fitting** | `Tee` | Element A, Element B (магистраль), Branch | `NewTeeFitting` |
| **Add Cross Fitting** | `Cross` | Element A, Element B (магистраль), Branch A, Branch B | `NewCrossFitting` |
| **Add Transition Fitting** | `Transition` | Element A, Element B | `NewTransitionFitting` |
| **Add Union Fitting** | `Union` | Element A, Element B | `NewUnionFitting` |

Все компоненты используют **отслеживание элементов** Rhino.Inside.Revit: при повторном запуске определения обновляется ранее созданный элемент, а не создаётся дубликат.

Типовая схема: `Line` → **Add Pipe** (на каждый сегмент) → **Add Elbow Fitting** (на каждый угол, подключается к двум соседним трубам).

### Требования

- **Autodesk Revit 2026** (можно перенацелить — см. `RevitVersion` в `RevitMEPFitting.csproj`)
- **Rhino 8** с установленным **Rhino.Inside.Revit** (поддерживаются новые установки с раскладкой сборок в `R8\`)
- **.NET 8 SDK** — нужен только для сборки из исходников

### Установка

В папку `%AppData%\Grasshopper\Libraries` нужно положить два файла:

| Файл | Назначение |
|---|---|
| `RevitMEPFitting.gha` | Сам плагин |
| `!RevitMEPFittingLoader.gha` | Загрузчик — **обязателен**, см. ниже |

Затем запустите Revit → откройте проект → Rhino.Inside → Grasshopper. На ленте Grasshopper появится вкладка **RevitMEP**.

> Если файлы были скачаны из интернета, перед запуском Revit щёлкните по каждому правой кнопкой → Свойства → **Разблокировать**.

#### Зачем два файла?

Revit 2026 загружает надстройки в **изолированные AssemblyLoadContext** (ALC). Когда Grasshopper сканирует сборки плагинов, он не может разрешить `RhinoInside.Revit.GH` из своего контекста по умолчанию, и плагин **молча пропускается** — без ошибки и без компонента. `!RevitMEPFittingLoader.gha` загружается первым (ведущий `!` ставит его первым по алфавиту) и регистрирует обработчик `AssemblyResolve`, который перенаправляет все запросы `RhinoInside.Revit.*` на копии, уже загруженные Rhino.Inside.Revit. Нужны оба файла — без загрузчика плагин не загрузится.

### Сборка из исходников

```powershell
# основной плагин -> bin\Debug\net8.0-windows\RevitMEPFitting.gha
dotnet build RevitMEPFitting.csproj -c Debug

# загрузчик -> loader\bin\Debug\net8.0-windows\RevitMEPFittingLoader.dll
dotnet build loader\loader.csproj -c Debug
```

Развёртывание:

```powershell
Copy-Item "bin\Debug\net8.0-windows\RevitMEPFitting.gha" "$env:APPDATA\Grasshopper\Libraries\"
Copy-Item "loader\bin\Debug\net8.0-windows\RevitMEPFittingLoader.dll" "$env:APPDATA\Grasshopper\Libraries\!RevitMEPFittingLoader.gha"
```

Ссылки на Revit API и Grasshopper берутся из NuGet (`Nice3point.Revit.Api.RevitAPI`, `Grasshopper`), поэтому для компиляции не требуется установленный Revit/Rhino. Сборки `RhinoInside.Revit.*` в NuGet **не публикуются** — сборка находит их автоматически, срабатывает первое совпадение:

1. папка `lib\RhinoInside.Revit\` рядом с `.csproj` (скопируйте туда 3 сборки для переносимой/CI-сборки — см. `lib\RhinoInside.Revit\README.txt`);
2. реальная установка Rhino.Inside.Revit на машине (`%ProgramData%`/`%AppData%\Autodesk\Revit\Addins\<год>\RhinoInside.Revit\`, сначала проверяется подпапка `R8\`).

Чтобы собрать под другой год Revit, измените `<RevitVersion>` в `RevitMEPFitting.csproj`.

### Структура репозитория

| Путь | Содержимое |
|---|---|
| `RevitMEPFitting.csproj` | Проект основного плагина (net8.0-windows) |
| `RevitMEPFitting\Components\` | Add Pipe, Add Duct и компоненты фитингов |
| `RevitMEPFitting\Utils\` | Хелперы коннекторов/уровней/единиц, регистрация вкладки, лог |
| `Grasshopper\` | Вспомогательный код и расширения (`Params.TryGetData` и др.) |
| `loader\` | Проект загрузчика (`RevitMEPFittingLoader`) |
| `lib\RhinoInside.Revit\` | Необязательная папка для локальных копий сборок RiR |
