
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using ProyectoFinalBioquimia_G1.EF;

namespace ProyectoFinalBioquimia_G1.Services
{
    public static class ReporteRegulatorioService
    {
        private static readonly Color Verde =
            Color.FromRgb(25, 135, 84);

        private static readonly Color Gris =
            Color.FromRgb(242, 244, 246);

        #region Generacion de PDF

        public static byte[] GenerarPdf(
            TB_Prototipo prototipo,
            TB_RegistroRegulatorio registro)
        {
            if (prototipo == null || registro == null)
            {
                throw new InvalidOperationException(
                    "No existen datos regulatorios para exportar.");
            }

            var documento = new Document();

            documento.Info.Title = "Ficha regulatoria";
            documento.Info.Author = "Bioquimia S.R.L.";
            documento.Info.Subject = prototipo.NombrePrototipo;

            var estilo = documento.Styles["Normal"];
            estilo.Font.Name = "Arial";
            estilo.Font.Size = 10;
            estilo.ParagraphFormat.SpaceAfter = Unit.FromPoint(5);

            var seccion = documento.AddSection();

            seccion.PageSetup.PageFormat = PageFormat.A4;
            seccion.PageSetup.TopMargin = Unit.FromCentimeter(2);
            seccion.PageSetup.BottomMargin = Unit.FromCentimeter(2);
            seccion.PageSetup.LeftMargin = Unit.FromCentimeter(2);
            seccion.PageSetup.RightMargin = Unit.FromCentimeter(2);

            // Encabezado
            var encabezado = seccion.Headers.Primary.AddParagraph(
                "BIOQUIMIA S.R.L. | Cumplimiento regulatorio");

            encabezado.Format.Font.Size = 9;
            encabezado.Format.Font.Color = Verde;

            // Pie de pagina
            var pie = seccion.Footers.Primary.AddParagraph();

            pie.Format.Alignment = ParagraphAlignment.Center;
            pie.Format.Font.Size = 8;
            pie.AddText("Bioquimia S.R.L. | Página ");
            pie.AddPageField();
            pie.AddText(" de ");
            pie.AddNumPagesField();

            // Titulo
            var titulo = seccion.AddParagraph(
                "Ficha regulatoria del prototipo");

            titulo.Format.Font.Size = 22;
            titulo.Format.Font.Bold = true;
            titulo.Format.Font.Color = Verde;
            titulo.Format.SpaceAfter = Unit.FromPoint(10);

            seccion.AddParagraph(
                "Fecha de generación: " +
                DateTime.Now.ToString("dd/MM/yyyy HH:mm"));

            // 1. Informacion general
            AgregarTitulo(seccion, "1. Información del prototipo");

            var informacion = CrearTabla(
                seccion,
                new[] { 5.0, 12.0 },
                new[] { "Campo", "Información" });

            AgregarFila(informacion,
                "Código", prototipo.IdPrototipo.ToString());

            AgregarFila(informacion,
                "Nombre", prototipo.NombrePrototipo);

            AgregarFila(informacion,
                "Descripción", prototipo.Descripcion);

            AgregarFila(informacion,
                "Características del envase",
                prototipo.CaracteristicasEnvase);

            AgregarFila(informacion,
                "Estado del prototipo",
                prototipo.TB_EstadoPrototipo != null
                    ? prototipo.TB_EstadoPrototipo.NombreEstado
                    : "No disponible");

            // 2. Formula
            AgregarTitulo(seccion, "2. Fórmula del prototipo");

            var formula = CrearTabla(
                seccion,
                new[] { 7.0, 7.0, 3.0 },
                new[] { "Ingrediente", "Función", "Porcentaje" });

            var ingredientes = prototipo.TB_PrototipoIngrediente
                .OrderByDescending(i => i.Porcentaje)
                .ToList();

            foreach (var ingrediente in ingredientes)
            {
                AgregarFila(
                    formula,
                    ingrediente.TB_Ingrediente != null
                        ? ingrediente.TB_Ingrediente.NombreIngrediente
                        : "No disponible",
                    ingrediente.TB_Ingrediente != null
                        ? ingrediente.TB_Ingrediente.Funcion
                        : "No disponible",
                    ingrediente.Porcentaje.ToString("0.##") + " %");
            }

            if (!ingredientes.Any())
            {
                AgregarFila(formula,
                    "Sin ingredientes registrados", "-", "-");
            }
            else
            {
                AgregarFila(formula,
                    "Total",
                    "",
                    ingredientes.Sum(i => i.Porcentaje)
                        .ToString("0.##") + " %");
            }

            // 3. Registro sanitario
            AgregarTitulo(seccion, "3. Registro sanitario");

            var sanitario = CrearTabla(
                seccion,
                new[] { 5.0, 12.0 },
                new[] { "Campo", "Información" });

            AgregarFila(sanitario,
                "Número de registro", registro.NumeroRegistro);

            AgregarFila(sanitario,
                "Fecha de emisión",
                registro.FechaEmision.ToString("dd/MM/yyyy"));

            AgregarFila(sanitario,
                "Fecha de vencimiento",
                registro.FechaVencimiento.ToString("dd/MM/yyyy"));

            AgregarFila(sanitario,
                "Estado regulatorio",
                RegulatorioService.CalcularEstado(registro));

            // 4. Checklist
            AgregarTitulo(seccion, "4. Checklist de etiquetado");

            var checklist = CrearTabla(
                seccion,
                new[] { 12.0, 5.0 },
                new[] { "Requisito", "Cumplimiento" });

            AgregarChecklist(checklist,
                "Nombre del producto",
                registro.EtiquetaNombreProducto);

            AgregarChecklist(checklist,
                "Ingredientes",
                registro.EtiquetaIngredientes);

            AgregarChecklist(checklist,
                "Advertencias",
                registro.EtiquetaAdvertencias);

            AgregarChecklist(checklist,
                "Instrucciones de uso",
                registro.EtiquetaInstrucciones);

            AgregarChecklist(checklist,
                "Contenido neto",
                registro.EtiquetaContenidoNeto);

            AgregarChecklist(checklist,
                "Número de lote",
                registro.EtiquetaLote);

            AgregarChecklist(checklist,
                "Información del fabricante",
                registro.EtiquetaFabricante);

            AgregarChecklist(checklist,
                "Fecha de vencimiento",
                registro.EtiquetaFechaVencimiento);

            // 5. Ficha de seguridad
            AgregarTitulo(seccion, "5. Ficha de seguridad (SDS)");

            AgregarCampo(seccion,
                "Identificación de peligros",
                registro.SdsPeligros);

            AgregarCampo(seccion,
                "Primeros auxilios",
                registro.SdsPrimerosAuxilios);

            AgregarCampo(seccion,
                "Condiciones de almacenamiento",
                registro.SdsAlmacenamiento);

            AgregarCampo(seccion,
                "Fecha de revisión",
                registro.SdsFechaRevision.HasValue
                    ? registro.SdsFechaRevision.Value
                        .ToString("dd/MM/yyyy")
                    : "No registrada");

            // Generar archivo PDF
            var renderer = new PdfDocumentRenderer();

            renderer.Document = documento;
            renderer.RenderDocument();

            using (var memoria = new MemoryStream())
            {
                renderer.PdfDocument.Save(memoria, false);
                return memoria.ToArray();
            }
        }

