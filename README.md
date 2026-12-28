# Vértice Sky 2.1.1

Asistente de escritorio original para Windows x64, con Vértice AI. [Instalador](https://github.com/picolasYT/Vertice-Api-Sky/releases/download/v2.1.1/VerticeSky-Setup.exe) · [Versión portable](https://github.com/picolasYT/Vertice-Api-Sky/releases/download/v2.1.1/VerticeSky-Windows-x64.zip).

## Usar
1. Ingresá la clave de Vértice y conectá. Elegí el modelo; para visión, seleccioná uno multimodal.
2. La barra flotante muestra la tarea, el estado, la transcripción y los controles. Podés ocultar la ventana de control y recuperarla con ↗.
3. Alt+Shift+Espacio activa/desactiva escucha continua con transcripción parcial. Decí «pausa», «retomar», «detener», «autorizar», «rechazar» o «dejar de escuchar». Alt+Shift+P pausa/retoma; Alt+Shift+S detiene las tareas. Una instrucción nueva interrumpe la anterior y la guarda en una pila de tareas en memoria.
4. Activá captura de pantalla y elegí un monitor o todos. Las capturas se actualizan por paso, no son un video continuo. El modelo señala, dibuja una línea, propone clic, doble clic, scroll, escritura, teclas permitidas o apertura; autorizá cada acción. Tras ejecutar comprueba el estado y propone el siguiente paso. Pausar cancela la solicitud y la propuesta; retomar captura de nuevo. El límite de 12 pasos protege de bucles.
5. En ajustes, «Encontrar el modelo más rápido» mide hasta 5 modelos del catálogo y elige el de menor latencia total en una consulta corta. La prueba puede consumir créditos y no garantiza la velocidad en visión.

## Voz y privacidad
La escucha usa el reconocedor de español instalado en Windows, en modo continuo mientras está activo. Requiere el componente de reconocimiento de voz y permiso de micrófono; no utiliza un proveedor adicional. Para evitar que el micrófono reconozca su propia voz, la lectura de respuestas solo se activa con la escucha apagada. Las capturas se envían únicamente si activás visión y se comparten con Vértice y el proveedor del modelo. No compartas datos sensibles. El usuario autoriza las acciones de entrada. La clave se cifra con DPAPI. El agente no ejecuta comandos arbitrarios. No cobra suscripción; Vértice aplica sus límites.

## Compilar
```powershell
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained true -o publish
.\publish\VerticeSky.exe
```
El instalador se genera con Inno Setup mediante GitHub Actions. No está firmado. No requiere administrador. Referencia funcional BUA Dive, sin copiar su código ni su interfaz.

## Correcciones 2.1.1
- Acepta coordenadas nulas, acciones JSON anidadas, bloques Markdown y llamadas de herramienta compatibles. Las respuestas malformadas se pausan sin imprimir JSON de control.
- Las órdenes directas de abrir Calculadora, Bloc de notas, Explorador y Configuración se resuelven localmente, sin gastar créditos ni esperar al proveedor. Las acciones del modelo siguen requiriendo autorización.
- La barra muestra segundos transcurridos, tiempo máximo hasta primer token (50 s) e inactividad (35 s). Un 429 se identifica por separado; solo se reintenta una vez si el servidor indica una espera corta. Se puede configurar un modelo alternativo para texto; no se cambia el modelo de visión automáticamente. Si falla, se pausa la tarea y Retomar permite probar otra vez.
- Pruebas de regresión con respuestas simuladas: `dotnet run --project tests/Regression.csproj -c Release`.
