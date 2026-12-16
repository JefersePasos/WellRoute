# 🧭 WellRoute

**WellRoute** es una guía de viaje interactiva. La página de inicio muestra un collage de destinos (imagen + nombre); al hacer clic en uno, se despliega una ficha completa del lugar con video informativo, lugares icónicos, actividades, clima, compra de entradas y videos cortos de viajeros reales.

> Proyecto desarrollado para el curso **SC-701 Programación Avanzada en Web**.

---

## 🗺️ Concepto

La idea central es responder a la pregunta: **"Quiero ir a París, ¿y ahora qué?"**

1. El usuario entra y ve un **collage de destinos** (solo imagen + nombre), inspirado en páginas tipo TravelMore/TripAdvisor.
2. Al hacer clic en un destino, se abre una **ficha detallada** con:
   - Video informativo del lugar
   - Descripción general (historia, cultura, qué lo hace especial)
   - Lugares icónicos (con foto + descripción corta)
   - Actividades que se pueden hacer
   - Clima, mejor época para viajar, idioma
   - Compra de entradas a atracciones (ej. Torre Eiffel, Coliseo)
   - Videos cortos (estilo TikTok) de gente visitando el lugar
3. El usuario puede **guardar destinos como favoritos** y **buscar** directamente ("¿A dónde quieres ir?").

## 🗂️ Secciones y APIs

APIs externas que consume WellRoute (14 en total). Todas tienen plan gratuito.

| Sección | Contenido | API | Llave |
|---|---|---|---|
| Información del país | Bandera, capitales, idiomas, monedas y región | REST Countries v5 | Sí |
| Ubicación del destino | Coordenadas a partir del nombre | Open-Meteo Geocoding | No |
| El clima del viajero | Clima actual y pronóstico de 5 días | Open-Meteo Forecast | No |
| Cuándo ir | Promedios de temperatura y lluvia por mes | Open-Meteo Archive | No |
| Lugares cercanos | Puntos de interés y coordenadas de respaldo | Wikipedia (MediaWiki) | No |
| Patrimonio de la Humanidad | Sitios UNESCO cercanos | Wikidata (SPARQL) | No |
| Seguridad | Actividad sísmica reciente | USGS Earthquake Catalog | No |
| Feriados | Próximos feriados nacionales | Nager.Date v4 | No |
| Mi presupuesto | Conversión entre monedas | Frankfurter | No |
| Fotos del destino | Galería con crédito al autor | Unsplash | Sí |
| Videos del destino | Videos incrustados | YouTube Data API v3 | Sí |
| Noticias del destino | Noticias recientes sobre el destino | NewsData.io | Sí |
| Artículos de viaje | Artículos de la sección *travel* | The Guardian Open Platform | Sí |
| Inicio de sesión | "Continuar con Google" | Google Identity Services | Client ID |

Además, **Mi mundo** usa Leaflet y un catálogo local de países (no es una API externa).

## ✨ Funcionalidades principales

