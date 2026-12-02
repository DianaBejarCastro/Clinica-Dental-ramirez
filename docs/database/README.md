# PostgreSQL

PostgreSQL 18. La configuración se suministra por entorno; no se distribuyen bases ni credenciales. Entre contenedores PostgreSQL usa el puerto 5432. El puerto del host lo controla POSTGRES_PORT; los scripts locales initialize-* esperan localhost:5434.

El modelo vigente está en AppDbContext y las configuraciones de apps/api/Persistence. Conservar todas las migraciones de apps/api/Persistence/Migrations. Las migraciones y los seeds se ejecutan explícitamente, siguiendo la guía raíz y la [guía de despliegue](../deployment.md).

Consultar el [modelo de identidad](identity-schema.md) y el [modelo administrativo](clinic-administration-schema.md). Cambiar las variables de inicialización no cambia las credenciales de un volumen existente. No eliminar volúmenes con datos; almacenar respaldos privados fuera del paquete de aplicación.
