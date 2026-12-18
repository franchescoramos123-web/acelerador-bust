@echo off
setlocal

set "APP=%~dp0AceleradorBust.exe"
if not exist "%APP%" set "APP=%~dp0publish\win-x64\AceleradorBust.exe"

if not exist "%APP%" (
    echo No se encontro AceleradorBust.exe.
    echo Ejecuta publicar.cmd o extrae el ZIP completo de publicacion.
    pause
    exit /b 1
)

start "" "%APP%"
