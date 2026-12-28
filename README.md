# Vértice Sky 2.0

Asistente original para Windows 10/11 x64, inspirado funcionalmente en BUA Dive. Sin suscripción de la aplicación, sin claves de terceros y sin modelos de chat locales. Se conecta a Vértice API mediante el protocolo compatible con OpenAI.

## Empezar

1. Descargá [VerticeSky-Setup.exe](https://github.com/picolasYT/Vertice-Api-Sky/releases/download/v2.0.0/VerticeSky-Setup.exe), abrilo y seguí el instalador. Si preferís la versión portable, descargá [VerticeSky-Windows-x64.zip](https://github.com/picolasYT/Vertice-Api-Sky/releases/download/v2.0.0/VerticeSky-Windows-x64.zip) y extraé todos los archivos.
2. Ingresá tu clave de Vértice y pulsá **Guardar y cargar modelos**. El endpoint predeterminado es `https://vertice-api-u7tm.onrender.com/v1`.
3. Elegí un modelo del catálogo. Podés escribir un ID manual si el catálogo no está disponible.
4. Para preguntas de pantalla, elegí un modelo que admita imágenes (opcionalmente en el campo de visión), un monitor y activá **Compartir pantalla al enviar**.
5. Enviá una consulta o pulsá **Micrófono** (Alt+Shift+Espacio). Se muestra la transcripción antes de enviarla; podés habilitar el envío automático del dictado en Ajustes. Esc detiene la operación.

## Qué hace

- Chat con contexto de sesión y streaming SSE cuando el proveedor lo admite.
- Captura puntual de monitor, sin grabación permanente. Se oculta la ventana antes de capturar.
- Señalización sobre el escritorio con un círculo transparente, sin mover el mouse.
- Propuestas de clic y apertura de aplicaciones o enlaces, con confirmación explícita para cada acción. No ejecuta comandos de shell. Continuar vuelve a observar y solicita el siguiente paso.
- Modo compacto, ventana siempre encima, voz de Windows, historial en memoria y opción de detener.
- Clave cifrada mediante DPAPI de Windows, ligada al usuario; no se incluye en el repositorio.

### Voz

La transcripción usa el reconocimiento local de Windows en español y el micrófono predeterminado; instalá el paquete de idioma y voz si no está disponible. La lectura usa una voz instalada, preferentemente española. No es conversación full-duplex: el dictado es por turno. No necesita un servicio de voz externo.

### Costos y privacidad

La app no cobra, pero Vértice puede aplicar sus propios límites, créditos o planes. El texto y las capturas autorizadas se envían a Vértice y a los proveedores que este seleccione. No compartas pantallas con contraseñas u otros datos privados. La visión necesita un modelo multimodal y las coordenadas son aproximadas; revisá los puntos antes de autorizar clics.

## Compilar

Requiere SDK de .NET 10 para Windows. En PowerShell:

```powershell
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained true -o publish
.\publish\VerticeSky.exe
```

Mantené `voice.ps1` junto al ejecutable. El archivo ZIP de compilación incluye el runtime. También podés obtener el ZIP desde la ejecución de Actions, en la sección Artifacts. El instalador y el ejecutable no están firmados. No necesita administrador.

Referencia funcional: [BUA Dive](https://github.com/AliSharjeell/BUADive). Vértice Sky no contiene código ni assets copiados de ese proyecto y no está afiliado a SkyDive.
