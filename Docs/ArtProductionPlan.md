# Modelos y animación de Operation Heist

Inventario del 26 de noviembre de 2026. El alcance cubre los cinco contratos, la base de operaciones y los recursos compartidos. El GDD describe objetivos y lugares, y las escenas determinan cuántas variantes necesita cada zona. El chat de jugabilidad confirma los recursos montados y los huecos al construir las escenas.

## Inventario y trabajo por contrato

El kit de producción contiene 55 prefabs y `CampaignArt` contiene 41 prefabs originales validados previamente en una copia de Unity. El inventario distingue el arte disponible para montar de la producción que falta. [Catálogo](ModelCatalog.md) · [Guía del lote de campaña](QA/CampaignArt-2026-11-24/README.md) · [Plan de juego](FullGamePlan.md)

| Área | Listo para montar o reutilizar | Falta producir o refinar |
| --- | --- | --- |
| Primer trabajo | Estanterías, palés, cajas, carros, paneles, marcador de salida, señal y puesto de tutorial. `OH_DossierArt` corrige la silueta equivocada del expediente. | Guardia realista de depósito. Variantes de mercancía, etiquetas originales y puertas de servicio según los cruces que mantenga el nivel. Pulido de telas y acabados de utilería visible de cerca. |
| Banco central | Mostrador, ATM, separadores de fila, lector, puerta de seguridad y bóveda articuladas. Bolsa, expediente, fajo de valores, maletín y lingote disponibles para componer las piezas de botín. | Empleado realista de banco y uniforme propio de seguridad bancaria. Ajustar el cuerpo, las caras y la credencial de cada figura. Acabados de mármol, metal y vidrio en piezas cercanas, más señalización de las dos entradas cuando se confirmen. |
| Sombras del museo | Vitrina con vidrio, pedestal, carro de servicio, tabiques, sensor, ídolo y tablilla. | Variante de guardia de museo. Completar soportes y cartelas originales de exposición donde los recorridos lo pidan. Ajustar las dos piezas de objetivo a sus vitrinas y comprobar que se distinguen a distancia. Personal civil adicional sujeto al diseño de la escena. |
| Blackout | Racks, separadores de oficina, consola, armario con puerta, cartucho ficticio e indicadores normal y de emergencia. | Variante de seguridad corporativa. Paneles de relleno y remates para oficinas y salas técnicas según el mapa. Comprobar materiales y siluetas de los objetivos bajo luz normal y de emergencia. Personal técnico adicional sujeto al diseño de la escena. |
| El golpe perfecto | Módulo de túnel, esclusa, consola de etapa, cuna y núcleo. | Variante de seguridad de la instalación y refuerzo legible. Terminar uniones de túneles y marcos según el trazado, y comprobar la lectura de núcleo, accesos y extracción. |
| Base y equipo | Mesa de preparación, radio, linterna, botiquín, archivadores, mobiliario y una herramienta por rol. | Agentes visibles en cooperativo, con caras y siluetas propias para Hacker, Infiltrador, Especialista y Conductor. Brazos de primera persona si la presentación los usa y casilleros o soportes de equipo según la escena. Variantes de equipo sujetas al inventario definitivo. El GDD no exige un vehículo conducible para el rol Conductor. |
| Compartidos | El kit cubre arquitectura, mobiliario, cámaras, paneles, terminal de extracción y bolsa. | Sustitución de los cuerpos rígidos por personajes con malla deformable. Revisar acabados solo en elementos que la cámara muestre de cerca. Mantener escala, puntos de contacto y pivotes de los visuales montados. |

