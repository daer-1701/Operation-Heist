# Bocetos UI — Operation Heist (lenguaje Alan Wake 2)

Fecha: 7 de diciembre de 2026. Solo diseño. Fuera de `Assets`. Sin montaje en Unity.

## Referencia estudiada

- [Fonts In Use — Alan Wake 2](https://fontsinuse.com/uses/63024/alan-wake-2-video-game)
- Capturas de estudio en `AlanWake2-Ref/` (referencia visual, no se importan al juego)

Tipografía de la referencia (comercial; no se importa):

- Títulos / logo: Compacta Bold
- UI, menús, HUD, subtítulos: Aktiv Grotesk Condensed
- Acento de marca: verde lavado / sage

En estos bocetos se aproxima con tipografía del sistema (`Bahnschrift Condensed`, `Impact`) solo para previsualizar. En el juego hará falta una familia condensada original o nativa, sin packs ni fuentes de terceros.

## Sistema visual propuesto

| Token | Valor |
| --- | --- |
| Fondo | Negro / carbón, viñeta suave |
| Texto primario | Marfil `#E4E4E0` |
| Texto secundario | Gris `#707270` |
| Acento marca | Sage `#A3B1A8` |
| Urgencia | Rojo apagado `#BE6C6E` |
| Panel | Negro ~70 % opacidad, radio bajo |
| Selección | Subrayado fino blanco; a veces marco rectangular fino |
| Teclas | Cuadro blanco, letra negra (`ESC`, `Q`, `E`) |
| Caja | Mayúsculas en menús; frase mixta en tips |

Principios: tipografía primero, sin botones rellenos, mucho aire, HUD mínimo, tip card enorme centrada.

## Pantallas bocetadas (1280×720)

| Archivo | Pantalla |
| --- | --- |
| `01-Menu-Principal.png` | Menú tipográfico centrado |
| `02-Tablero-Campana.png` | Campaña / briefing (lista + detalle) |
| `03-Title-Card-Blackout.png` | Título de capítulo |
| `04-HUD-Sigilo.png` | Partida en calma |
| `05-HUD-Interaccion.png` | Prompt circular + tip inferior |
| `06-HUD-Evacuacion.png` | Reloj y tip de urgencia |
| `07-Pausa.png` | Lista izquierda sobre escena oscurecida |
| `08-Ajustes.png` | Pestañas Q/E, filas, columna de ayuda |
| `09-Sala-Cooperativa.png` | Código, agentes, empezar |
| `10-Resultados.png` | Cierre de misión |

Fondo de partida: captura real de Blackout con el HUD anterior limpiado para la muestra.

## Pendiente de decisión

1. Aprobar o corregir cada pantalla.
2. Definir tipografía original usable en Unity (sin importar Compacta / Aktiv).
3. Tras el OK, montar solo presentación en presentadores UI; sin tocar reglas ni escenas de gameplay.
