# Acelerador Bust

Aplicación de escritorio para Windows que prioriza un juego seleccionado y permite concentrarse en una única sesión. Usa C#/.NET 8, Windows Forms y WebView2; la interfaz se carga desde archivos HTML, CSS y JavaScript locales.

## Funciones
- Guarda juegos `.exe` en el catálogo local y evita rutas duplicadas.
- Inicia el juego o se adjunta a un proceso ya abierto, y solicita prioridad **Alta** (nunca `RealTime`).
- Detecta planes de energía disponibles, activa un plan de rendimiento y restaura el GUID previo al detener el Boost o al terminar el juego.
- Maneja errores de permisos y muestra una advertencia con el enlace oficial si falta WebView2 Runtime.

## Publicar para Windows x64

En un equipo de desarrollo con el **SDK de .NET 8** instalado, ejecuta:

```powershell
.\publicar.cmd
```

El script publica en `publish\win-x64`, copia el lanzador y genera `publish\AceleradorBust-win-x64.zip`. La carpeta publicada incluye el runtime de .NET: el equipo destino **no necesita instalar .NET 8**. Distribuye el ZIP completo y extrae todos sus archivos antes de abrir `Abrir Acelerador Bust.cmd` o `AceleradorBust.exe`.

**Requisito independiente:** Microsoft Edge **WebView2 Evergreen Runtime** debe estar disponible en el equipo destino. No se incluye en el paquete. Si falta, la aplicación explica cómo instalarlo y muestra la página oficial: <https://developer.microsoft.com/microsoft-edge/webview2/>.

La publicación está configurada para `win-x64`. La aplicación se ejecuta como usuario actual (`asInvoker`), sin pedir elevación por defecto; algunos juegos protegidos pueden requerir permisos adicionales para cambiar prioridad.

## Compilar y probar

Requiere Windows 10/11 y el SDK de .NET 8.

```powershell
dotnet build .\AceleradorBust.sln
dotnet test .\AceleradorBust.sln
dotnet publish .\src\AceleradorBust.App\AceleradorBust.App.csproj -p:PublishProfile=win-x64
```

## Crear un GitHub Release

1. Ejecuta `publicar.cmd` y revisa `publish\AceleradorBust-win-x64.zip`.
2. En GitHub, abre **Releases** y crea un borrador de release con la versión correspondiente.
3. Adjunta el ZIP completo como archivo binario, publica las notas de versión y verifica que el enlace del asset descargue correctamente.
4. No subas solo el `.exe`: el paquete incluye dependencias del runtime y recursos de interfaz.

## Rutas de datos y recursos

- Los recursos web se publican junto al ejecutable en `ui\`; la aplicación resuelve esa ruta desde su propia carpeta.
- El catálogo y los datos de usuario de WebView2 se guardan bajo `%LOCALAPPDATA%\AceleradorBust`.
- Usa [CHECKLIST-PC-LIMPIA.md](CHECKLIST-PC-LIMPIA.md) para la validación manual en otro equipo antes del primer Release.

## Estructura

- `src\AceleradorBust.Core\`: reglas del catálogo, energía y sesiones.
- `src\AceleradorBust.App\`: host Windows Forms/WebView2 y recursos de interfaz.
- `tests\AceleradorBust.Tests\`: pruebas unitarias xUnit.
