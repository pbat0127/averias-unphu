# UNPHIX

**Una avería, un solo reporte.** Aplicación web para reportar y dar seguimiento a las averías de las aulas
y laboratorios de la UNPHU, sin reportes duplicados. Proyecto Integrador INF-386-03 · Grupo 01.

## Tecnologías
- ASP.NET Core 10 (C#): API, páginas web e inicio de sesión con cookie
- SQL Server 2019 o superior (también sirve SQL Server Express)
- xUnit para las pruebas automáticas

## Requisitos previos
- [.NET SDK 10](https://dotnet.microsoft.com/download)
- SQL Server o SQL Server Express, con SQL Server Management Studio (SSMS) o `sqlcmd`
- Git

## Instalación
```
git clone https://github.com/pbat0127/averias-unphu.git
cd averias-unphu
dotnet restore
```

## Base de datos
Ejecute los scripts de la carpeta `db` en orden, desde SSMS (abrir y pulsar F5) o con `sqlcmd`:
```
sqlcmd -S localhost -E -i db/01_esquema.sql
sqlcmd -S localhost -E -i db/02_catalogos.sql
sqlcmd -S localhost -E -i db/03_datos_prueba.sql
sqlcmd -S localhost -E -i db/04_consulta_solicitudes_activas.sql
```

| Script | Qué hace |
|---|---|
| `01_esquema.sql` | Crea la base de datos `AveriasUnphu` y sus tablas. |
| `02_catalogos.sql` | Carga aulas, categorías de equipo y usuarios de prueba. |
| `03_datos_prueba.sql` | Carga solicitudes de prueba (borra las que haya). Solo para desarrollo. |
| `04_consulta_solicitudes_activas.sql` | Consulta de solicitudes activas por aula y categoría (base de la validación de duplicados). No modifica datos. |

Con SQL Server Express use `-S localhost\SQLEXPRESS`. El modelo está explicado en [docs/modelo-de-datos.md](docs/modelo-de-datos.md)
y las reglas de duplicidad, prioridad y estados en [docs/reglas-de-negocio.md](docs/reglas-de-negocio.md).

## Ejecución
```
dotnet run --project src/AveriasUnphu.Web
```
Abra http://localhost:5080.

Si su SQL Server no es `localhost` (por ejemplo, SQL Server Express), cambie la cadena de conexión
`AveriasUnphu` en `src/AveriasUnphu.Web/appsettings.json`, por ejemplo `Server=localhost\\SQLEXPRESS;...`
(en JSON la barra invertida se escribe doble).

## Inicio de sesión

Al abrir la aplicación se pide **correo y contraseña**. Usuarios de prueba (los carga `db/02_catalogos.sql`):

| Correo | Perfil | Qué puede hacer |
|---|---|---|
| `docente.prueba@averias.local` | Reportante | Reportar averías |
| `estudiante.prueba@averias.local` | Reportante | Reportar averías |
| `tecnico.prueba@averias.local` | Mantenimiento | Ver la bandeja y cambiar estados |
| `coordinador.prueba@averias.local` | Mantenimiento | Ver la bandeja y cambiar estados |

Contraseña de prueba de los cuatro: `Prueba2026!` (solo para desarrollo y demostración).
La base de datos guarda únicamente un hash PBKDF2-SHA256 con sal de cada contraseña (`usuarios.clave_hash`).
La sesión se guarda en una cookie cifrada (`HttpOnly`, `SameSite=Strict`) que vence a las 8 horas.

### Cómo se usa
1. **Reportar avería** (perfil Reportante): elija el aula, el equipo, el impacto en la clase y describa la avería.
   El reporte queda a nombre del usuario de la sesión.
   El sistema asigna la prioridad (Alta, Media o Baja) según el equipo y el impacto.
2. Si ya hay una solicitud **activa** (Pendiente o En proceso) para esa aula y categoría, el formulario lo avisa
   y no deja enviar. Si el envío llega al servidor igual, se muestra la vista de bloqueo con la solicitud vigente.
3. **Bandeja de mantenimiento** (perfil Mantenimiento, `/bandeja.html`): lista las solicitudes por prioridad,
   con filtros por estado, aula y equipo. Los botones **Iniciar reparación** y **Marcar resuelta** avanzan el estado;
   al resolver se puede dejar un comentario de lo que se hizo. **Desestimar** cierra una solicitud que no tiene sentido,
   siempre con la razón. Cada solicitud cerrada muestra el comentario, quién la cerró y cuándo.

Cada perfil solo ve su página. La API también lo controla: sin sesión responde **401** y,
si el perfil no tiene permiso, **403**.

## API
| Método y ruta | Qué hace |
|---|---|
| `POST /api/sesion` | Inicia sesión: `{ "correo": "...", "clave": "..." }`. **200** con el usuario y su perfil, **401** si el correo o la contraseña no son correctos. |
| `GET /api/sesion` | Usuario de la sesión actual (**401** si no hay sesión). |
| `POST /api/sesion/salir` | Cierra la sesión. |
| `GET /api/catalogos/aulas` | Aulas y laboratorios. |
| `GET /api/catalogos/categorias` | Categorías de equipo con su criticidad. |
| `GET /api/catalogos/usuarios?perfil=Reportante` | Usuarios, filtrados por perfil. |
| `GET /api/solicitudes/validar?aulaId=1&categoriaId=1` | Reportante. Dice si ya hay una solicitud activa para esa aula y categoría. |
| `POST /api/solicitudes` | Reportante. Registra una avería a nombre del usuario de la sesión. Valida duplicados antes de guardar: **201** si se registró, **409** con la solicitud vigente si es duplicado, **400** si faltan datos. |
| `GET /api/solicitudes/{id}` | Una solicitud por su número. |
| `GET /api/solicitudes?estado=activas&aulaId=1&categoriaId=1` | Mantenimiento. Bandeja: solicitudes ordenadas por prioridad (Alta, Media, Baja) y antigüedad. `estado` puede ser `activas`, `Pendiente`, `En proceso`, `Resuelta` o `Desestimada`; sin filtros, todas. |
| `PATCH /api/solicitudes/{id}/estado` | Mantenimiento. Avanza el estado un paso: `{ "estado": "En proceso" }` o `{ "estado": "Resuelta", "comentario": "Se cambió la lámpara." }` (comentario opcional). Desestima con la razón obligatoria: `{ "estado": "Desestimada", "comentario": "No es una avería: ..." }`. |

## Pruebas
```
dotnet test
```
Las pruebas no necesitan SQL Server: usan datos en memoria que se comportan como la base de datos.
Cubren los casos funcionales P-01 a P-04, las reglas de duplicidad, la prioridad, los cambios de estado,
el inicio de sesión y los permisos por perfil.
También se ejecutan en GitHub Actions en cada push y pull request.

Para recopilar las evidencias de cada tarea, siga [docs/evidencias.md](docs/evidencias.md).

## Estructura
```
db/                       Scripts de SQL Server, en el orden en que se ejecutan
docs/                     Modelo de datos, reglas de negocio y guía de evidencias
src/AveriasUnphu.Web/     Aplicación web (API y páginas en wwwroot)
tests/AveriasUnphu.Pruebas/  Pruebas automáticas (xUnit)
.github/workflows/        Pruebas en GitHub Actions
```

## Historial
Las versiones `v0.1` a `v0.3` son el prototipo en Node.js que se usó en la exposición de la Unidad 3.
A partir de aquí el proyecto continúa en ASP.NET Core y SQL Server.
