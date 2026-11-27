# Documentos clínicos: implementación y pendientes

## Cambios en esta etapa

Se conserva la consulta autorizada existente y el visor PDF. Se agregan selección de secciones individuales, presentación tabular A4, representación gráfica por pieza con el catálogo FDI y conteo de hallazgos reales, y formato de instantes en `America/La_Paz` mediante `TimeZoneInfo`. No se modifican timestamps almacenados ni fechas de adquisición/nacimiento.

El catálogo actual de clínica no contiene timezone: se reutiliza el valor predeterminado de Bolivia ya empleado en citas. La lógica se centraliza en `ClinicalDocumentDates`; si se introduce timezone configurable deberá resolverse desde el contexto de clínica.

Se reutilizan paciente/usuario, revisiones médicas, episodios/anamnesis, encuentros, SOAP y adendas, odontogramas y superficies, periodontogramas, planes y estudios radiográficos. No se cargan importes, imágenes privadas ni URLs de SILO. Se conserva el logo configurado, sin copiar marcas de los formularios fotografiados.

## No terminado

- Símbolos clínicos y superficies dibujados sobre cada pieza. La gráfica actual muestra FDI y número de hallazgos; la tabla conserva superficies, diagnóstico y observaciones. No equivale todavía a la gráfica completa solicitada.
- Plantillas específicas con tablas semánticas de procedimientos, medidas periodontales y campos identificativos; la tabla genérica es una base, no el diseño final de todas las fichas.
- Captura estructurada/versionada de antecedentes familiares, cirugías, reacciones a anestesia, sangrado y hábitos; antes debe definirse la reutilización del formulario médico vigente.
- Evaluaciones de ortodoncia (incluyendo Bolton/modelos), planificación implantológica y quirúrgica. No se agregaron campos especulativos ni valores clínicos por defecto.
- Consentimientos configurables y autorizaciones, sus estados, autores, revisiones y firma documentada. No se copió texto legal de terceros ni se simuló firma.
- Disponibilidad dinámica de documentos por registros existentes: actualmente el selector ofrece categorías y el servidor rechaza categorías vacías.
- Revisión independiente de seguridad, pruebas automatizadas actualizadas y verificación visual de páginas A4, narrativas largas, símbolos, tipografía y dispositivos.

No se crearon entidades ni migraciones en esta etapa. Las migraciones anteriores de radiografías y cobros permanecen intactas y sin ejecutar. No se accedió a ninguna base ni almacenamiento.

## Verificación manual pendiente (no ejecutada)

Desde la raíz, una vez autorizado el consumo de recursos:

```powershell
pnpm --dir apps/web test src/test/ClinicalDocument.test.tsx src/test/PrivateDocumentApi.test.ts
pnpm --dir apps/web build
dotnet build apps/api/ClinicaRamirez.Api.csproj
git diff --check
```

Las pruebas existentes pueden requerir actualizar expectativas de URL por `form=complete`; no se han ejecutado. No ejecutar suites de integración hasta confirmar que usan una base desechable aislada, nunca Neon ni la base clínica local.

Secuencia funcional con datos sintéticos: abrir expediente completo; contrastar nombre/autor/fechas; verificar que 27/11/2026 21:26 UTC se presenta 27/11/2026 17:26 (hora Bolivia); comparar cada hallazgo FDI y superficie; probar documentos individuales vacíos y poblados; cambiar rápidamente paciente/documento; cerrar sesión durante carga; descargar/imprimir A4; revisar notas extensas; intentar acceso sin permiso y a otra clínica. La ausencia de un registro no debe aparecer como resultado negativo.

Siguiente paso de implementación: sustituir la tabla genérica por DTOs y bloques semánticos de cada ficha, completar las superficies gráficas y después definir los registros especializados con revisión clínica y de seguridad antes de preparar nueva migración.

## Continuación: presentación del historial compartido

La vista de tratamientos conserva la consulta de todos los episodios del paciente. Cada plan muestra sus procedimientos en una tabla semántica con pieza/superficie, cantidad, estado y última actualización. La fecha de registro del plan y las actualizaciones se presentan con hora de Bolivia (UTC−4). El profesional se identifica como responsable del episodio; no se atribuye la autoría de cada procedimiento cuando el contrato no la proporciona.

Las secciones del historial se presentan como bloques desplegables con el contenido original, sin reinterpretar sus líneas ni alterar notas firmadas. En pantallas estrechas, la tabla tiene desplazamiento horizontal propio y acceso por teclado. No se modificaron permisos, importes, PDF, datos persistidos ni migraciones en esta continuación.

Pendiente de comprobación manual: tablas con varios episodios y planes, descripciones largas, teclado, pantallas pequeñas y atribución profesional. No se ejecutaron pruebas ni compilaciones por indicación del usuario. Siguen pendientes las fichas especializadas estructuradas y las mejoras gráficas del PDF descritas arriba; esta presentación no sustituye esos registros.
