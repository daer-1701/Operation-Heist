# Dirección visual de los capítulos II a V

El montaje usa acabados industriales de proporciones creíbles y luz que distingue entrada, rutas de servicio y objetivos. Las versiones individual y cooperativa de cada capítulo comparten la colocación. Las raíces de interacción, los colisionadores y los identificadores de red existentes se conservaron.

- **Banco central.** Mármol, luz cálida en atención y bóveda, lámparas de mesa, sillón y maletín. [Vestíbulo](Heist_Bank-entrada.png) · [Objetivo](Heist_Bank-objetivo.png) · [Cooperativo](Heist_BankCoop-entrada.png)
- **Sombras del museo.** Piedra, marcos de vitrinas, jarrones y un caballo escultórico como ídolo. Luz cálida concentrada en la exposición con un acceso más frío. [Galería](Heist_Museum-entrada.png) · [Vitrina](Heist_Museum-objetivo.png) · [Cooperativo](Heist_MuseumCoop-entrada.png)
- **Blackout.** Superficies de chapa, equipo de mesa, estantería y señales de servidores. Las luces azules y rojas siguen los grupos ya gestionados por el control de energía. [Sala normal](Heist_Blackout-normal.png) · [Apagón](Heist_Blackout-apagon.png) · [Apagón cooperativo](Heist_BlackoutCoop-apagon.png)
- **El golpe perfecto.** Luminarias de servicio, carro, gabinetes y acero en los puestos de control. La luz del núcleo lo distingue del registro de custodia. [Entrada](Heist_Finale-entrada.png) · [Núcleo](Heist_Finale-objetivo.png) · [Cooperativo](Heist_FinaleCoop-entrada.png)

Los modelos externos nuevos son de Poly Haven. El guardia de Innerscene se reutiliza con el esqueleto de patrulla del primer capítulo. El [manifiesto](../../AssetManifest.csv) registra cada archivo importado, su autor y su fuente.

Unity 6000.5.6f1 compiló y guardó las ocho escenas. Se revisaron 18 capturas a 1280 × 720 con Direct3D 12, se comprobó el esqueleto de los 14 guardias y se confirmó el cambio entre iluminación normal y emergencia en ambas versiones de Blackout. La comparación con las escenas originales conservó los identificadores de red y de los colisionadores serializados.

La [regresión final de Play Mode](PlayMode-Final.xml) aprobó cuatro pruebas. Cubren la secuencia y extracción en individual, la finalización de los tres capítulos nuevos como anfitrión, los pasos de servicio y el reinicio de cámaras del banco. La prueba de apagón con dos procesos quedó omitida. La [prueba contra las escenas originales](PlayMode-Baseline.xml) reprodujo el fallo del primer panel del museo. El ensayo final espera a que la presentación libere los controles antes de interactuar.

Los 87 archivos registrados o actualizados para la entrega coincidieron con sus hashes. La auditoría global señala el registro previo pendiente de `InteractHoldKind.cs`.
