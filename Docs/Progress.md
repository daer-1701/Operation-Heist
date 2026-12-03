# Progreso — Operation Heist

[Estado y trabajo pendiente de Operation Heist](Estado_Operation_Heist.docx) reúne el avance estimado frente al GDD.

[Traspaso para retomar el desarrollo](Traspaso_Operation_Heist.docx) recoge la base publicada `093d5a7`, la verificación disponible y una primera tarea propuesta en Banco central. El documento fue revisado en Word el 26 de noviembre de 2026.

Objetivo vigente del usuario: terminar el juego completo de cinco capítulos. Leer este archivo al retomar y consultar FullGamePlan, Architecture y contratos según la tarea. No orientar el desarrollo a una demo ni reactivar recortes históricos.

## Campaña de cinco capítulos — 26 de noviembre de 2026

El tablero conecta los cinco contratos con práctica, campaña individual y acceso a LAN por IP. Se generaron seis escenas nuevas para Sombras del museo, Blackout y El golpe perfecto, con secuencia de controles, dos patrullas, botín y extracción. El anfitrión valida interacciones y replica fases, estados de listo, puertas, vitrinas y luces. El perfil del esquema 2 conserva los desbloqueos del esquema 1 y añade compra y selección de condensador, chaleco o baliza. El depósito enseña movimiento, sigilo y recogida con ayudas contextuales. En el banco, las cámaras se reactivan a los 75 s y un agente puede cerrar la extracción cooperativa con el expediente entregado.

Hay 16 prefabs distintos de CampaignArt referenciados en los capítulos o en el prefab de expediente de producción. Museo usa vitrinas con anclaje Exhibit y pivote Lid, ídolo y tablilla. Blackout monta racks, terminal, armario, indicadores de estado, cartucho y módulo. El final usa consolas, esclusas, pedestal y núcleo. Los contactos de los paneles son cajas independientes alineadas con Contact, y las zonas de botín conservan collider propio. El reemplazo del guardia debe conservar raíz, cápsula, PatrolGuard y los componentes LAN. Quedan por vestir los recorridos y terminar la integración de animación y sonido con la producción del chat de arte.

Regresión con Direct3D 11. Pasaron 75 pruebas Play Mode, con cero fallos y cinco casos omitidos que requieren dos procesos. Se completaron los tres capítulos nuevos en individual y en una sala de un agente. Se revisaron las capturas del tablero a 720p y 1080p. [Evidencia de campaña](QA/Campaign-2026-11-26/README.md)

Se generó y arrancó el ejecutable local en `Builds/Campaign-2026-11-26/OperationHeist.exe`. El informe de estado estima 64 % completado y 36 % pendiente frente al GDD. Sustituye las notas de traspaso, la estimación del 12 de noviembre, el resumen del 24 y dos informes preliminares de Word. El GDD, las guías técnicas y la evidencia de pruebas siguen en el repositorio.

Blackout pasó el ensayo con dos procesos. Anfitrión e invitado operaron los controles, vieron el apagón y extrajeron las dos piezas. Siguiente trabajo de gameplay. Ampliar recorridos, objetivos y botín, integrar progresión cooperativa y salas por código, y validar entre PCs y con cuatro agentes. [Resultados LAN](QA/Campaign-2026-11-26/README.md)

## Hitos anteriores

- 24 de noviembre. Campaña individual en depósito y banco, cuatro roles, dos dificultades y perfil idempotente. Play Mode aprobó 70 pruebas y omitió cuatro de dos procesos. Las tácticas LAN pasaron en ambos contratos por anfitrión y cliente. Arrancó el Player Windows x64 sin gráficos. [QA de campaña](QA/Campaign-2026-11-24) · [Arte original](QA/CampaignArt-2026-11-24/README.md)
- 12 de noviembre. Seguridad, supervivencia, navegación, refuerzos y defensa. El primer caso de aturdimiento LAN quedó pendiente por convergencia de la réplica y se cerró el 24 de noviembre. [QA de seguridad](QA/Security-Validation.md) · [Diagnóstico táctico](QA/Tactical-Validation.md)
- 26 de noviembre, al inicio de la jornada. La auditoría de `c7baf23` encontró dos golpes cortos y el lote de 41 prefabs pendiente de hacer jugable en escenas. Confirmó la malla incorrecta del expediente, ventanas de cámara y diferencia de extracción de equipo. Se resolvieron esos tres puntos durante el montaje de los cinco capítulos.

