# Vértice Sky

Asistente de escritorio para Windows x64 que utiliza exclusivamente [Vértice API](https://vertice-api-u7tm.onrender.com/).

## Instalación

Descargá `Vertice-Sky-Setup.exe` desde [Releases](https://github.com/picolasYT/Vertice-Api-Sky/releases) cuando termine la compilación de GitHub Actions. Abrí el asistente, elegí si querés acceso directo en el escritorio y pulsá **Instalar**. No hace falta la consola ni permisos de administrador. Windows 10/11 con .NET Framework 4.8.

1. Ingresá tu clave de Vértice API en la aplicación y pulsá **Conectar y guardar**.
2. Seleccioná un modelo del catálogo y escribí o dictá tu instrucción.
3. Pulsá **Crear plan**. Revisá la respuesta y cada acción antes de aprobarla.

La captura de pantalla es opcional y se solicita una confirmación antes de enviarla. Usá un modelo que acepte imágenes si habilitás esa opción. El dictado depende del reconocimiento de voz de Windows y un idioma instalado. Las credenciales se guardan mediante DPAPI por usuario.

## Alcance de esta versión

Versión inicial independiente en C# y WinForms: consulta del catálogo, chat con planes JSON, dictado, captura opcional y acciones básicas de escritorio (abrir aplicaciones permitidas, abrir enlaces HTTPS, clics, texto y teclas). Cada plan requiere aprobación. No incluye todavía el motor de accesibilidad, el cursor avanzado, la transcripción propia ni todos los modos de automatización de BUADive.

## Compilación

En Windows con .NET Framework 4.8 Developer Pack:

```powershell
./build.ps1
```

Produce `dist/VerticeSky.exe` y `dist/Vertice-Sky-Setup.exe` y ejecuta pruebas básicas de cifrado, análisis de planes y empaquetado. El instalador inicial no está firmado. La conexión real requiere una clave y modelo válidos.

## Créditos

Inspirado en [BUADive](https://github.com/AliSharjeell/BUADive), creado por **Ali Sharjeel** y sus colaboradores. El concepto de agente de escritorio por voz y texto parte de ese trabajo. Esta versión contiene una implementación independiente en C# adaptada para Vértice API por **Picolas**.
