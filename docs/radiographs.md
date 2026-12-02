# Radiografías clínicas privadas

El módulo utiliza las relaciones clínicas existentes y `ChartingAccess` para comprobar el acceso al paciente. No utiliza la galería pública ni su gateway de videos. Los originales se guardan en MinIO; PostgreSQL contiene las relaciones, metadatos y referencias privadas de los archivos.

## Configuración externa

Configurar mediante el proveedor de configuración/secretos del servidor, sin guardar valores reales en Git:

| Clave ASP.NET Core | Valor requerido |
| --- | --- |
| `RadiographStorage__Endpoint` | Host y puerto del servicio MinIO con TLS válido |
| `RadiographStorage__Bucket` | Bucket dedicado, privado y ya existente |
| `RadiographStorage__AccessKey` | Identificador de una cuenta de servicio restringida |
| `RadiographStorage__SecretKey` | Secreto de esa cuenta, suministrado por el gestor de secretos |

La aplicación no crea buckets ni configura credenciales. El adaptador usa TLS y comprueba la política del bucket antes de operar; una política incompatible con el modo privado impide el acceso. La cuenta necesita las operaciones privadas de lectura, escritura y limpieza de cargas incompletas, además de consultar la política del bucket. No conceder acceso anónimo, exposición mediante CDN ni permisos administrativos generales.

## Acceso y conservación

- Listado, carga, vista previa y descarga pasan por la API autenticada y verifican el paciente. No se entregan URLs públicas ni claves de objetos al navegador.
- La fecha de adquisición se registra separadamente de la fecha de carga generada por el servidor.
- Los estudios terminados y sus archivos originales son inmutables; no existe una acción de reemplazo o eliminación de evidencias clínicas.
- La carga utiliza un manifiesto persistente antes de escribir objetos. Las cargas incompletas se reconcilian sin eliminar archivos de estudios terminados. Mantener el proceso de recuperación activo y revisar sus resultados operativos.
- Realizar copias de seguridad coordinadas de PostgreSQL y del bucket privado. No aplicar reglas de expiración a los originales clínicos.

## Formatos y alcance

PNG y JPEG originales, sin recomprimir. Vista previa, ampliación, zoom y descarga del original en el navegador. DICOM y visualización volumétrica CBCT no están implementados: una imagen exportada de un estudio CBCT no equivale a almacenar o visualizar el volumen original.

## Puesta en funcionamiento

1. Revisar la migración aditiva generada y el plan de copia de seguridad. Aplicarla únicamente mediante el procedimiento autorizado del entorno; esta tarea no la aplica.
2. Aprovisionar fuera de la aplicación un bucket privado y la cuenta de servicio restringida, con TLS válido.
3. Suministrar las cuatro claves externas indicadas y reiniciar el backend.
4. Verificar con datos sintéticos la carga de varios archivos, consulta, zoom y descarga; comparar el original descargado con el archivo de entrada.
5. Verificar rechazo de acceso desde un doctor sin relación con el paciente y rechazo de archivos inválidos.
6. Simular fallos de almacenamiento/base de datos en un entorno aislado y comprobar la recuperación de cargas incompletas.

Las pruebas con almacenamiento simulado no certifican conectividad, permisos, privacidad efectiva ni recuperación de un despliegue MinIO real. Estas comprobaciones requieren el entorno configurado.

## Validación pendiente de integración

La migración preparada es `20261122015603_AddPrivateRadiographs`: agrega `RadiographStudies` y `RadiographFiles`, sus índices y relaciones `RESTRICT`; no transforma datos existentes. No se ha aplicado. Su reversión eliminaría esas dos tablas y no debe ejecutarse sobre evidencias clínicas.

Las pruebas unitarias no conectan a PostgreSQL ni MinIO. Antes de activar el módulo, ejecutar en un entorno aislado las pruebas de acceso cruzado paciente/estudio/archivo, carga concurrente con cierre de consulta, recuperación concurrente con publicación `READY`, pérdida de confirmación de commit y rechazo de buckets públicos. La revisión de seguridad realizada fue estática; no sustituye estas pruebas. La comprobación visual en navegador y el recorrido completo con archivos reales también quedan pendientes.

## Activación LOCAL con Docker Compose (PowerShell 7)