## Revisión de Hunyuan3D local — 26 de noviembre de 2026

Los cuatro archivos de `Hunyuan3D-2mini-Turbo` coinciden con la revisión oficial `f90a0f7` de Tencent. Los pesos de 3,82 GB pasaron la comparación SHA-256 y se verificó la estructura de 1.329 tensores FP16. Los SHA-256 de la copia en `D:/Hunyuan3D-2mini-Turbo` coinciden para los cuatro archivos. La copia dentro del proyecto aparece como no rastreada y Git no la ignora.

El paquete trae el modelo de geometría desde una imagen. El Python activo carece de PyTorch y no se encontró el entorno en la ruta predeterminada del generador. La revisión fue estática, sin inferencia ni instalación. Para validar la generación, preparar el entorno CPU aislado y usar `GenerateHunyuanCpu.py --weights D:/Hunyuan3D-2mini-Turbo` con una referencia original.

## Producción de personajes y animación — 26 de noviembre de 2026

El chat de arte revisó el GDD, 55 prefabs de producción, 41 de CampaignArt y el trabajo del chat «Analiza el estado completo del juego». En el primer montaje de las seis escenas nuevas se comprobó por GUID el uso de 11 prefabs CampaignArt en las escenas Heist. Se compartieron con el chat de jugabilidad los visuales disponibles que faltaba montar en museo, Blackout y el final. El [inventario de faltantes](ArtProductionPlan.md) cubre los cinco capítulos, la base, los cuatro roles y la animación compartida.

Hunyuan3D 2mini Turbo quedó instalado con PyTorch 2.15.0 CPU. Se verificó Blender 4.5.17 LTS. ImageGen produjo referencias originales para el guardia de depósito y la empleada de banco. La primera inferencia del guardia, con los pesos locales, exportó GLB y OBJ. Se revisaron cuatro vistas y se probó el volumen inicial sobre un rig de 21 huesos. Unity 6000.5.6f1, en un proyecto aislado, importó y reprodujo reposo, observación y marcha, validó el Avatar y comprobó la deformación de los 6.371 vértices del FBX de marcha. [Evidencia y recetas](QA/CampaignArt-2026-11-26/README.md)

La prueba editable está en `D:/ae/OH_ArtProduction_20261126/GuardMesh/DepotGuardRigPreview.blend`. El siguiente paso es reconstruir el rostro y los dedos del guardia, retopologizar articulaciones, preparar UV y materiales, y ajustar pesos y apoyos antes del montaje visual por el chat de jugabilidad. Después se aplica el flujo a la empleada del banco, los agentes y las variantes de guardia. Los prototipos de esta prueba están fuera de Assets.


## Auditoría del juego completo — 3 de diciembre de 2026

Se contrastaron el GDD v2, el plan vigente, las diez escenas habilitadas, los scripts y los XML de QA. El inventario estático cotejó 382 archivos importables con el manifiesto. El ZIP y el ejecutable Windows coinciden por SHA-256 con el corte del 26 de noviembre. La evidencia de ese corte registra 75 Play Mode aprobadas, cinco omitidas y Blackout aprobado con dos procesos. Depósito y banco tienen evidencia anterior con dos procesos. Museo y final tienen evidencia en individual y LAN de un agente. Esta auditoría no repitió Unity ni una partida manual. Se conserva el 64 % del informe como estimación del 26 de noviembre.

El banco ya exige dos agentes distintos para confirmar la bóveda cuando hay más de un conectado, y un agente puede cerrar la extracción con el expediente entregado. Siguen pendientes las dos entradas, el botín adicional y la alternativa individual más lenta. En arte, el prototipo deformable del guardia se validó en un proyecto aislado y sigue fuera de Assets.

