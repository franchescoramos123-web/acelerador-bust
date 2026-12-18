# Checklist de validación en una PC limpia

**Estado:** pendiente de ejecución manual por el usuario en otro equipo. No se debe marcar nada como verificado antes de realizar la comprobación.

## Preparación

- [ ] Usar un equipo Windows 10/11 x64 distinto del equipo de desarrollo.
- [ ] Descargar `AceleradorBust-win-x64.zip` de la publicación y extraerlo completo a una carpeta local.
- [ ] Comprobar que la carpeta extraída conserva `AceleradorBust.exe`, `Abrir Acelerador Bust.cmd`, `ui\` y los archivos de runtime.
- [ ] Confirmar que no hay instalado .NET 8 Runtime ni SDK; no instalarlos para esta prueba.

## Inicio y dependencias

- [ ] Abrir `Abrir Acelerador Bust.cmd` como usuario estándar y confirmar que inicia sin pedir .NET 8 ni elevación.
- [ ] Confirmar que la ventana y la interfaz cargan correctamente desde la carpeta extraída.
- [ ] Si WebView2 Evergreen Runtime está instalado, confirmar que la interfaz aparece y responde.
- [ ] Si WebView2 no está instalado en un entorno limpio/aislado, confirmar que aparece el aviso en español, incluye el enlace oficial y la aplicación no se cierra con una excepción sin controlar.
- [ ] Tras instalar WebView2 desde el enlace oficial, volver a iniciar la aplicación y confirmar que la interfaz carga.

## Interfaz, recursos y persistencia

- [ ] Confirmar que se muestra la portada y que no hay recursos faltantes.
- [ ] Probar la ventana en escala 100 %, 150 % y 200 %; confirmar que controles y textos siguen legibles y utilizables.
- [ ] Si hay dos monitores con escalas distintas, mover la ventana entre ellos y comprobar que el escalado se adapta.
- [ ] Añadir un ejecutable de prueba, cerrar la aplicación y volver a abrirla; confirmar que el juego permanece en la lista.
- [ ] Confirmar que los datos locales quedan en `%LOCALAPPDATA%\AceleradorBust`.

## Modo Boost y restauración

- [ ] Antes de iniciar, anotar el nombre y GUID del plan de energía activo.
- [ ] Iniciar Boost con un juego de prueba y confirmar el estado, la prioridad Alta y el plan de rendimiento seleccionado, si el equipo tiene uno disponible.
- [ ] Detener Boost manualmente y confirmar que el plan original vuelve a quedar activo y la prioridad regresa a Normal si el proceso continúa abierto.
- [ ] Repetir y cerrar el juego durante la sesión; confirmar que la aplicación restaura el plan original automáticamente.
- [ ] Verificar que nunca se asigna prioridad `RealTime`.
- [ ] Si el juego está protegido y Windows deniega el cambio de prioridad, confirmar que se muestra una advertencia y que se puede detener la sesión y restaurar el plan.
- [ ] Si el equipo no tiene un plan de rendimiento disponible, confirmar que se informa la situación sin impedir el resto de la sesión.

## Resultado

- Fecha y equipo: ______________________________
- Versión de Windows y escala DPI: ______________________________
- Resultado general: [ ] Aprobado  [ ] Fallido
- Incidencias / pasos fallidos: ______________________________
