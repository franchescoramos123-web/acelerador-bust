@echo off
setlocal
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
    echo No se encontro el SDK de .NET. Instala el SDK 8 para generar la publicacion.
    exit /b 1
)

echo Publicando Acelerador Bust para Windows x64...
dotnet publish "src\AceleradorBust.App\AceleradorBust.App.csproj" -p:PublishProfile=win-x64 -o "publish\win-x64"
if errorlevel 1 goto :publish_failed

copy /Y "Abrir Acelerador Bust.cmd" "publish\win-x64\Abrir Acelerador Bust.cmd" >nul
if errorlevel 1 goto :launcher_failed

powershell -NoProfile -ExecutionPolicy Bypass -Command "Compress-Archive -Path 'publish\win-x64\*' -DestinationPath 'publish\AceleradorBust-win-x64.zip' -Force"
if errorlevel 1 goto :archive_failed

echo.
echo Publicacion lista: publish\AceleradorBust-win-x64.zip
echo Extrae el ZIP completo en el equipo destino. WebView2 Evergreen Runtime sigue siendo necesario.
exit /b 0

:publish_failed
echo Error: fallo la publicacion .NET.
exit /b 1

:launcher_failed
echo Error: no se pudo copiar el lanzador al paquete.
exit /b 1

:archive_failed
echo Error: no se pudo crear el archivo ZIP.
exit /b 1