Próximo paso propuesto: ampliar Banco central con la segunda entrada, el proceso individual de bóveda y botín opcional. Medir el recorrido en el ejecutable. Después cerrar progresión cooperativa y aceptación entre PCs, incluyendo Museo y el final con varios agentes, desconexiones, cuatro plazas y rendimiento.

## Rutas, interfaz, sonido y campaña LAN — 3 de diciembre de 2026

Unity 6000.5.6f1 volvió a reconocer la licencia y cerró la importación en batch con código 0. El tablero añade el esquema de rutas y su registro opcional. Los cinco mapas ganan un tramo de servicio con dos accesos, cobertura, señales, luces y un registro de 100 créditos base en campaña. En museo, Blackout y el final la compuerta lateral conserva el orden de objetivos. La geometría se monta al cargar individual y LAN. Hay Foley original sintetizado para marcha, carrera, sigilo, paneles, puertas, botín, alarma y ventilación.

En LAN el anfitrión puede habilitar la campaña. Al evacuar transmite el intento, pico de alarma, tiempo y registro opcional. Cada perfil elegible acredita la recompensa una vez. La sala enseña compañeros en pie y conserva sensibilidad, FOV y volumen. La primera regresión descubrió una sesión residual del test de rutas. Se ajustó su limpieza y el HUD LAN se oculta al abandonar su escena. La regresión final pasó 77 casos, con cero fallos y cinco omitidos. Blackout pasó con anfitrión e invitado en dos procesos de un PC, incluido el registro recuperado por el invitado. Inventario verificado: 385 archivos. [Evidencia](QA/Campaign-2026-12-03/README.md)

El HUD LAN queda listo para conectar las acciones de Relay cuando cierre [online-room-code](Tasks/online-room-code.json). Quedan el guardado de equipamiento cooperativo, la transición en equipo, la apertura individual más lenta de la bóveda, más botín transportable, base de operaciones, arte final y pruebas físicas entre equipos.

## Cooperativo online por código — 3 de diciembre de 2026

El tablero abre las salas de los cinco contratos con Unity Relay y DTLS. El anfitrión crea una sala de hasta cuatro agentes y copia su código. El invitado entra por ese código desde cualquier contrato y pasa al capítulo correcto. La conexión usa el proyecto de Unity Gaming Services ya vinculado. Se integró el formulario sobre el HUD de la ampliación de jugabilidad después de comprobar sus reservas y pruebas.

Unity 6000.5.6f1 compiló el proyecto. Se aprobaron 78 pruebas de regresión con cero fallos y seis omisiones. El ensayo separado de Relay pasó en dos procesos de una PC, con perfiles distintos. El invitado entró en Banco central desde Primer trabajo, se marcó listo, recibió el inicio y se desconectó al cerrar la sala. Se revisó el formulario a 720p y 1080p. [Evidencia de red](QA/Online-2026-12-03/README.md)

Se generó Windows x64 y se comprobó que el ejecutable carga el briefing inicial. El ZIP contiene el mismo ejecutable probado por SHA-256. [Build online](../Builds/OperationHeist-Online-Windows-x64-2026-12-03.zip)

Próxima validación de red. Ejecutar el cooperativo entre PCs de redes distintas, completar un golpe y comprobar aceptación con cuatro agentes.

El corte Windows x64 de esta ampliación se compiló con las diez escenas y arrancó desde su carpeta de entrega. El [ZIP de Windows](../Builds/OperationHeist-Windows-x64-2026-12-03.zip) contiene el corte LAN verificado. La integración de salas por código continúa en su tarea reservada.

## Señalética física y entrega — 3 de diciembre de 2026

Se montaron placas originales para las etiquetas de mundo de los cinco capítulos, en individual y cooperativo, con soportes de pared, dinteles y placas de consola. La regresión previa al ajuste final aprobó 78 casos, con 0 fallos y 5 omisiones. La inspección del banco mostró letras visibles a través de tabiques. El último ajuste aplica profundidad al texto y modifica los soportes. La nueva prueba y el build quedan pendientes por petición del usuario. [Informe](Entrega_Operation_Heist.docx) · [Evidencia](QA/Signage-2026-12-03/README.md)