- **Autenticación y roles**: inicio de sesión con bloqueo por intentos fallidos, contraseña temporal obligatoria de cambiar en el primer ingreso, y gestión de usuarios, roles y permisos desde un panel de administración.
- **Historial de accesos y bitácora**: registro de inicios y cierres de sesión, y de las acciones administrativas.
- **Favoritos**: guardar destinos en la base de datos del usuario para consultarlos después.
- **Búsqueda**: el usuario escribe un destino ("Quiero ir a París") y la app le muestra toda la ficha correspondiente.
- **Intercambio entre grupos**: descarga y visualización de fichas de destino publicadas por otros grupos, mediante un formato JSON compartido (ver sección [Formato de intercambio](#-formato-de-intercambio-entre-grupos)).
- **Elemento sorpresa — Dashboard de estadísticas**: panel visual donde el usuario puede ver qué tipo de contenido guarda más (por sección, por API de origen, por fecha, etc.), implementado con **Chart.js**.

## 🏗️ Arquitectura

El proyecto sigue una arquitectura en capas (n-layer), simulando un entorno de microservicios dentro de una misma solución:

```
WellRoute
├── WellRoute.Web           → Frontend (ASP.NET Core MVC)
├── WellRoute.API           → API REST que consume el Web
├── WellRoute.Arquitecture  → Lógica de negocio (autenticación, usuarios, roles, auditoría)
├── WellRoute.Models        → Entidades y DTOs compartidos
└── WellRoute.DataAccess    → Entity Framework Core (DbContext y migraciones)
```

- **WellRoute.Web** consume **WellRoute.API** mediante una capa de servicios (Services) y guarda el token de la API dentro de su cookie de sesión.
- **WellRoute.API** expone los endpoints protegidos con JWT y por permisos, y usa **WellRoute.Arquitecture** para la lógica.
- **WellRoute.DataAccess** accede a SQL Server con Entity Framework Core (Code First, con migraciones).
- **WellRoute.Models** es referenciado por todos los demás proyectos para mantener bajo acoplamiento.

## 🔄 Formato de intercambio entre grupos

Estructura JSON acordada para publicar y descargar fichas de destino entre grupos:

```json
{
  "nombreDestino": "string",
  "pais": "string",
  "categoria": "string (ej: Cultura, Playa, Aventura, Gastronomía)",
  "descripcion": "string",
  "imagenUrl": "string",
  "videoUrl": "string",
  "fuenteApi": "string",
  "fechaPublicacion": "datetime",
  "grupoOrigen": "string"
}
```

## 🛠️ Tecnologías

- ASP.NET Core (.NET 11) — MVC y Web API
- Entity Framework Core 11 (Code First con migraciones)
- SQL Server
- Autenticación con JWT (API) y cookies (Web)
- Razor / Model Binding
- Dependency Injection / IoC
- Consumo de APIs REST externas
- Chart.js (dashboard de estadísticas)

## 🚀 Cómo correr el proyecto localmente

**Requisitos:** SDK de .NET 11, SQL Server (LocalDB o Express) y la herramienta de migraciones de EF:

```bash
dotnet tool install --global dotnet-ef
```

1. Clona el repositorio:
   ```bash
   git clone https://github.com/JefersePasos/WellRoute.git
   ```
2. Abre `WellRoute.slnx` en Visual Studio.
3. Configura los secretos de la API (no se suben al repositorio). La cadena de conexión por defecto de `appsettings.json` usa LocalDB; si usas otra instancia de SQL Server, sobrescríbela con tu propio valor:
   ```bash
   dotnet user-secrets set "Jwt:Key" "una-clave-larga-de-minimo-32-caracteres" --project WellRoute.API
   dotnet user-secrets set "ConnectionStrings:WellRouteConnection" "Server=TU_SERVIDOR;Database=WellRoute;Trusted_Connection=true;Encrypt=true;TrustServerCertificate=true;" --project WellRoute.API
   ```
4. Crea la base de datos aplicando las migraciones:
   ```bash
   dotnet ef database update --project WellRoute.DataAccess --startup-project WellRoute.API
   ```
5. En Visual Studio, configura **Multiple Startup Projects**: `WellRoute.API` y `WellRoute.Web`, con el perfil **https** en ambos.
6. Ejecuta el proyecto (F5). En Development, la API crea un administrador de prueba si no hay usuarios (`admin@wellroute.local`). Su contraseña temporal está en `WellRoute.API/DevSeeder.cs` y el sistema pide cambiarla en el primer inicio de sesión.

## 🔑 Variables de entorno / API Keys

Cada integrante debe guardar sus propias llaves con `user-secrets`. Nunca van en `appsettings.json` ni en el repositorio (ver `.gitignore`). Si falta una llave, solo la sección que depende de ella queda sin datos y el resto del sitio sigue funcionando.

```powershell
dotnet user-secrets set "RestCountries:ApiKey" "TU_CLAVE" --project WellRoute.API
dotnet user-secrets set "Unsplash:AccessKey" "TU_CLAVE" --project WellRoute.API
dotnet user-secrets set "YouTube:ApiKey" "TU_CLAVE" --project WellRoute.API
dotnet user-secrets set "NewsData:ApiKey" "TU_CLAVE" --project WellRoute.API
dotnet user-secrets set "Guardian:ApiKey" "TU_CLAVE" --project WellRoute.API

# El Client ID de Google se guarda en la API y en la Web
dotnet user-secrets set "Google:ClientId" "TU_CLIENT_ID.apps.googleusercontent.com" --project WellRoute.API
dotnet user-secrets set "Google:ClientId" "TU_CLIENT_ID.apps.googleusercontent.com" --project WellRoute.Web
```

Open-Meteo, Wikipedia, Wikidata, USGS, Nager.Date y Frankfurter no necesitan llave. El `User-Agent` con el que se identifica WellRoute ante estos servicios se puede cambiar en `ApisExternas:UserAgent`.

Créditos que exigen sus licencias: Open-Meteo (CC BY 4.0), Wikipedia (CC BY-SA), Wikidata (CC0), imágenes de Wikimedia Commons (licencia propia de cada imagen) y fotos de Unsplash (autor y enlace, que la ficha ya muestra).

### Información del país con REST Countries

La ficha de un destino consulta REST Countries v5 para mostrar
bandera, capitales, idiomas, monedas y región de su país.

Cada integrante debe configurar una clave propia en la API.
Desde la raíz del repositorio, ejecutar:

```powershell
dotnet user-secrets set "RestCountries:ApiKey" "TU_CLAVE" --project WellRoute.API
```

Reemplazar `TU_CLAVE` por una clave válida de REST Countries.
La clave real debe permanecer en los secretos de usuario y no
debe incluirse en este README ni en archivos del repositorio.

El endpoint de WellRoute es:

```http
GET /api/destinos/{id}/pais
```

Reemplazar `{id}` por el identificador de un destino activo.

Las consultas exitosas se almacenan temporalmente en memoria,
durante seis horas con la configuración predeterminada.

Si el proveedor no está disponible, la ficha conserva los datos
locales y muestra un aviso en la sección del país.

Esta integración no requiere migraciones adicionales.

### Noticias del destino con NewsData.io y The Guardian

La ficha de un destino muestra noticias recientes (NewsData.io) y
artículos de viaje (sección *travel* de The Guardian) sobre el destino.
Se buscan por el nombre del destino, con y sin tildes.

Cada integrante debe obtener una clave propia en
[newsdata.io](https://newsdata.io/) y en
[open-platform.theguardian.com](https://open-platform.theguardian.com/access/)
y guardarlas en los secretos de usuario de la API.
Desde la raíz del repositorio, ejecutar:

```powershell
dotnet user-secrets set "NewsData:ApiKey" "TU_CLAVE" --project WellRoute.API
dotnet user-secrets set "Guardian:ApiKey" "TU_CLAVE" --project WellRoute.API
```

Las claves reales deben permanecer en los secretos de usuario y no
deben incluirse en este README ni en archivos del repositorio.

El endpoint de WellRoute es:

```http
GET /api/destinos/{id}/noticias
```

Los planes gratuitos tienen cupo diario limitado, por eso las consultas
exitosas se guardan en memoria (una hora para NewsData.io y dos horas
para The Guardian con la configuración predeterminada). Las secciones
`NewsData` y `Guardian` de `appsettings.json` permiten cambiar la URL,
el tiempo de espera, la caché y la cantidad de noticias.

Si un proveedor falla, se muestran las noticias del otro. Si fallan los
dos, la ficha conserva sus datos locales y muestra un aviso.

Esta integración no requiere migraciones adicionales.

## 👥 Integrantes del grupo

- Deyvin Pasos
- Kenny Alonso
- Nancy Gutierrez
- Abigail Suarez
- Sebastian Flores

## 📄 Licencia

Proyecto académico — SC-701 Programación Avanzada en Web.
