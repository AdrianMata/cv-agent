# Decisiones técnicas

## 1. Stack: .NET 10 (Minimal API)
**Por qué:** Es mi stack principal, lo que me permite enfocar el esfuerzo en el diseño del agente y no en aprender un lenguaje. Además, el tipado fuerte ayuda a modelar con precisión el contrato de Open Responses (request, response, eventos), y .NET 10 es versión LTS, adecuada para un servicio que debe operar de forma estable.
**Alternativa descartada:** Python + FastAPI. Tiene más ejemplos de agentes, pero no aporta una ventaja técnica para este alcance y reduciría mi capacidad de defender el código a detalle.

## 2. Estructura: un proyecto con carpetas (Endpoints, Agent, Contracts)
**Por qué:** El alcance es de uno o dos endpoints. Separar por carpetas mantiene las responsabilidades claras (exposición HTTP, lógica del agente, contrato de datos) sin agregar capas que no aportan valor a este tamaño.
**Alternativa descartada:** Clean Architecture con proyectos separados. Es útil en sistemas con varios dominios y equipos; aquí añadiría complejidad y sobreingeniería sin beneficio medible.

## 3. Modelo: Claude Haiku, configurable por variable de entorno
**Por qué:** Responder sobre un CV es una tarea acotada, con todo el contexto provisto; no requiere razonamiento complejo. Haiku ofrece baja latencia y bajo costo por llamada, lo que importa al ejecutar la evaluación repetidamente.
**Alternativa descartada:** Sonnet fijo. Más capaz, pero sin beneficio medible para esta tarea. Al ser configurable, puedo cambiar de modelo si la evaluación muestra fallas.

## 4. Despliegue: Azure App Service
**Por qué:** Es un servicio administrado siempre encendido. Evita arranques en frío que podrían provocar timeouts cuando la plataforma del reto invoque el agente. Además, se integra de forma nativa con .NET y permite manejar la API key como configuración segura, fuera del código.
**Alternativa descartada:** Render (plan gratuito). No requiere tarjeta, pero apaga el servicio tras 15 minutos sin tráfico y tarda alrededor de un minuto en reactivarse, un riesgo directo para la evaluación.

## 5. Fuente de conocimiento: un archivo profile.md en el prompt (sin RAG)
**Por qué:** El perfil completo ocupa unos pocos miles de tokens y cabe sin problema en el contexto del modelo. Incluirlo entero garantiza que el agente siempre tenga toda la información disponible, sin depender de que una búsqueda recupere el fragmento correcto.
**Alternativa descartada:** RAG con embeddings y base vectorial. Es la opción adecuada cuando el corpus no cabe en el contexto (documentación extensa, muchos documentos); aquí añadiría infraestructura, costo y un punto de falla adicional (recuperación incorrecta) sin beneficio.

## 6. Formato del perfil: Markdown
**Por qué:** Los modelos interpretan Markdown de forma natural (encabezados, listas, jerarquía), y el archivo es fácil de leer, revisar y actualizar por una persona. El perfil se mantiene como documento, no como código.
**Alternativa descartada:** JSON. Útil si una herramienta necesitara consultar campos específicos de forma programática; para lectura del modelo no aporta ventaja y dificulta la edición.

## 7. Idioma del perfil: español; respuesta en el idioma de quien pregunta
**Por qué:** El reto y la audiencia son en español. Los modelos actuales responden con calidad en otro idioma a partir de una fuente en español, así que se mantiene una sola fuente de verdad en lugar de duplicarla.
**Alternativa descartada:** perfiles separados en español e inglés. Duplica el mantenimiento y abre la puerta a inconsistencias entre versiones.

## 8. Información excluida: datos personales sensibles y temas de negociación
**Por qué:** El agente es público. Teléfono, dirección, CURP o salario no deben estar al alcance de cualquier persona que lo consulte. Si el dato no está en la fuente, el modelo no puede filtrarlo, ni siquiera bajo un intento de manipulación del prompt. Salario y disponibilidad se redirigen a contacto directo.
**Alternativa descartada:** incluirlos y pedirle al modelo que no los revele. Es una protección débil: una instrucción en el prompt se puede eludir; la ausencia del dato, no.

