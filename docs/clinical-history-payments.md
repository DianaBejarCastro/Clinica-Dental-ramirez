# Historial compartido, documento clínico y cobros — punto de continuación

## Fuente implementada, pendiente de validación

- `ClinicalHistoryDocumentService` y `ClinicalHistoryDocumentRenderer` construyen el PDF desde registros existentes, con autoría y primera atención clínica. `ClinicalHistoryDocumentsController` exige permiso y acceso al paciente, devuelve contenido privado sin caché y registra las acciones de documento.
- `ClinicalDocumentActions` y `PdfPages` integran vista previa, descarga e impresión. Los blobs se revocan al cerrar, cambiar de paciente o sesión. `SharedClinicalHistory` reutiliza las mismas secciones para la consulta longitudinal.
- `ChartingAccess.SharedPatient` permite lectura clínica dentro de la clínica del profesional. Las escrituras conservan sus comprobaciones originales. Los borradores SOAP de otros profesionales no se incluyen. La implementación falla cerrada si hay varias clínicas: no implementa selección de tenant.
- `ChargeService`, `ChargesController`, `DoctorChargesController` y `ChargesPanel` conectan cobros sin consulta, abonos y saldo efectivo. Caja confirma antes de registrar. Los doctores requieren relación directa con el paciente para consultar o corregir cobros.
- `FinancialLedger` calcula importes efectivos sin sobrescribir pagos ni totales originales. Las correcciones exigen contraseña vigente, motivo, importe previo coincidente e idempotencia. Se almacenan como registros inmutables y auditados; los intentos de contraseña fallidos se limitan.

## Migración preparada, NO aplicada

`20261127010000_AddStandaloneChargesAndCorrections.cs`, su Designer y el snapshot:

- permiten `TreatmentPlanId` nulo y agregan paciente, clínica, registrador, concepto e idempotencia a la cuenta existente;
- crean `FinancialCorrections`, con FK a cuenta, pago opcional y doctor, todas RESTRICT;
- conceden los permisos existentes `payments.view` y `payments.create` al rol DOCTOR. Los servicios de caja conservan controles adicionales de rol;
- no actualizan importes históricos ni eliminan registros. `Down` rechaza una reversión automática que destruiría información financiera.

El Designer y el snapshot fueron editados en fuente, sin generación ni comprobación EF ejecutada. Antes de aplicar, revisar correspondencia del modelo, SQL, permisos y estrategia de respaldo en un entorno aislado. La migración anterior de radiografías es preexistente y no se aplicó tampoco.

## Trabajo pendiente obligatorio

No se ejecutaron pruebas, compilaciones, Docker ni operaciones de datos por instrucción del usuario. No hay validación de compilación, traducción de consultas EF, impresión nativa ni integración extremo a extremo de estos cambios. Falta revisión independiente de seguridad/QA y ampliar las pruebas de cobros y autorización compartida. No considerar el módulo validado para producción.

Siguiente paso: compilar frontend y backend cuando se autorice, revisar el modelo de migración y ejecutar pruebas enfocadas con una base desechable y datos sintéticos. Nunca usar Neon ni datos clínicos reales para estas comprobaciones.

## Comprobaciones manuales posteriores

1. Abrir historial y PDF con dos doctores de la misma clínica; comprobar autoría, primera atención y ausencia de borradores ajenos. Denegar acceso sin permisos, fuera de clínica y con usuario inactivo.
2. Abrir, ampliar, descargar e imprimir el PDF en navegadores compatibles; cambiar de paciente y cerrar sesión durante la carga. No debe quedar contenido del paciente anterior.
3. Crear un cobro antes de una consulta, con abono cero, parcial y completo; comprobar saldo, confirmación y ausencia de encuentro clínico nuevo.
4. Reintentar una petición con la misma clave; no debe duplicarse. Rechazar clave reutilizada con otro contenido, decimales inválidos y abonos superiores al saldo.
5. Confirmar que caja no puede corregir ni borrar registros. Un doctor sin relación directa tampoco puede acceder a la cuenta por URL.
6. Corregir total y pago con contraseña incorrecta/correcta; verificar límite de intentos, motivo, autor y fecha, conservación de originales y rechazo de saldos inconsistentes y cambios concurrentes.
7. Comprobar permisos tras renovar sesión y que el doctor no puede entrar a los endpoints generales de caja.

Los resúmenes antiguos basados en planes y el portal financiero del paciente siguen siendo vistas de planes; los cargos independientes se consultan en «Cobros y abonos» / «Cobros de mis pacientes». La impresión nativa depende del soporte PDF del navegador. SILO no participa en la generación del documento y no se modificó su configuración.
