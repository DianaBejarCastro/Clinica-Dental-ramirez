# Arquitectura

Monolito modular ASP.NET Core 10 con frontend React/TypeScript separado y PostgreSQL 18. Los módulos conservan sus responsabilidades dentro de una sola API.

- Controllers: HTTP, autorización y DTOs públicos.
- Application: casos de uso y contratos de los módulos.
- Domain: entidades y reglas de negocio.
- Infrastructure: integraciones y servicios técnicos.
- Persistence: AppDbContext, configuraciones EF Core, migraciones y seeds explícitos.
- DTOs y Middleware: contratos y comportamiento transversal.

La API no aplica migraciones ni seeds durante el arranque normal. Consultar [autenticación](authentication.md), [administración](clinic-administration.md), [eliminación protegida](protected-deletion.md) y [despliegue](../deployment.md).