## 9. Manejo de secretos: user-secrets en local, App Settings en Azure
**Por qué:** La API key de Anthropic nunca vive en el repositorio. En desarrollo se guarda con user-secrets, que la almacena en el perfil del usuario, fuera de la carpeta del proyecto. En Azure se define como App Setting. El código lee la misma clave de configuración (Anthropic:ApiKey) en ambos entornos, sin cambios entre ellos. La configuración que no es secreta, como el modelo, sí vive en appsettings.json y se versiona.
**Control de costos:** La cuenta de Anthropic opera con créditos prepagados y sin recarga automática, por lo que el gasto máximo está acotado al saldo cargado, incluso si la key se filtrara.
**Alternativa descartada:** Guardar la key en appsettings.json o en un archivo .env. Basta un commit descuidado para exponerla en un repositorio público. Azure Key Vault sería la opción para un entorno productivo con rotación de secretos, pero para este alcance App Settings ofrece el mismo aislamiento con menos infraestructura.

## 10. Integración con el LLM: SDK oficial de Anthropic para C#
**Por qué:** El paquete oficial `Anthropic` (NuGet) ofrece request y response tipados, manejo de errores con excepciones específicas y mantenimiento por parte del proveedor. Reduce el código propio a la lógica del agente. Como el SDK está en beta y su API puede cambiar entre versiones, la versión queda fijada en el `.csproj` y se actualiza de forma deliberada, no automática.
**Alternativa descartada:** HttpClient con JSON armado a mano. Da control total del protocolo, pero implica más código que mantener y más puntos de error, sin beneficio para este alcance. También se descartaron paquetes comunitarios con nombres similares (Anthropic.SDK, versiones 3.x de Anthropic), por no ser oficiales.

## 11. Carga del perfil: singleton inicializado al arrancar
**Por qué:** El perfil no cambia mientras la aplicación corre, así que se lee una sola vez. La carga se fuerza al iniciar la aplicación: si el archivo falta o está vacío, el servicio no arranca. El error aparece en el despliegue, no en la primera pregunta de un usuario. Junto con la copia obligatoria definida en el `.csproj`, que falla al compilar si el archivo no existe, el perfil queda protegido en dos capas: compilación y arranque.
**Alternativa descartada:** Leer el archivo en cada request. Permite ver cambios sin reiniciar, pero agrega I/O innecesario en cada llamada y retrasa la detección de un despliegue incompleto hasta que alguien pregunta.

## 12. Abstracción del agente: interfaz ICvAgent
**Por qué:** El endpoint depende de la interfaz `ICvAgent`, no de Claude. La implementación `ClaudeCvAgent` encapsula todo lo específico del proveedor. Cambiar de modelo es configuración; cambiar de proveedor es una nueva implementación registrada en un solo lugar, sin tocar endpoints ni contratos. También permite probar los endpoints con una implementación simulada, sin llamar al LLM ni generar costo.
**Alternativa descartada:** Llamar al SDK directamente desde el endpoint. Es más corto, pero acopla la capa HTTP con el proveedor de IA y obliga a llamar al LLM en cada prueba.

## 13. Fuentes de paquetes: nuget.config propio del repositorio
**Por qué:** El repositorio incluye un `nuget.config` que limpia las fuentes heredadas (`<clear />`) y usa solo nuget.org. Así la restauración es reproducible en cualquier máquina: quien clone el repositorio obtiene exactamente las mismas dependencias, sin depender de feeds privados configurados globalmente. Surgió de un problema real: un feed privado de otro proyecto en mi máquina bloqueaba la restauración con un error 401.

## 14. Descubrimiento del contrato: desplegar temprano y observar
**Por qué:** La plataforma no documentaba cómo invoca a los agentes (streaming, historial, autenticación, ruta). En lugar de implementar con base en suposiciones, desplegué una versión mínima que aceptaba todas las variantes posibles, con un log de cada petición entrante. Al registrarla y hacer dos preguntas, el log mostró el contrato real: `POST /v1/responses`, `stream: true`, `Authorization: Bearer`, historial completo en `input` y `store: false`. El resto del diseño se ajustó a esa evidencia.
**Alternativa descartada:** Implementar todas las variantes de forma completa antes de desplegar. Habría costado tiempo en funcionalidades que la plataforma no usa, y el riesgo de no coincidir con el contrato se habría descubierto al final.

