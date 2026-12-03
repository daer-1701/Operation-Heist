# Pruebas de salas online — 3 de diciembre de 2026

## Unity 6000.5.6f1

La importación en una copia aislada compiló el proyecto con Multiplayer Services 2.5.0. La corrida Play Mode con Direct3D 11 aprobó 78 casos con cero fallos. Se omitieron cinco casos de regresión local que requieren dos procesos y el ensayo de Relay, que se ejecutó aparte. El caso nuevo abre el cooperativo desde el tablero, rechaza un código mal formado sin iniciar la conexión y vuelve a individual sin dejar un gestor persistente. [XML de regresión](PlayMode.xml)

## Unity Relay por Internet

Pasaron las dos partes del ensayo, cada una ejecutada en su propia copia de Unity con un perfil de autenticación distinto en la misma PC. El anfitrión creó una sala de Banco central y copió el código al portapapeles. El invitado pegó el código en minúsculas desde Primer trabajo, abrió Banco central automáticamente, se conectó con el anfitrión y marcó su estado de listo. Ambos verificaron el inicio de la misión. Al cerrar el anfitrión, se desconectó el invitado y se limpió el código local. [Anfitrión](Relay-Host.xml) · [Invitado](Relay-Client.xml)

El formulario se renderizó y se revisó en 1280×720 y 1920×1080. Los XML del ensayo omiten avisos repetidos de AudioListener durante el briefing en batch. La validación entre PCs de redes distintas y con cuatro agentes queda pendiente.

## Windows x64

Unity completó el build local y el ejecutable cargó el briefing inicial en batch. El binario del ZIP coincide con el ejecutable que arrancó. SHA-256 del ZIP `7BC2327EFF542419AE32F6547080E134CF880D2FEE7DFBB8FB412E696FC50A12`. [Build online](../../../Builds/OperationHeist-Online-Windows-x64-2026-12-03.zip)
