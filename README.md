# OpenReport Studio

Proyecto independiente para migrar reportes DevExpress a .NET 10 sin dependencia de sus DLL.

Primera fase: importación segura de REPX, modelo editable y exportación PDF. Los formatos Designer.cs y RESX, expresiones complejas, tablas y diseñador Angular se incorporarán posteriormente. No incluir reportes ni datos empresariales confidenciales en este repositorio público.

## Ejecutar

Con SDK .NET 10: `dotnet run --project src/OpenReport.Api`.

El primer prototipo admite etiquetas estáticas y campos simples; no garantiza fidelidad de reportes reales.
