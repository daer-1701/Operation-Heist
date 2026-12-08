# Primer trabajo · Integración visual

Las capturas de 1280 × 720 se tomaron en Unity 6000.5.6f1 con Direct3D 12, desde cámaras colocadas a altura de juego. El ensayo cargó las dos escenas, aplicó la señalética que se coloca al entrar en partida e hizo avanzar el ciclo del guardia para verificar el esqueleto. Las capturas se hicieron sin HUD.

- Individual. [Entrada](Heist_Depot-entrada.png) · [Zona de carga](Heist_Depot-carga.png) · [Guardia](Heist_Depot-guardia.png) · [Objetivo](Heist_Depot-objetivo.png) · [Extracción](Heist_Depot-extraccion.png)
- Cooperativo. [Entrada](Heist_DepotCoop-entrada.png) · [Zona de carga](Heist_DepotCoop-carga.png) · [Extracción](Heist_DepotCoop-extraccion.png)

En cada escena hay 18 cajas de carga, 18 en estanterías, cinco luminarias y tres maletines bajo sus respectivas raíces de interacción. Se verificó el guardia con 13 mallas ligadas al esqueleto y se compararon los 10 identificadores de objetos de red del depósito cooperativo con la escena previa. Las fuentes de los recursos se registraron en el [manifiesto](../../AssetManifest.csv).

La [regresión de la primera pasada](PlayMode.xml) aprobó 7 casos, omitió 2 que necesitan dos procesos y falló 3 relacionados con la presentación y el flujo de misión. Los tres mismos fallos se reprodujeron con las [escenas originales](PlayMode-Baseline.xml). La auditoría global de inventario detectó el archivo previo `InteractHoldKind.cs` sin registro. Los 53 archivos registrados o actualizados para este montaje coinciden con sus hashes.

Las [pruebas finales](PlayMode-Final.xml) aprobaron los cuatro casos seleccionados. Cubrieron el arranque de la escena cooperativa, la recogida y entrega de los tres objetivos con extracción individual, la detección por línea de visión y la presencia del guardia animado y los nodos de expediente. Queda fuera de esta comprobación una sesión cooperativa completa con dos procesos.
