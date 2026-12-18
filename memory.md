# Memory — Acelerador Bust

## Estado actual
- **Etapa:** Preparación de publicación autocontenida para Windows; Pasos 0–8 preparados el 18/12/2026. La validación manual en otro equipo sigue pendiente.
- **Código implementado:**
  - `AceleradorBust.sln`
  - `src/AceleradorBust.Core/` (`Models.cs`, `Abstractions.cs`, `GameCatalog.cs`, `PowerPlanManager.cs`, `BoostSessionController.cs`, `WindowsPlatformAdapters.cs`)
  - `src/AceleradorBust.App/` (`AceleradorBust.App.csproj`, `Program.cs`, `BridgeModels.cs`, `MainForm.cs`)
  - `src/AceleradorBust.App/ui/` (`index.html`, `styles.css`, `app.js` y `assets/portada.jpg`)
  - `tests/AceleradorBust.Tests/` (`TestFakes.cs`, `GameCatalogTests.cs`, `PowerPlanManagerTests.cs`, `BoostSessionControllerTests.cs`)
  - `src/AceleradorBust.App/app.ico`, `src/AceleradorBust.App/ui/assets/portada.jpg` y `Acelerador Bust.lnk` existen en el workspace actual.
- **Paso 0:** Se reforzaron las instrucciones en `AGENTS.md` para tratar cada paso por separado, detenerse ante pruebas fallidas y registrar resultados reales en `memory.md`.
- **Pasos 1–3:** Se añadió el perfil `win-x64` autocontenido, `app.manifest` con `asInvoker`, inicio en DPI `PerMonitorV2` por configuración WinForms y aviso con enlace oficial cuando falta WebView2 Runtime. La publicación copió ejecutable, runtime .NET, WebView2Loader e interfaz completa (incluida la portada).
- **Paso 4:** Se confirmó que `PowerPlanManager` consulta y normaliza el GUID activo y usa como respaldo el plan marcado con `*`; el controlador existente ya restaura ese GUID al detener/cerrar la sesión. Se añadieron pruebas unitarias para consulta directa y respaldo, sin reescribir la lógica.
- **Pasos 5–7:** Confirmadas las rutas de interfaz relativas a `AppContext.BaseDirectory` y datos en `%LOCALAPPDATA%`; publicación verificó que los recursos se copian junto al ejecutable. `PerMonitorV2` está configurado en WinForms. Se añadieron `publicar.cmd`, `Abrir Acelerador Bust.cmd`, instrucciones de publicación/releases en `README.md` y exclusión de artefactos generados en `.gitignore`.
- **Paso 8:** Se creó `CHECKLIST-PC-LIMPIA.md` con comprobaciones para equipo sin .NET 8, presencia/ausencia de WebView2, DPI, persistencia y restauración de energía. Esta lista aún no se ha ejecutado en el equipo destino.

## Decisiones confirmadas
- **Nombre de la carpeta/proyecto:** `Acelerador Bust` en `c:\Users\franc\OneDrive\Desktop\Acelerador Bust`.
- **Plataforma y stack:** Aplicación de escritorio para Windows en **C# (.NET 8 `net8.0-windows`) + WebView2** con interfaz en **HTML / CSS / JavaScript** (`src/AceleradorBust.App/ui/`).
- **Alcance v1 (Modo Boost):** Seleccionar un juego (`.exe`), elevar la prioridad del proceso del juego en Windows (máximo `Alta`, nunca `RealTime`) y activar el plan de energía de rendimiento disponible (`Legion Performance Mode`, `Alto rendimiento`, etc., o elegido por el usuario), restaurando el estado previo al terminar.
- **Persistencia local:** Catálogo guardado en `%LOCALAPPDATA%\AceleradorBust\juegos.json`.
- **Nota observada en Windows 11:** `C:\Windows\System32\notepad.exe` actúa como alias de ejecución de Store (su proceso lanzador termina de inmediato tras abrir el proceso UWP), por lo que las pruebas reales de ejecutables estándar deben hacerse contra un `.exe` nativo de escritorio. En Steam (ej. Dota 2), los accesos del escritorio son `.url`; debe elegirse el `.exe` real (`dota2.exe`) o abrir el juego desde Steam y activar Boost para adjuntarse al proceso en ejecución.