Los comandos siguientes son para ejecución manual posterior; no se han iniciado servicios ni aplicado migraciones durante la preparación. Ejecutar desde la raíz del repositorio. El archivo opcional `docker-compose.radiographs.yml` reutiliza la red de Compose, agrega un volumen `minio_data` y publica ambos puertos exclusivamente en `127.0.0.1`. No cambia el servicio PostgreSQL ni su volumen. No usar `down -v`, `volume rm` ni una migración descendente.

### 1. Requisitos y sesión

- Docker Desktop/Compose y SDK .NET 10; `dotnet ef` 10.0.3, ya usado por el proyecto. No instalar herramientas automáticamente.
- Elegir una imagen MinIO aprobada, con etiqueta fija o digest comprobado; no se fija una versión inventada ni se usa `latest`. Verificar disponibilidad, procedencia y avisos de seguridad antes de descargarla.
- Preparar fuera del repositorio `public.crt` y `private.key` en una carpeta protegida. El certificado debe incluir SAN `minio` (API en Compose) y `localhost` (herramientas/navegador en Windows), además de su cadena. La API usa TLS obligatoriamente; no usar `--insecure` ni desactivar validación.
- Preparar un PEM legible por el usuario no-root de la API con **raíces del sistema de la imagen API más la CA local**. No reemplazar las raíces por una sola CA: otras conexiones HTTPS deben conservar su confianza. La CA también debe ser confiable en Windows y en las herramientas de administración MinIO. Puede extraerse el bundle de la imagen API construida con un contenedor temporal, sin arrancar la aplicación:

```powershell
docker create --name radiograph-ca-export --entrypoint /bin/true clinica-ramirez-api:0.3.0
docker cp radiograph-ca-export:/etc/ssl/certs/ca-certificates.crt "$HOME/radiograph-system-roots.pem"
# Conservar el contenedor detenido si no se desea limpiarlo todavía.
$caLocal = Read-Host 'Ruta absoluta de la CA local PEM (no la clave privada)'
$bundle = Join-Path $HOME 'radiograph-ca-bundle.pem'
[IO.File]::WriteAllText($bundle, [IO.File]::ReadAllText("$HOME/radiograph-system-roots.pem") + "`n" + [IO.File]::ReadAllText($caLocal), [Text.UTF8Encoding]::new($false))
```

Usar el **mismo nombre de proyecto Compose y la misma configuración PostgreSQL** del entorno local existente; otro nombre crea volúmenes distintos. No imprimir `docker compose config` completo porque expone variables interpoladas. No leer ni editar `.env`: suministrar las variables en esta sesión desde el gestor de secretos local. Los valores PostgreSQL/JWT deben coincidir con los ya configurados; cambiar la variable de contraseña no cambia la contraseña de un volumen existente.

```powershell
$project = Read-Host 'Nombre EXACTO del proyecto Compose local existente'
if ([string]::IsNullOrWhiteSpace($project)) { throw 'Falta el proyecto existente' }
$emptyConfig = [IO.Path]::GetTempFileName() # vacío: impide cargar .env automáticamente
$dc = @('--project-name', $project, '--env-file', $emptyConfig, '-f', 'docker-compose.yml', '-f', 'docker-compose.radiographs.yml')
foreach ($name in @('POSTGRES_DB','POSTGRES_USER','POSTGRES_PORT','JWT_ISSUER','JWT_AUDIENCE')) {
    [Environment]::SetEnvironmentVariable($name, (Read-Host "Valor local existente de $name"), 'Process')
}
foreach ($name in @('POSTGRES_PASSWORD','JWT_SECRET')) {
    [Environment]::SetEnvironmentVariable($name, (Read-Host $name -MaskInput), 'Process')
}
# Si el entorno existente usa otros puertos/orígenes/variables, suministrar también sus valores.
$env:MINIO_IMAGE = Read-Host 'Imagen MinIO aprobada con tag fijo o digest'
$env:MINIO_ROOT_USER = Read-Host 'Administrador LOCAL de MinIO (no usar para la API)'
$env:MINIO_ROOT_PASSWORD = Read-Host 'Contraseña nueva y fuerte del administrador LOCAL' -MaskInput
$env:MINIO_CERTS_DIR = Read-Host 'Directorio absoluto con public.crt y private.key'
$env:MINIO_CA_BUNDLE = $bundle
$env:RadiographStorage__Bucket = 'radiographs-local'
$env:RadiographStorage__AccessKey = Read-Host 'Access key nueva de la cuenta restringida LOCAL'
$env:RadiographStorage__SecretKey = Read-Host 'Secret key nueva de la cuenta restringida LOCAL' -MaskInput
foreach ($name in @('POSTGRES_DB','POSTGRES_USER','POSTGRES_PORT','POSTGRES_PASSWORD','JWT_SECRET','MINIO_IMAGE','MINIO_ROOT_USER','MINIO_ROOT_PASSWORD','MINIO_CERTS_DIR','MINIO_CA_BUNDLE','RadiographStorage__AccessKey','RadiographStorage__SecretKey')) {
    if ([string]::IsNullOrWhiteSpace([Environment]::GetEnvironmentVariable($name))) { throw "Falta $name" }
}
foreach ($path in @((Join-Path $env:MINIO_CERTS_DIR 'public.crt'), (Join-Path $env:MINIO_CERTS_DIR 'private.key'), $env:MINIO_CA_BUNDLE)) {
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "No existe $path" }
}
docker compose @dc config --quiet
if ($LASTEXITCODE) { throw 'Configuración Compose inválida' }
docker compose @dc up -d --no-deps minio
if ($LASTEXITCODE) { throw 'No se inició MinIO' }
Invoke-WebRequest 'https://localhost:9000/minio/health/live'
```

Los puertos anteriores son los predeterminados del overlay; si se cambian `MINIO_API_PORT` o `MINIO_CONSOLE_PORT`, adaptar las URLs. Nunca pasar las credenciales raíz a `RadiographStorage`. La interpolación de todo el overlay requiere las variables de la API aunque se inicie solamente MinIO.

### 2. Bucket y cuenta de aplicación

En la consola local `https://localhost:9001`, autenticarse como administrador local. Crear `radiographs-local` privado, sin política anónima, sin expiración y sin acceso público. Crear una cuenta de aplicación con las credenciales restringidas de la sesión y asignarle **como política de identidad**, no política del bucket, lo siguiente (adaptar ambos ARN si se cambia el nombre):

