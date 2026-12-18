# AGENTS.md — Acelerador Bust

## Reglas de trabajo
1. Antes de proponer o editar código, lee [especificacion.md](especificacion.md) y [memory.md](memory.md).
2. Si una tarea cambia el alcance, las reglas de negocio o la tecnología acordada, propón el plan primero y espera confirmación antes de editar.
3. **Cambios por separado:** Trata cada paso como una unidad independiente, pequeña y acotada. No mezcles publicación, UI, manifiesto y refactorizaciones en un mismo bloque; inspecciona el estado actual y conserva los cambios existentes.
4. **Pruebas obligatorias al final de cada paso:** Al terminar cada cambio, ejecuta `dotnet build` y `dotnet test` (o la verificación real aplicable). Comprueba que terminen sin errores antes de empezar el paso siguiente; si fallan, corrige el paso actual o deja el bloqueo documentado.
5. **Memoria siempre actualizada:** Después de validar cada paso, actualiza [memory.md](memory.md) con lo implementado, los comandos y resultados reales observados, lo que sigue pendiente y el próximo paso concreto. Distingue las comprobaciones automatizadas de las pruebas manuales pendientes y nunca marques como verificada una prueba que no se haya ejecutado.

## Tecnología y convenciones del proyecto
- **Plataforma objetivo:** Windows 10 / 11 (aplicación de escritorio).
- **Stack confirmado:** C# (.NET 8 `net8.0-windows`) + WebView2 (interfaz en HTML, CSS y JavaScript en `ui/`), datos locales en JSON (`juegos.json`) y pruebas con xUnit (`dotnet test`).
- **Distribución y compatibilidad:**
  - Publicación autocontenida para `win-x64` (`--self-contained true`) para no depender de que la otra PC tenga .NET 8 instalado.
  - Verificar disponibilidad de WebView2 Runtime al iniciar y mostrar un aviso claro con la descarga oficial si falta.
  - Usar manifiesto `app.manifest` (`asInvoker`, sin exigir admin por defecto) y soporte DPI (`PerMonitorV2`).
- **Seguridad del sistema:**
  - Nunca usar prioridad `REALTIME` en procesos; el máximo permitido es `HIGH_PRIORITY_CLASS`.
  - Guardar siempre el GUID del plan de energía activo antes de modificarlo y garantizar su restauración al detener el boost o cerrar la app.
  - Capturar errores de permisos (`AccessDenied`) sin cerrar abruptamente la aplicación.
- **Idioma:** Interfaz de usuario, mensajes y documentación en español.
