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