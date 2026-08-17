@echo off
rem One-click build + install for RevitMEPFitting.
rem Builds both projects and copies the outputs into %APPDATA%\Grasshopper\Libraries.
rem Close Revit and Rhino before running (loaded .gha files are locked).

echo.
echo === 1/4 Building RevitMEPFitting ===
dotnet build "D:\Rhinodata\RevitMEPFiting\RevitMEPFitting.csproj" -c Debug || goto :error

echo.
echo === 2/4 Building loader ===
dotnet build "D:\Rhinodata\RevitMEPFiting\loader\loader.csproj" -c Debug || goto :error

echo.
echo === 3/4 Copying to Grasshopper Libraries ===
copy /Y "D:\Rhinodata\RevitMEPFiting\bin\Debug\net8.0-windows\RevitMEPFitting.gha" "%APPDATA%\Grasshopper\Libraries\RevitMEPFitting.gha" || goto :error
copy /Y "D:\Rhinodata\RevitMEPFiting\loader\bin\Debug\net8.0-windows\RevitMEPFittingLoader.dll" "%APPDATA%\Grasshopper\Libraries\!RevitMEPFittingLoader.gha" || goto :error

echo.
echo === 4/4 Installed files ===
dir /b "%APPDATA%\Grasshopper\Libraries\*MEP*"

echo.
echo ============================================================
echo   DONE! Now start Revit 2026 - Rhino.Inside - Grasshopper.
echo   Look for the "RevitMEP" tab (letter "M" when collapsed).
echo ============================================================
pause
exit /b 0

:error
echo.
echo ============================================================
echo   FAILED - see the messages above.
echo ============================================================
pause
exit /b 1
