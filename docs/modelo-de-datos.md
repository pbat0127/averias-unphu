# Modelo de datos

Tarea 1.1 · Script: [`db/01_esquema.sql`](../db/01_esquema.sql)

![Diagrama entidad-relación](img/diagrama-er.png)

```mermaid
erDiagram
    aulas ||--o{ solicitudes : "tiene"
    categorias_equipo ||--o{ solicitudes : "clasifica"
    usuarios ||--o{ solicitudes : "reporta"
    usuarios |o--o{ solicitudes : "cierra"

    aulas {
        int id PK
        nvarchar codigo UK "202101 a 202112"
        nvarchar nombre
        nvarchar edificio
        nvarchar tipo "Aula o Laboratorio"
        bit activo
    }
    categorias_equipo {
        int id PK
        nvarchar nombre UK "Proyector, Computadora..."
        nvarchar criticidad "Alta, Media o Baja"
        bit activo
    }
    usuarios {
        int id PK
        nvarchar nombre
        nvarchar correo UK
        nvarchar clave_hash "hash PBKDF2 de la contraseña"
        nvarchar perfil "Reportante o Mantenimiento"
        bit activo
    }
    solicitudes {
        int id PK
        int aula_id FK
        int categoria_id FK
        int usuario_id FK
        nvarchar descripcion
        nvarchar impacto "Impide la clase, Afecta parcialmente, No afecta"
        nvarchar prioridad "Alta, Media o Baja"
        nvarchar estado "Pendiente, En proceso, Resuelta o Desestimada"
        datetime2 fecha_reporte
        datetime2 fecha_actualizacion
        datetime2 fecha_resolucion "fecha de cierre"
        nvarchar comentario_cierre "qué se hizo o razón para desestimar"
        int usuario_cierre_id FK "técnico que la cerró"
    }
```

## Tablas

| Tabla | Para qué sirve |
|---|---|
| `aulas` | Aulas y laboratorios donde se reportan averías. El código sigue la numeración de la UNPHU: 202 (edificio y campus) más el número del aula. La versión de prueba carga las aulas 202101 a 202112; todas tienen computadoras y la 202106 es el laboratorio de redes. |
| `categorias_equipo` | Tipos de equipo (proyector, computadora, aire acondicionado...). Su **criticidad** se usa para calcular la prioridad. |
| `usuarios` | Personas que usan el sistema, con su perfil: **Reportante** o **Mantenimiento**. Inician sesión con su correo y su contraseña; solo se guarda el hash de la contraseña (`clave_hash`). |
| `solicitudes` | Cada avería reportada, con su impacto en la clase, prioridad y estado. |

## Reglas que garantiza la base de datos

- **Llaves foráneas:** una solicitud siempre apunta a un aula, una categoría y un usuario que existen.
- **Valores permitidos (CHECK):** tipo de aula, criticidad, perfil, impacto, prioridad y estado solo aceptan los valores de la lista.
- **Una sola solicitud activa por aula y categoría:** el índice único filtrado `ux_solicitudes_una_activa`
  impide dos solicitudes *Pendiente* o *En proceso* para la misma aula y categoría (regla RD-01).
  Las solicitudes *Resueltas* o *Desestimadas* no cuentan, así que la avería se puede volver a reportar.
- **Cierre con trazabilidad:** al cerrar una solicitud se guardan la fecha (`fecha_resolucion`), el comentario
  (`comentario_cierre`) y el técnico que la cerró (`usuario_cierre_id`). Una solicitud *Desestimada* siempre
  lleva la razón (restricción `ck_solicitudes_razon_desestimada`).
