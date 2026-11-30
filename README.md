# OpenReport Studio

Prototipo independiente de DevExpress con ASP.NET Core 10. Importa un subconjunto REPX (etiquetas estáticas), permite cambiar texto y genera PDF básico de una página. No admite todavía datos dinámicos, estilos completos, Unicode, Designer.cs, RESX ni Angular. El exportador temporal se sustituirá por un motor evaluado como FastReport Open Source.

## Ejecutar

`dotnet run --project src/OpenReport.Api`

Abre la URL indicada en consola, carga `examples/simple.repx`, importa y genera PDF. No se ha compilado todavía en el entorno de desarrollo. No subir datos o reportes corporativos a este repositorio público.