```json
{
  "Version": "2012-10-17",
  "Statement": [
    { "Effect": "Allow", "Action": ["s3:GetBucketPolicy", "s3:GetBucketLocation"], "Resource": ["arn:aws:s3:::radiographs-local"] },
    { "Effect": "Allow", "Action": ["s3:PutObject", "s3:GetObject", "s3:DeleteObject", "s3:AbortMultipartUpload"], "Resource": ["arn:aws:s3:::radiographs-local/radiographs/*"] }
  ]
}
```

El adaptador rechaza cualquier política de bucket no vacía. `DeleteObject` se usa solamente para recuperar cargas incompletas. Los originales publicados no se eliminan desde la aplicación. Si la versión elegida no ofrece administración de políticas en la consola, usar su herramienta oficial `mc` siguiendo su documentación; **la creación y comprobación de esa cuenta quedan como requisito**, no asumir que una cuenta raíz o una cuenta sin política sirve. No activar la API hasta comprobar bucket, permisos y TLS.

### 3. Copia y migración explícita, con API detenida

Este procedimiento asume PostgreSQL local ya iniciado y sin escritores externos. Detener la API durante la copia y migración. Si el entorno no está en la migración inmediatamente anterior indicada, detenerse y revisar las pendientes: no aplicar otras migraciones por accidente.

