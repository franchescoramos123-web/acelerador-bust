# Especificación — Acelerador Bust

## 1. Propósito
Aplicación de escritorio para Windows que permite a jugadores gamers seleccionar un juego específico, activar un modo de prioridad del sistema (**Modo Boost**) para que corra lo más fluido posible y mantener la sesión enfocada únicamente en ese juego, restaurando la configuración previa del equipo al terminar.

> **Nota técnica de alcance:** Una aplicación externa no modifica ni re-renderiza el motor gráfico 3D interno de un juego; la fluidez se logra priorizando el proceso del juego en CPU y activando el plan de energía de máximo rendimiento en Windows, reduciendo la competencia de recursos del sistema.

## 2. Usuarios
- **Jugador gamer en Windows (usuario final):** Quiere elegir rápidamente el juego que va a jugar, activar el boost con un clic y jugar concentrado en esa única selección sin ajustar manualmente el Administrador de tareas ni las opciones de energía.

## 3. Alcance inicial (v1)

### Incluido en v1
1. **Selección de juego:**
   - Seleccionar un ejecutable (`.exe`) desde el equipo y guardarlo en una lista local de juegos (con nombre y ruta).
   - Seleccionar un único juego activo por sesión para centrar el uso en esa partida.
2. **Modo Boost en Windows:**
   - Al iniciar el boost sobre el juego elegido:
     - Lanza el `.exe` seleccionado (o detecta su proceso si ya está en ejecución).
     - Eleva la prioridad del proceso del juego a **Alta** (`HIGH_PRIORITY_CLASS`, nunca *Tiempo real* para evitar bloquear el sistema).
     - Guarda el GUID del plan de energía activo en Windows y activa el plan de rendimiento disponible (detectando automáticamente planes como `Alto rendimiento`, `High performance`, `Máximo rendimiento` o `Legion Performance Mode`, o el plan elegido por el usuario).
3. **Vista de sesión enfocada y restauración:**
   - Muestra únicamente el juego seleccionado, su estado (`Inactivo`, `Boost activo`, `Error de permisos`, `Finalizado`) y un botón para detener el boost.
   - Al cerrarse el juego o al pulsar **Detener Boost**, restaura el plan de energía original de Windows (y baja la prioridad a `Normal` si el proceso sigue abierto).

### Queda para después (fuera de v1)
- **Modo Concentración extendido:** silenciar notificaciones de Windows (*No molestar*) y cerrar o pausar aplicaciones distractoras elegidas por el usuario (navegador, Discord, etc.).
- **Monitor en vivo / overlay:** métricas en tiempo real de CPU, RAM y FPS sobre el juego.
- **Limpieza automática de caché/temporales** antes de lanzar el juego.
- **Detección automática de bibliotecas** (Steam, Epic Games, Xbox, Riot).
- **Empaquetado en instalador** (`.exe` / `.msi`).

## 4. Tecnología confirmada
- **Plataforma:** Windows 10 / Windows 11.
- **Stack confirmado:** **C# (.NET 8 `net8.0-windows`) + WebView2 (HTML, CSS y JavaScript)**:
  - **Interfaz visual (VS Code):** HTML5 + CSS3 + JavaScript moderno cargados dentro de `WebView2`.
  - **Motor nativo en Windows:** C# (.NET 8) usando `System.Diagnostics.Process` (`ProcessPriorityClass.High`), `powercfg` para listar/cambiar/restaurar planes de energía, diálogo nativo de Windows para elegir `.exe`, y archivo local JSON (`juegos.json`) para guardar la lista de juegos.
  - **Pruebas automatizadas:** Proyecto de pruebas en xUnit (`dotnet test`) para validar reglas de negocio, validación de `.exe`, parseo de `powercfg` y flujo de restauración.

## 5. Flujo principal (Entrada → Proceso → Salida)
1. **Entrada:** El jugador agrega o elige un juego (`.exe`) de su lista y pulsa **Iniciar Boost**.
2. **Proceso:**
   - La app valida que la ruta del `.exe` exista y sea un ejecutable válido.
   - Registra el plan de energía actual de Windows y cambia al plan de rendimiento detectado (o seleccionado).
   - Inicia el proceso del juego (o ubica el proceso en ejecución con ese `.exe`) y aplica prioridad **Alta**.
   - Pasa a la vista enfocada de sesión activa monitoreando si el proceso sigue abierto.
3. **Salida:**
   - El juego corre con prioridad alta y energía en alto rendimiento; la pantalla de la app muestra la sesión activa de ese único juego.
   - Cuando el proceso termina o el jugador pulsa **Detener Boost**, la app restaura el plan de energía original y vuelve al estado listo.

