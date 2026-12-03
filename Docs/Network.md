# Cooperativo online por código

Los cinco contratos ofrecen **Cooperativo online** desde el tablero. El anfitrión selecciona el contrato y pulsa **Crear sala**. En el briefing de la sala, pulsa **Copiar código** y comparte el código completo. Cada invitado abre **Cooperativo online**, pega el código y pulsa **Unirse**. El número inicial del código lleva al invitado al contrato del anfitrión, aunque haya abierto el formulario desde otro capítulo.

Las salas usan Unity Relay sobre DTLS, con autenticación anónima de Unity Gaming Services. Para compilar y operar este flujo, el proyecto de Unity debe estar vinculado y tener disponibles Authentication y Relay en el Dashboard. Los jugadores necesitan Internet y un ejecutable del mismo proyecto y versión. El código tiene validez mientras el anfitrión permanezca en la sala. El anfitrión ejecuta la misión y Relay transporta la comunicación entre el equipo. [Documentación de Unity Relay](https://docs.unity.com/relay/relay-servers)

1. Se admiten hasta cuatro agentes. Los invitados pulsan **Estoy listo** y el anfitrión pulsa **Iniciar misión**.
2. Cada agente puede cargar una pieza. Pulsa **E** mirando el objetivo y luego **E** en el terminal para depositarla. **G** devuelve la carga al origen.
3. Sigue las reglas de extracción de cada contrato. En el banco, dos agentes distintos confirman la bóveda dentro de diez segundos si hay al menos dos conectados. Con el expediente asegurado, un solo agente puede cerrar la extracción.
4. **Esc** abre el menú del agente mientras el equipo sigue jugando. **Cerrar sesión** termina la conexión local y **Volver** abre el briefing individual.

La patrulla, la alarma, el reloj, los depósitos y el resultado se sincronizan. El anfitrión devuelve la carga a su punto original si el portador sale.

Desde la integración de seguridad del 12 de noviembre, los guardias investigan, buscan y persiguen; pueden causar daño al alcance. Alarma máxima activa 60 segundos de evacuación de emergencia. Un derribado pierde control y devuelve la carga al origen. Acércate a menos de 2,4 m y **mantén F tres segundos**, sin paredes de por medio, para reanimar a un compañero antes de agotar su sangrado. Soltar o perder condiciones interrumpe la acción. Todo el equipo derribado pierde la misión; en una sala de un agente F permite una sola recuperación propia. [Reglas completas](SecuritySystems.md).

**Q** usa un pulso defensivo: tres cargas, alcance de 3 m, recarga de 6 s y aturdimiento de 5 s. Requiere un guardia visible en la mira; fallos no consumen. Cada impacto eleva la alarma. Alarma 3 permite hasta dos refuerzos a los 5/15 s si existen entradas seguras. El host calcula sus rutas y replica enemigos, aturdimiento y contadores; el cliente no crea refuerzos. La navegación se actualiza al cambiar las puertas.

## Laboratorio de red

El editor puede abrir `Heist_NetworkLab` para probar el flujo de transporte de forma independiente. **E** recoge y deposita, **H** prueba daño en el agente propio y **F** solicita reanimar a un compañero cercano.

Los comandos **Operation Heist → Red → Generar laboratorio LAN** y **Generar depósito cooperativo** reemplazan sus escenas generadas. El depósito cooperativo se deriva del depósito local guardado y conserva su geometría original. Conserva una copia de cualquier ajuste manual antes de regenerar.

## Regresión local con dos procesos

La prueba `OperationHeist.Tests.CoopDepotLanTests.TwoInstancesCompleteDepot` se ejecuta en dos copias del proyecto con rutas absolutas completas. En ambas usa `-batchmode -nographics -runTests -testPlatform PlayMode -testFilter` con el nombre de la prueba y resultados XML distintos. Usa `OH_COOP_TEST_ROLE=host` en una y `OH_COOP_TEST_ROLE=client` en la otra. `OH_COOP_TEST_SYNC` apunta en ambas a la misma carpeta vacía para coordinar las etapas. El tráfico de juego pasa por Unity Transport en loopback.

La prueba recorre la entrada desde el briefing, verifica posición y giro remotos, ejecuta la recogida disputada y los tres depósitos, exige que el equipo esté reunido para evacuar y comprueba el retorno al modo local. Automatiza la posición y las acciones para que la corrida sea reproducible sin foco físico. Consulta el [contrato de red](NetworkContract.md) para los límites de autoridad.

Resultados de la corrida en loopback: [anfitrión 51/51](QA/Coop-Host-PlayMode.xml) y [cliente 1/1](QA/Coop-Client-PlayMode.xml).

Esos XML son históricos. Para comprobar la seguridad actual, ejecutar `OperationHeist.Tests.SecurityCoopTests` en ambos procesos con los mismos parámetros de rol/carpeta y una carpeta nueva. La prueba alterna víctima y médico entre depósito y banco. Consultar Progress para los resultados nuevos.

Para navegación/refuerzos/defensa, usar `OperationHeist.Tests.TacticalCoopTests` con dos roles y carpeta nueva. El caso recorre ambos contratos, prueba desvío por una pared controlada, pulsos desde cliente y anfitrión, rechazos, refuerzos replicados y cierre de sala. Las pruebas individuales están en `TacticalSystemsTests`. Los resultados finales de esta etapa se documentan en QA/Tactical-Validation.md.