## Decisiones pendientes / Hoja de ruta de distribución (Pasos 1–8)
- **Pasos 1–3:** Configurar publicación autocontenida `win-x64`, validar WebView2 Runtime al inicio con aviso amigable si falta, y agregar `app.manifest` (`asInvoker`).
- **Paso 4:** Confirmar detección de planes de energía por GUID con pruebas unitarias adicionales si aplica.
- **Pasos 5–7:** Revisar rutas relativas y escalado DPI (`PerMonitorV2`), crear `publicar.cmd` + lanzador limpio, y preparar `.gitignore`, `README.md` y paquete para Releases.
- **Paso 8:** Verificación manual del usuario en otra PC limpia.
- **Portada, ícono y acceso directo (en progreso — 16/12/2026):**
  - Configurado `<ApplicationIcon>app.ico</ApplicationIcon>` en `src/AceleradorBust.App/AceleradorBust.App.csproj` y `TryAssignWindowIcon()` en `src/AceleradorBust.App/MainForm.cs`.
  - *Pendiente (requiere terminal en el workspace `Acelerador Bust`):* copiar la imagen origen a `src/AceleradorBust.App/ui/assets/portada.jpg`, convertirla a `src/AceleradorBust.App/app.ico` (el `.csproj` requiere que exista `app.ico` para compilar), reemplazar `Abrir Acelerador Bust.cmd` por `Acelerador Bust.lnk` y ejecutar `dotnet build` + `dotnet test`.

## Pruebas ejecutadas
- `dotnet build AceleradorBust.sln` (12/12/2026): **Compilación correcta (0 advertencias, 0 errores)** (previo a los cambios de distribución e ícono).
- `dotnet test AceleradorBust.sln --no-build` (12/12/2026): **14 de 14 pruebas unitarias aprobadas**.
- Prueba real en Windows (`E2EVerifier` contra `WindowsPowerCfgRunner` + `WindowsProcessGateway` con `DummyGame.exe`, 12/12/2026): prioridad `High`, cambio a `Legion Performance Mode` y restauración automática a `Legion Balance Mode` verificados.
- *Pendiente (16/12/2026):* No se ejecutaron `dotnet build` ni `dotnet test` tras editar `AceleradorBust.App.csproj` y `MainForm.cs` porque la sesión seguía abierta en un workspace previo inexistente (`Pagina de Eric`).

## Próximo paso
1. El usuario debe ejecutar `CHECKLIST-PC-LIMPIA.md` en otra PC y reportar resultados antes de considerar verificada la publicación fuera del equipo de desarrollo.

## Registro de cambios recientes
- **18/12/2026 — Paso 0:** `AGENTS.md` reforzado. `dotnet build AceleradorBust.sln`: correcto, 0 advertencias y 0 errores. `dotnet test AceleradorBust.sln --no-build`: 14/14 pruebas aprobadas.
- **18/12/2026 — Pasos 1–3:** `dotnet build AceleradorBust.sln`: correcto, 0 advertencias y 0 errores. `dotnet test AceleradorBust.sln --no-build`: 14/14 aprobadas. `dotnet publish src\AceleradorBust.App\AceleradorBust.App.csproj -p:PublishProfile=win-x64`: correcto; comprobados `AceleradorBust.exe`, `hostfxr.dll`, `WebView2Loader.dll` y `ui\assets\portada.jpg` en `bin\Release\net8.0-windows\win-x64\publish`. La prueba manual en un equipo sin WebView2 sigue pendiente.
- **18/12/2026 — Paso 4:** `dotnet build AceleradorBust.sln`: correcto, 0 advertencias y 0 errores. `dotnet test AceleradorBust.sln --no-build`: 16/16 aprobadas, incluidas las dos pruebas de lectura del GUID activo.
- **18/12/2026 — Pasos 5–7:** `dotnet build AceleradorBust.sln`: correcto, 0 advertencias y 0 errores. `dotnet test AceleradorBust.sln --no-build`: 16/16 aprobadas. `publicar.cmd` generó `publish\AceleradorBust-win-x64.zip` (70,719,980 bytes); se comprobó que contiene el ejecutable, `hostfxr.dll`, el lanzador y `ui\assets\portada.jpg`.
- **18/12/2026 — Paso 8:** `dotnet build AceleradorBust.sln`: correcto, 0 advertencias y 0 errores. `dotnet test AceleradorBust.sln --no-build`: 16/16 aprobadas. Checklist creado; prueba real en otro equipo pendiente y no declarada como verificada.