        #endregion

        #region Generacion de CSV

        public static byte[] GenerarCsv(
            IEnumerable<TB_RegistroRegulatorio> registros)
        {
            var contenido = new StringBuilder();

            contenido.AppendLine(
                "Prototipo;Numero de registro;" +
                "Fecha de emision;Fecha de vencimiento;Estado");

            foreach (var registro in registros)
            {
                string nombre = registro.TB_Prototipo != null
                    ? registro.TB_Prototipo.NombrePrototipo
                    : "No disponible";

                contenido.AppendLine(string.Join(";", new[]
                {
                    EscaparCsv(nombre),
                    EscaparCsv(registro.NumeroRegistro),

                    EscaparCsv(registro.FechaEmision.ToString(
                        "dd/MM/yyyy", CultureInfo.InvariantCulture)),

                    EscaparCsv(registro.FechaVencimiento.ToString(
                        "dd/MM/yyyy", CultureInfo.InvariantCulture)),

                    EscaparCsv(
                        RegulatorioService.CalcularEstado(registro))
                }));
            }

            // UTF-8 con BOM para compatibilidad con Excel.
            var encoding = new UTF8Encoding(true);

            return encoding.GetPreamble()
                .Concat(encoding.GetBytes(contenido.ToString()))
                .ToArray();
        }