## 6. Reglas de negocio
- **R1 — Un solo juego activo a la vez:** No se puede activar el boost en dos juegos simultáneamente.
- **R2 — Prioridad segura:** El máximo nivel permitido es `Alta` (`HIGH_PRIORITY_CLASS`). Está prohibido aplicar `REALTIME_PRIORITY_CLASS`.
- **R3 — Restauración obligatoria del plan de energía:** Todo cambio de plan de energía debe guardar el GUID previo antes de aplicarse y restaurarlo al finalizar el juego, al detener manualmente el boost o al cerrar la app de forma normal.
- **R4 — Validación de ejecutable:** Solo se aceptan archivos existentes con extensión `.exe` y ruta no vacía. No se permiten rutas duplicadas en la lista guardada.
- **R5 — Manejo explícito de permisos y anti-cheat:** Si Windows rechaza cambiar la prioridad de un proceso protegido (por ejemplo con sistema anti-cheat o permisos de administrador insuficientes), la app no debe colapsar; debe informar el motivo exacto y continuar sin romper el estado ni dejar el plan de energía sin restaurar.
- **R6 — Plan de energía disponible y respaldo:** La app lee los planes reales mediante `powercfg /list` y prioriza automáticamente uno de rendimiento (`Legion Performance Mode`, `Alto rendimiento`, `High performance`, `Máximo rendimiento`, `Ultimate Performance`), permitiendo elegir otro plan disponible. Si el equipo no tiene ninguno de rendimiento visible (por ejemplo laptops con *Modern Standby* restringido), la app debe informarlo sin fallar y mantener el resto del boost (prioridad de proceso).

## 7. Supuestos y pendientes de decisión
- **Supuesto 1:** El jugador usa Windows 10 u 11 con WebView2 Runtime instalado (verificado en el equipo actual: `158.0.4370.61`) y permisos estándar de usuario (algunos juegos requieren ejecutar la app como administrador para cambiar la prioridad del proceso).
- **Pendiente 1:** Confirmar en uso si en v1 el jugador prefiere que la app lance el `.exe` directamente, que detecte un juego ya abierto, o ambos (en esta especificación se contemplan ambos casos).

## 8. Criterios de aceptación

| Caso | Entrada o acción | Resultado esperado | Estado |
| --- | --- | --- | --- |
| **Uso normal 1:** Registrar juego válido | Seleccionar archivo existente `C:\Juegos\Ejemplo\juego.exe` (dato de ejemplo) y guardar. | El juego aparece en la lista local y persiste tras reiniciar la app. | Verificado (`GameCatalogTests` + prueba real en Windows con `DummyGame.exe`) |
| **Uso normal 2:** Activar Boost y restaurar al salir | Con el plan de energía inicial `Legion Balance Mode` (o `Equilibrado`), pulsar **Iniciar Boost** sobre el juego válido y luego cerrar el juego. | El juego se inicia (o se detecta), su proceso queda en prioridad `Alta`, el plan pasa al plan de rendimiento detectado (por ejemplo `Legion Performance Mode` o `Alto rendimiento`) y al cerrarse el juego vuelve al plan inicial. | Verificado en Core/Windows (`E2EVerifier` con `DummyGame.exe`; UI pendiente de prueba manual del usuario) |
| **Uso normal 3:** Detener Boost manualmente | Con el boost activo, pulsar **Detener Boost** antes de cerrar el juego. | El plan de energía vuelve al GUID original, la prioridad del proceso regresa a `Normal` (si los permisos lo permiten) y la app muestra estado `Inactivo`. | Verificado en Core/Windows (`E2EVerifier` + `BoostSessionControllerTests`) |
| **Límite 1:** Intentar activar segundo boost | Con un juego en estado `Boost activo`, intentar activar otro juego distinto. | La app bloquea la acción e indica que ya hay un juego activo en sesión. | Verificado (`E2EVerifier` + `BoostSessionControllerTests`) |
| **Límite 2:** Equipo sin plan de rendimiento | Ejecutar **Iniciar Boost** en un equipo Windows donde `powercfg /list` no incluye ningún plan de rendimiento. | La app aplica la prioridad `Alta` al proceso, muestra un aviso claro de que no hay plan de rendimiento disponible y no falla ni corrompe la sesión. | Verificado en pruebas unitarias con simulador (`PowerPlanManagerTests` / `BoostSessionControllerTests`) |
| **Límite 3:** Proceso protegido por permisos/anti-cheat | Activar boost sobre un `.exe` cuyo proceso devuelve error de acceso denegado al cambiar prioridad. | La app captura el error, muestra el aviso de permisos insuficientes/protección del juego y permite restaurar el plan de energía correctamente al detener. | Verificado en pruebas unitarias con simulador (`BoostSessionControllerTests`) |
| **Entrada inválida 1:** Ruta inexistente | Intentar guardar o activar boost con `C:\NoExiste\juego.exe`. | La app rechaza la entrada con mensaje claro y no guarda ni inicia el boost. | Verificado (`GameCatalogTests` + `E2EVerifier`) |
| **Entrada inválida 2:** Archivo que no es `.exe` | Intentar agregar `C:\Docs\notas.txt`. | La app rechaza el archivo indicando que solo admite ejecutables `.exe`. | Verificado (`GameCatalogTests` + `E2EVerifier`) |
| **Entrada inválida 3:** Juego duplicado | Intentar agregar nuevamente una ruta `.exe` ya registrada en la lista. | La app evita el duplicado e informa que el juego ya existe en la lista. | Verificado (`GameCatalogTests` + `E2EVerifier`) |