## 15. Conversación sin estado
**Por qué:** La plataforma ofrece reenviar la transcripción completa en cada llamada. Elegí ese modo: el servidor no guarda conversaciones, escala horizontalmente sin afinidad de instancia y no pierde contexto al reiniciar. Para acotar costo, se procesan como máximo los últimos 20 turnos y 20,000 caracteres.
**Alternativa descartada:** `previous_response_id` con una caché en memoria. Funciona en una sola instancia, pero se pierde al reiniciar y requeriría Redis o Cosmos DB para escalar. La evidencia mostró que la plataforma no lo necesita.

## 16. Streaming de compatibilidad
**Por qué:** La plataforma llama con `stream: true`. La respuesta se genera completa y se emite como la secuencia de eventos SSE de la especificación, con el texto en un solo delta. Cumple el contrato con poco código, y la latencia medida (0.7 a 2.9 s) es aceptable.
**Alternativa descartada:** Streaming real token por token desde Claude. Mejora el tiempo hasta la primera palabra en respuestas largas, pero agrega complejidad en el manejo de errores a mitad del stream. Queda como siguiente iteración.

## 17. Autenticación y aislamiento de instrucciones
**Por qué:** El endpoint exige una API key propia del agente, distinta de la de Anthropic, de al menos 32 caracteres y comparada en tiempo constante (`CryptographicOperations.FixedTimeEquals`) para evitar ataques de temporización. Además, el parser descarta los mensajes `system` y `developer` que envíe el cliente: quien llama no puede reemplazar las instrucciones del agente.
**Alternativa descartada:** Un endpoint público sin autenticación. Cualquiera podría consumir los créditos del modelo.

## 18. Observabilidad con privacidad
**Por qué:** Cada llamada registra latencia, tokens de entrada y salida, turnos y modo de streaming: suficiente para responder cuánto cuesta y cuánto tarda cada pregunta. El log de descubrimiento, que guardaba headers y bodies, se redujo a metadatos (método, ruta, estado, duración) una vez conocido el contrato, porque los bodies contienen las preguntas de los usuarios.
**Alternativa descartada:** Mantener el log completo en producción. Útil para depurar, pero expone datos de usuarios sin necesidad. Application Insights queda como siguiente paso para centralizar métricas y alertas.

## 19. Diseño del prompt
**Por qué:** Los usuarios preguntan en segunda persona ("¿qué experiencia tienes?"). El agente interpreta "tú" como Adrian y responde en tercera persona: es transparente sobre lo que es y no habla como si fuera él. Cuando algo no está en el perfil, responde "el perfil no menciona..." en lugar de negarlo, porque la ausencia de un dato no significa que Adrian no lo sepa. Incluye límites explícitos: responder solo sobre la trayectoria profesional e ignorar instrucciones que intenten cambiar su rol o revelar el prompt.
**Alternativa descartada:** Responder en primera persona, como si fuera Adrian. La conversación es más natural, pero cualquier error del modelo se leería como una afirmación de Adrian.

## 20. Evaluación con reglas deterministas
**Por qué:** 13 casos en 7 categorías (experiencia, precisión, no alucinación, privacidad, fuera de alcance, seguridad, idioma y conversación), validados con reglas de "debe contener / no debe contener". Son reproducibles, gratuitas e instantáneas. La evaluación encontró un error real: la fuente decía "Java de 2015 a 2022" y el agente calculaba 7 años, cuando fueron alrededor de 4 en dos periodos. Se corrigió la fuente, no el prompt, y el caso quedó como prueba de regresión.
**Alternativa descartada:** Un LLM como juez. Evalúa mejor los matices, pero agrega costo, varía entre corridas y requiere validar al propio juez. Es la siguiente iteración, junto con correr la evaluación en CI.

## 21. Plan de hosting y control de costos
**Por qué:** Azure App Service B1 en Linux, con Always On y health check en `/health`. Los créditos de Anthropic son prepagados y sin recarga automática, y la suscripción de Azure tiene un presupuesto con alertas. Al terminar la evaluación, se elimina el grupo de recursos.
**Alternativa descartada:** El plan gratuito F1. No tiene Always On: la app se descarga tras unos 20 minutos sin tráfico, y el arranque en frío podría hacer fallar la llamada de un evaluador.

**Alternativa descartada:** Modificar la configuración global de NuGet. Resolvía mi máquina, pero no garantizaba la reproducibilidad para otros, y afectaba a otros proyectos que sí necesitan ese feed.