```powershell
docker compose @dc stop api
if ($LASTEXITCODE) { throw 'No se pudo detener la API' }
@'
SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY "MigrationId" DESC LIMIT 1;
'@ | docker compose @dc exec -T postgres sh -c 'psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB"'
if ($LASTEXITCODE) { throw 'No se pudo verificar el historial' }
# Confirmar visualmente: 20261119063236_AddClinicMultimediaGallery.
# Si ya figura AddPrivateRadiographs, NO repetir este procedimiento ni retroceder.
if ((Read-Host 'Escribe la última migración que acabas de verificar') -ne '20261119063236_AddClinicMultimediaGallery') { throw 'Revisar historial antes de continuar' }
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$backup = Join-Path $PWD "database/backups/pre-radiographs-$stamp.dump"
docker compose @dc exec -T postgres sh -c 'pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" -Fc -f /tmp/pre-radiographs.dump'
if ($LASTEXITCODE) { throw 'Falló pg_dump: no migrar' }
docker compose @dc cp postgres:/tmp/pre-radiographs.dump $backup
if ($LASTEXITCODE -or !(Test-Path $backup) -or (Get-Item $backup).Length -eq 0) { throw 'Copia local no disponible' }
docker compose @dc exec -T postgres pg_restore --list /tmp/pre-radiographs.dump
if ($LASTEXITCODE) { throw 'Archivo de respaldo inválido' }
# Revisar la lista; guardar el respaldo protegido. Esto no sustituye un ensayo de restauración aislado.
$env:POSTGRES_HOST = '127.0.0.1'
# POSTGRES_PORT es el puerto publicado real del servicio, no el 5434 por defecto del factory EF.
if ($env:ConnectionStrings__DefaultConnection) { throw 'Usar una sesión sin override de conexión; verificar destino local' }
dotnet build apps/api/ClinicaRamirez.Api.csproj --no-restore
if ($LASTEXITCODE) { throw 'Build fallido' }
dotnet ef migrations has-pending-model-changes --project apps/api --no-build
if ($LASTEXITCODE) { throw 'Modelo y migración no coinciden' }
$sqlReview = Join-Path ([IO.Path]::GetTempPath()) ("radiographs-review-{0}.sql" -f [Guid]::NewGuid())
dotnet ef migrations script 20261119063236_AddClinicMultimediaGallery 20261122015603_AddPrivateRadiographs --project apps/api --no-build --output $sqlReview
if ($LASTEXITCODE) { throw 'No se generó SQL' }
# Revisar el archivo indicado por $sqlReview: solamente las dos tablas nuevas, índices, FKs e historial EF.
if ((Read-Host 'Tras revisar SQL, destino local y respaldo, escribe APLICAR') -ne 'APLICAR') { throw 'No autorizado' }
dotnet ef database update 20261122015603_AddPrivateRadiographs --project apps/api --no-build
if ($LASTEXITCODE) { throw 'Migración fallida: mantener API detenida e investigar; no borrar datos' }
# La API dentro de Docker debe resolver postgres, NO 127.0.0.1.
$env:POSTGRES_HOST = 'postgres'
docker compose @dc up -d --no-deps --build api
if ($LASTEXITCODE) { throw 'No se pudo iniciar la API' }
```

ASP.NET Core (`WebApplication.CreateBuilder`) carga variables de entorno; `__` se convierte en `:`. El overlay entrega las cuatro claves al adaptador existente. Desde el host, en lugar de Compose, el endpoint sería `localhost:9000` y la CA tendría que ser confiable para ese proceso. No reutilizar una conexión remota para ejecutar EF.

### 4. Prueba local con información sintética

1. En la interfaz local, utilizar un paciente **de prueba** relacionado con un doctor activo y una consulta abierta; no utilizar datos clínicos reales. Entrar como ese doctor con permisos `clinical_history.view` y `clinical_history.create`.
2. Generar un PNG sintético en PowerShell Windows (no es una radiografía diagnóstica):

```powershell
Add-Type -AssemblyName System.Drawing
$synthetic = Join-Path $env:TEMP 'radiograph-synthetic.png'
$bitmap = [Drawing.Bitmap]::new(128, 128)
$graphics = [Drawing.Graphics]::FromImage($bitmap)
try {
    $graphics.Clear([Drawing.Color]::Gray)
    $bitmap.Save($synthetic, [Drawing.Imaging.ImageFormat]::Png)
} finally { $graphics.Dispose(); $bitmap.Dispose() }
Get-FileHash -Algorithm SHA256 $synthetic
```

3. Abrir Radiografías, subir ese archivo con fecha de adquisición válida y comprobar listado, vista previa, ampliación/zoom y descarga. Comparar los originales:

```powershell
$downloaded = Read-Host 'Ruta del original descargado desde la aplicación'
if ((Get-FileHash $synthetic -Algorithm SHA256).Hash -ne (Get-FileHash $downloaded -Algorithm SHA256).Hash) { throw 'Los originales no coinciden' }
```

4. Con otro doctor sin relación, comprobar que listado y ruta autenticada del archivo responden 404/403 sin contenido; sin sesión no debe recibirse la imagen. No compartir tokens ni rutas clínicas en logs. Confirmar ausencia de URLs públicas en respuestas.
5. Comprobar formato inválido, consulta cerrada, modo historial solo lectura y almacenamiento no disponible. Las pruebas de concurrencia/commit y recuperación requieren un entorno aislado; no simular fallos sobre registros clínicos existentes.
6. Cerrar esta sesión PowerShell al finalizar para no conservar secretos en variables de proceso. Conservar volúmenes y respaldos; no usar comandos de limpieza destructiva.
