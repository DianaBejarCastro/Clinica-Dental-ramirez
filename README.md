# Clínica Dental RAMÍREZ

Sistema de gestión odontológica con frontend React/TypeScript y API ASP.NET Core 10, EF Core y PostgreSQL 18. Incluye administración, autenticación y permisos, pacientes, citas, atención e historial clínico, odontograma, inventario y caja. Las radiografías privadas usan almacenamiento compatible con S3/MinIO.

## Requisitos

- Node.js 24 y pnpm 11.9.0.
- .NET SDK 10.0.400 o parche compatible según `global.json`.
- PostgreSQL 18; Docker y Docker Compose para el entorno local.
- Servicio S3/MinIO privado y TLS para habilitar radiografías; consultar [radiographs.md](docs/radiographs.md).

Se conservan los archivos lock de pnpm y NuGet. No se incluyen dependencias instaladas, bases de datos ni credenciales.

## Configuración e instalación local

1. Copiar `.env.example` a `.env` únicamente si no existe. Establecer `POSTGRES_PASSWORD`, `JWT_SECRET` (al menos 48 caracteres aleatorios), `BOOTSTRAP_ADMIN_EMAIL` y `BOOTSTRAP_ADMIN_PASSWORD` (12–128 caracteres). Los valores de ejemplo no son credenciales utilizables.
2. Para usar los scripts locales de inicialización, configurar `POSTGRES_PORT=5434`: esos scripts conectan a `localhost:5434`. Los contenedores conectan a `postgres:5432`.
3. Restaurar las dependencias y compilar desde la raíz:

```powershell
pnpm install --frozen-lockfile
dotnet restore
dotnet tool restore --tool-manifest dotnet-tools.json
pnpm build
dotnet build
```

4. Para una instalación nueva, iniciar PostgreSQL y aplicar explícitamente las migraciones y los seeds:

```powershell
docker compose up -d postgres
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/initialize-identity.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/initialize-clinic.ps1
docker compose up -d --build
```

Los scripts aplican migraciones pendientes; no son una operación de arranque habitual. Revisar primero el destino, las migraciones y el respaldo cuando la base ya contenga datos. El seed de identidad crea roles, permisos y un administrador inicial solo si no existen usuarios. El seed de clínica crea los catálogos iniciales sin restablecer personalizaciones. No se crean pacientes, doctores ni registros clínicos de ejemplo. La API no aplica migraciones automáticamente al arrancar.

No sobrescribir un `.env` existente ni eliminar volúmenes con datos. Cambiar la contraseña en el entorno no cambia la contraseña de un volumen PostgreSQL ya inicializado.

## Ejecución local

| Servicio | Dirección predeterminada |
| --- | --- |
| Aplicación | http://localhost:5173 |
| API | http://localhost:5000 |
| Estado del proceso | http://localhost:5000/health |
| Disponibilidad de PostgreSQL | http://localhost:5000/health/ready |
| Swagger, solo en Development | http://localhost:5000/swagger |

Docker Compose proporciona un entorno local: usa Vite y `ASPNETCORE_ENVIRONMENT=Development`, publica puertos en localhost y conserva los volúmenes. No es una configuración de producción.

Fuera de Docker, ejecutar `pnpm dev` para frontend. Para la API, suministrar las variables de proceso, configurar `POSTGRES_HOST=localhost` y el puerto publicado de PostgreSQL, y ejecutar `dotnet run --project apps/api`. La API no carga `.env` automáticamente. Mantener CORS y las URLs del frontend/API coherentes.

## Compilación y despliegue

```powershell
pnpm build
dotnet publish apps/api/ClinicaRamirez.Api.csproj -c Release
```

El frontend estático se genera en `apps/web/dist`. Servirlo con HTTPS y el fallback de aplicación correspondiente; `apps/web/vercel.json` conserva la configuración existente de Vercel. El Dockerfile de API publica una imagen de runtime sin SDK y con usuario no privilegiado. No usar el servidor Vite de desarrollo como servidor de producción.

Consultar [la guía de despliegue](docs/deployment.md) para conexión segura a PostgreSQL, migraciones controladas, dominios, CORS, cookies, persistencia y puesta en marcha. Configurar las variables `VITE_*` antes de compilar; son públicas y nunca deben contener secretos. El backend requiere secretos privados independientes y HTTPS. Para almacenamiento radiográfico privado, seguir [la guía de radiografías](docs/radiographs.md) y el overlay optativo `docker-compose.radiographs.yml`.

## Operación y mantenimiento

- Conservar respaldos de PostgreSQL y del almacenamiento radiográfico en ubicaciones privadas externas al código y al paquete distribuido.
- Conservar todas las migraciones EF Core en `apps/api/Persistence/Migrations`; no modificar las ya aplicadas ni borrar historial clínico.
- Las credenciales iniciales se suministran solo durante el aprovisionamiento. No publicar `.env`, claves, tokens, certificados privados ni registros de pacientes.
- Las fuentes de pruebas automatizadas y sus dependencias se mantienen para mantenimiento; no son un requisito para operar el servicio. Sus datos de ejecución no se distribuyen.
- Los recursos tipográficos incluidos conservan sus licencias OFL junto a los archivos de fuente.

## Documentación técnica

- [Despliegue y operación](docs/deployment.md).
- [Radiografías y almacenamiento privado](docs/radiographs.md).
- [Autenticación y sesiones](docs/architecture/authentication.md).
- [Administración y horarios](docs/architecture/clinic-administration.md).
- [Eliminación protegida y conservación](docs/architecture/protected-deletion.md).
- [Modelo de identidad](docs/database/identity-schema.md) y [modelo administrativo](docs/database/clinic-administration-schema.md).
- [Inventario clínico](docs/clinical-inventory.md) y [historial y pagos](docs/clinical-history-payments.md).
- [Alcance y pendientes de documentos clínicos](docs/clinical-document-forms.md).
- [Google Maps](docs/google-maps.md), [acceso de pacientes con Google](docs/google-patient-sign-in.md) y [galería multimedia](docs/multimedia-gallery.md).
