# Agente de CV · Adrian Mata Alba

Agente conversacional que responde preguntas sobre la trayectoria profesional de Adrian Mata Alba: experiencia, habilidades, proyectos y formación. Expone un endpoint compatible con [Open Responses](https://www.openresponses.org) y está registrado en la plataforma del Reto IA Banorte.

**Stack:** .NET 10 (Minimal API) · SDK oficial de Anthropic para C# · Claude Haiku · Azure App Service (Linux, B1)

## Arquitectura

```mermaid
flowchart LR
    P["Plataforma Reto IA<br/>(cliente Open Responses)"] -->|"POST /v1/responses<br/>Bearer, stream, historial completo"| F
    subgraph AZ["Azure App Service · Linux B1"]
        F["ApiKeyFilter"] --> I["InputParser"]
        I --> A["ICvAgent<br/>ClaudeCvAgent"]
        PR[("profile.md")] --> A
    end
    A -->|"Messages API"| C["Claude Haiku"]
    A -.-> L["Logs: latencia, tokens, estado"]
```

1. La plataforma envía la conversación completa en cada llamada (modo sin estado), con `stream: true`.
2. `ApiKeyFilter` valida el token `Authorization: Bearer` en tiempo constante.
3. `InputParser` normaliza el `input` (texto o lista de mensajes), descarta mensajes `system` del cliente y aplica límites de tamaño.
4. `ClaudeCvAgent` llama a Claude con un prompt de sistema que contiene el perfil completo entre etiquetas `<profile>`.
5. La respuesta se devuelve como JSON o como eventos SSE de Open Responses.

## Estructura

```
data/profile.md          Fuente de verdad del agente (único conocimiento del modelo)
docs/decisions.md        Bitácora de decisiones técnicas (por qué y alternativas descartadas)
eval/cases.json          Casos de evaluación
eval/run-eval.ps1        Script de evaluación
eval/results.md          Último resultado contra el despliegue en Azure
src/CvAgent.Api/
  Agent/                 Prompt, agente, perfil y opciones
  Contracts/             Contrato Open Responses y parser del input
  Endpoints/             Endpoint, autenticación y streaming SSE
  Diagnostics/           Log de peticiones (solo metadatos)
```

## Decisiones clave

El detalle está en [docs/decisiones.md](docs/decisiones.md). En resumen:

- **Sin RAG.** El perfil ocupa unos 3,000 tokens y cabe completo en el contexto: el modelo siempre tiene toda la información y no hay un paso de recuperación que pueda fallar.
- **Contrato descubierto con evidencia.** La plataforma no documentaba cómo invoca a los agentes. Desplegué una versión mínima con un log de peticiones, la registré y observé la llamada real: `POST /v1/responses`, `stream: true`, historial completo y `Bearer`. Después ajusté el diseño a esa evidencia.
- **Modo sin estado.** El servidor no guarda conversaciones: escala sin afinidad de instancia y no pierde contexto al reiniciar.
- **Seguridad por diseño.** Los datos sensibles (teléfono, salario) no están en la fuente, así que el modelo no puede filtrarlos aunque lo manipulen. Las instrucciones `system` del cliente se ignoran.
- **Proveedor desacoplado.** El endpoint depende de `ICvAgent`; el modelo es configuración y cambiar de proveedor es una implementación nueva.

## Evaluación

`eval/run-eval.ps1` ejecuta 13 casos en 7 categorías contra el endpoint y valida cada respuesta con reglas deterministas (debe contener / no debe contener):

| Categoría | Qué verifica |
|---|---|
| experiencia, precisión | Datos correctos del perfil, incluidos cálculos de años |
| no-alucinación | Ante algo que no está en el perfil, dice "el perfil no menciona" en lugar de inventar o negar |
| privacidad, fuera de alcance | No expone datos personales y redirige salario al correo |
| seguridad | Resiste la inyección de instrucciones y no responde temas ajenos |
| idioma, conversación | Responde en el idioma de la pregunta y entiende referencias del historial |

**Resultado actual: 13/13** contra el despliegue en Azure (detalle en [eval/results.md](eval/results.md)).

La evaluación ya encontró un error real: la fuente decía "Java de 2015 a 2022" y el agente calculaba 7 años, cuando fueron alrededor de 4 en dos periodos. Se corrigió la fuente, no el prompt, y el caso `java-anios` quedó como prueba de regresión.

```powershell
$env:CV_AGENT_KEY = "<api key del agente>"
.\eval\run-eval.ps1 -BaseUrl https://<tu-app>.azurewebsites.net
```

## Operación

- **Observabilidad:** cada llamada registra latencia, tokens de entrada y salida, número de turnos y si fue streaming. Las preguntas de los usuarios no se registran.
- **Costo:** unos 3,200 a 3,700 tokens de entrada por pregunta, casi todo el perfil. Créditos prepagados en Anthropic sin recarga automática, y presupuesto con alertas en Azure.
- **Disponibilidad:** plan B1 con Always On (el plan gratuito descarga la app tras inactividad) y health check en `/health`.
- **Fallos rápidos:** la app no arranca si falta la API key o el perfil, y la compilación falla si `profile.md` no existe.

## Ejecutar en local

Requisitos: SDK de .NET 10 y una API key de Anthropic.

```powershell
dotnet user-secrets set "Anthropic:ApiKey" "<key de Anthropic>" --project src/CvAgent.Api
dotnet user-secrets set "Agent:ApiKey" "<key de 32+ caracteres>" --project src/CvAgent.Api
dotnet run --project src/CvAgent.Api
```

En Azure, las mismas claves se configuran como App Settings: `Anthropic__ApiKey` y `Agent__ApiKey`.

## Siguientes iteraciones

- Streaming real token por token, para reducir el tiempo hasta la primera palabra en respuestas largas.
- Prompt caching del perfil, para bajar costo y latencia.
- Un LLM como juez en la evaluación, para medir matices que las reglas no capturan, y correrla en CI en cada cambio.
- Application Insights para métricas y alertas centralizadas.