        private static string EscaparCsv(string valor)
        {
            valor = valor ?? string.Empty;

            string texto = valor.TrimStart();

            // Evitar que Excel interprete datos como formulas.
            if (texto.StartsWith("=") ||
                texto.StartsWith("+") ||
                texto.StartsWith("-") ||
                texto.StartsWith("@") ||
                valor.StartsWith("\t") ||
                valor.StartsWith("\r") ||
                valor.StartsWith("\n"))
            {
                valor = "'" + valor;
            }

            return "\"" + valor.Replace("\"", "\"\"") + "\"";
        }

        #endregion

        #region Metodos auxiliares PDF

        private static void AgregarTitulo(
            Section seccion,
            string texto)
        {
            var parrafo = seccion.AddParagraph(texto);

            parrafo.Format.Font.Size = 13;
            parrafo.Format.Font.Bold = true;
            parrafo.Format.Font.Color = Verde;
            parrafo.Format.SpaceBefore = Unit.FromPoint(14);
            parrafo.Format.SpaceAfter = Unit.FromPoint(6);
            parrafo.Format.KeepWithNext = true;
        }

        private static Table CrearTabla(
            Section seccion,
            double[] anchos,
            string[] encabezados)
        {
            var tabla = seccion.AddTable();

            tabla.Borders.Width = Unit.FromPoint(0.5);
            tabla.Borders.Color = Colors.LightGray;

            tabla.TopPadding = Unit.FromPoint(4);
            tabla.BottomPadding = Unit.FromPoint(4);

            foreach (double ancho in anchos)
            {
                tabla.AddColumn(Unit.FromCentimeter(ancho));
            }

            var fila = tabla.AddRow();

            fila.HeadingFormat = true;
            fila.Shading.Color = Verde;
            fila.Format.Font.Bold = true;
            fila.Format.Font.Color = Colors.White;

            for (int i = 0; i < encabezados.Length; i++)
            {
                fila.Cells[i].AddParagraph(encabezados[i]);
            }

            return tabla;
        }

        private static Row AgregarFila(
            Table tabla,
            params string[] valores)
        {
            var fila = tabla.AddRow();

            if (tabla.Rows.Count % 2 == 0)
            {
                fila.Shading.Color = Gris;
            }

            for (int i = 0; i < valores.Length; i++)
            {
                fila.Cells[i].AddParagraph(
                    string.IsNullOrWhiteSpace(valores[i])
                        ? "-"
                        : valores[i]);

                fila.Cells[i].VerticalAlignment =
                    VerticalAlignment.Center;
            }

            return fila;
        }

        private static void AgregarChecklist(
            Table tabla,
            string requisito,
            bool cumple)
        {
            var fila = AgregarFila(
                tabla,
                requisito,
                cumple ? "Cumple" : "No cumple");

            fila.Cells[1].Format.Font.Bold = true;

            fila.Cells[1].Format.Font.Color = cumple
                ? Verde
                : Colors.DarkRed;
        }

        private static void AgregarCampo(
            Section seccion,
            string nombre,
            string valor)
        {
            var etiqueta = seccion.AddParagraph(nombre);

            etiqueta.Format.Font.Bold = true;
            etiqueta.Format.KeepWithNext = true;

            seccion.AddParagraph(
                string.IsNullOrWhiteSpace(valor)
                    ? "No registrado"
                    : valor);
        }

        #endregion
    }
}
