Эта папка — локальный кэш сборок Rhino.Inside.Revit для сборки проекта.

ПОЧЕМУ ЭТО НУЖНО
-----------------
Классы, которые использует проект (RhinoInside.Revit.Convert.*,
RhinoInside.Revit.External.*, RhinoInside.Revit.GH.Components.*,
RhinoInside.Revit.GH.Types.*, ElementTrackerComponent и т.д.) находятся
в трёх сборках:

    RhinoInside.Revit.dll
    RhinoInside.Revit.GH.dll
    RhinoInside.Revit.External.dll

McNeel НЕ публикует их на NuGet — они существуют только внутри установленного
плагина Rhino.Inside.Revit. Поэтому их нельзя получить через
<PackageReference>, только скопировать физически.

ЧТО СДЕЛАТЬ
-----------
ВАЖНО: если проект собирается на машине, где Rhino.Inside.Revit 2026 уже
установлен, копировать НИЧЕГО не нужно — .csproj сам находит сборки в
установленном плагине (в т.ч. в новой раскладке с подпапкой R8\).
Эта папка нужна только для сборки на «чистых» машинах (CI и т.п.).

На любой машине, где установлен Rhino.Inside.Revit для нужной версии Revit
(2026), найдите папку:

    %ProgramData%\Autodesk\Revit\Addins\2026\RhinoInside.Revit\R8\

(новые версии плагина кладут сборки в подпапку R8\ — по одной сборке на
мажорную версию Rhino: R8\ для Rhino 8, R9\ для Rhino 9; в старых версиях
плагина файлы лежали прямо в RhinoInside.Revit\ без подпапки; вместо
%ProgramData% может быть %AppData% — зависит от того, как ставился плагин).
Скопируйте оттуда сюда, в эту папку (lib\RhinoInside.Revit\), ровно 3 файла:

    RhinoInside.Revit.dll
    RhinoInside.Revit.GH.gha   (в старых версиях — RhinoInside.Revit.GH.dll;
                                копируйте как есть, переименовывать не нужно,
                                .csproj понимает оба имени)
    RhinoInside.Revit.External.dll

Больше ничего копировать не нужно (RhinoCommon/Grasshopper/GH_IO уже
приходят через NuGet-пакет "Grasshopper" в .csproj).

ПОСЛЕ КОПИРОВАНИЯ
-----------------
Просто пересоберите решение (Rebuild Solution) — .csproj уже настроен на то,
чтобы сначала искать файлы здесь, в lib\RhinoInside.Revit\, и только потом —
в системной папке ProgramData/AppData. Никаких дополнительных правок в
.csproj не требуется.
