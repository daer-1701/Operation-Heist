# Ampliación de campaña — 3 de diciembre de 2026

## Editor y regresión

Unity 6000.5.6f1 recuperó una licencia válida y completó la importación en una copia aislada. La regresión con Direct3D 11 aprobó 77 casos, con cero fallos y cinco omitidos que requieren dos procesos. [Resultados de Play Mode](PlayMode.xml)

La prueba de las rutas comprueba por colisión las dos bocas y el suelo de cada ampliación en las diez variantes. En museo, Blackout y el final verifica que la compuerta lateral bloquea el paso antes del primer objetivo y lo libera al cumplirlo. Los recorridos de los tres contratos comprueban el registro opcional en individual y en una sala de un agente, sin sustituir el botín de extracción. La prueba de perfil comprueba que el pago del registro se acredita una sola vez.

## Interfaz

Se inspeccionaron el [briefing del depósito a 720p](Campaign-Depot-Briefing-720.png) y [la pantalla de extracción a 1080p](Campaign-Depot-Result-1080.png), renderizados por Unity. El HUD LAN se oculta cuando su escena deja de estar activa. La limpieza de las sesiones del test evita arrastrar gestores a la siguiente escena.

## Alcance

Las pruebas usan posiciones controladas y raycasts. Quedan recorridos manuales completos, escucha y balance de la mezcla, cuatro agentes en PCs distintos, latencia y rendimiento. El juego conserva conexión LAN por IP. La conexión por código y las pruebas entre equipos siguen pendientes.

## Blackout con anfitrión e invitado

Un caso aprobado por proceso, con dos instancias en el mismo PC. Los dos agentes participaron en los controles. El anfitrión confirmó alcance y visibilidad antes de que el invitado recuperara el registro opcional. Ambos recibieron la actualización del registro, completaron el botín obligatorio y confirmaron la victoria. [Anfitrión](Blackout-host.xml) · [Invitado](Blackout-client.xml)

## Build Windows x64

Unity generó el Player con las diez escenas de campaña. El proceso arrancó desde la carpeta de entrega sin gráficos y cargó la escena inicial. El ZIP contiene 219 archivos comparados por SHA-256 con el build y excluye los símbolos Burst. Se verificó que la DLL de gameplay cambia respecto a noviembre.

[Descargar build](../../../Builds/OperationHeist-Windows-x64-2026-12-03.zip). SHA-256 del ZIP: CB05CF4A1C82687C31A9C05DB52C2529C608330EC96179743874B5E318F99F92. La prueba de arranque usa el corte LAN de esta ampliación, anterior a la integración independiente de Relay.