Los FBX previos de agente, guardia y empleado tienen una malla estática y carecen de rig y UV0. Los prefabs articulados actuales sirven para construir y probar a la espera de personajes deformables. Las puertas y controles que necesitan partes móviles ya cuentan con variantes Art. [Auditoría de los FBX](QA/CampaignArt-2026-11-24/README.md#revisión-del-lote-anterior)

El primer montaje de los capítulos 3–5 ya aparece en las seis escenas nuevas. La comprobación de referencias transitivas contó 11 prefabs de CampaignArt usados en escenas de juego. El expediente corregido aparece en depósito, banco y final. Museo tiene vitrina, pedestal, ídolo y tablilla. Blackout tiene rack, cartucho y módulo. El final tiene cuna y núcleo. Los tres reutilizan el panel eléctrico. Quedan por montar o confirmar la alineación de objetivos y vitrinas, los controles e indicadores propios de Blackout, y la esclusa, el túnel y la consola del final. Esas piezas ya existen.

## Personajes originales

La dirección es realismo cotidiano. Cada figura debe tener anatomía y edad creíbles, rostro reconocible, prendas con costuras y grosor, y señales de uso localizadas. Las funciones se distinguen por corte y silueta. El guardia de depósito lleva chaqueta de trabajo azul pizarra con una costura verde apagada en la manga. El empleado del banco lleva sastrería de trabajo y credencial discreta. Los agentes comparten una línea de ropa civil de trabajo y se distinguen por rostro, proporciones y cómo llevan su equipo. Los guardias de otros contratos comparten esqueleto y requieren vestuario adecuado a la institución ficticia.

| Agente | Diseño de silueta para la primera ronda |
| --- | --- |
| Hacker | Cuerpo de talla media, sobrecamisa de lona ligera azul humo, estuche lateral bajo y puño recogido en el brazo que opera terminales. |
| Infiltrador | Complexión delgada, chaqueta corta en piedra oscura, bolsillos planos y calzado de suela flexible. La ropa acompaña las poses agachadas sin ocultar rodillas y codos. |
| Especialista | Complexión ancha, chaqueta de trabajo corta color oliva terroso y correas cosidas sobre los hombros. Bolsillo delantero accesible con la mano libre mientras sostiene la bolsa. |
| Conductor | Complexión alta, chaqueta de gabardina tabaco con el dobladillo por debajo del cinturón y radio discreta en el pecho. Las prendas dejan distinguir la figura cuando está junto al equipo. |

La referencia de *HITMAN World of Assassination* es la lectura de oficio y función por vestuario. La referencia de *The Last of Us Part II* es cómo una postura y sus transiciones transmiten peso e intención. Los diseños, las geometrías, las texturas y los clips de esta producción se crean para Operation Heist. [IO Interactive](https://ioi.dk/hitman/game-features) · [Naughty Dog](https://www.naughtydog.com/blog/naughty_dog_at_gdc_2021)

El primer personaje es un guardia adulto de depósito. Flujo de trabajo: referencia original frontal neutra, volumen inicial local con Hunyuan si resuelve la silueta, corrección de anatomía y ropa, retopología, UV, materiales, esqueleto humanoide, pesos y prueba de deformación. Hunyuan aporta geometría de partida. El modelo de juego requiere revisar axilas, codos, rodillas, manos, cara y cara posterior por separado. Registrar herramienta, entrada, semilla, receta y cambios en el manifiesto de todo recurso que entre en `Assets`.

## Animación y montaje

1. **Primer pase.** Reposo atento, marcha y giro de patrulla. Crear poses originales a partir de observación o actuaciones propias. Revisar apoyo de talón a punta, zancada a la velocidad del guardia, transferencia de peso, contrarrotación del tronco y cabeza que anticipa el giro.
2. **Guardia y empleado.** Sospecha, investigación, búsqueda, retorno, carrera y reacción ficticia al pulso. Para el empleado, pausas de lectura y trabajo en mostrador si entra en la escena. Las transiciones siguen los estados que ya gobierna el gameplay.
3. **Agentes.** Marcha, carrera, agacharse y desplazarse agachado, turnos de pie, carga y entrega de botín, alcance de paneles, derribo, reposo incapacitado, ayuda y recuperación. Verificar manos y pies con los anclajes reales de los objetos y al lado de un segundo personaje.
4. **Integración.** Exportar esqueleto y clips a Unity con escala en metros. El movimiento de gameplay sigue en la raíz autorizada. Ajustar la marcha al desplazamiento observado y comprobar local y proxy LAN. Desactivar la animación rígida solo al montar el visual que la sustituya. Las puertas y props usan sus `Door`, `Lid`, `Swivel`, `Contact`, `Exhibit`, `Grip` y `Mount` según corresponda.

Para aprobar el primer personaje se revisan silueta y materiales desde delante, perfil y espalda, deformación con brazos y piernas flexionados, bucle de marcha en los dos sentidos de cámara, altura de apoyo y deslizamiento en Unity. El chat de arte entrega el visual con rig, materiales y clips. El chat de jugabilidad monta sobre sus raíces y conserva la identificación, los colliders y la autoridad de red.
