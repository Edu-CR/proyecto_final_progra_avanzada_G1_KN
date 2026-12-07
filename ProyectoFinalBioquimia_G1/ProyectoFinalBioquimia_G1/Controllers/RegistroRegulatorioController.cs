
using System;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using ProyectoFinalBioquimia_G1.EF;
using ProyectoFinalBioquimia_G1.Services;
using ProyectoFinalBioquimia_G1.ViewModels;

namespace ProyectoFinalBioquimia_G1.Controllers
{
    public class RegistroRegulatorioController : Controller
    {
        private const int RolQuimico = 1;
        private const int RolGerente = 2;

        private const string MensajeErrorGenerico =
            "Ocurrió un error inesperado. Intente de nuevo o contacte al administrador.";

        #region Seguridad

        private bool TieneAcceso()
        {
            int idUsuario;
            int idRol;
            bool estadoUsuario;

            return int.TryParse(
                       Convert.ToString(Session["IdUsuarioSession"]),
                       out idUsuario)
                   && int.TryParse(
                       Convert.ToString(Session["RolUsuarioSession"]),
                       out idRol)
                   && bool.TryParse(
                       Convert.ToString(Session["EstadoUsuarioSession"]),
                       out estadoUsuario)
                   && idUsuario > 0
                   && estadoUsuario
                   && (idRol == RolQuimico || idRol == RolGerente);
        }

        private bool EsQuimico()
        {
            return TieneAcceso()
                && Convert.ToInt32(Session["RolUsuarioSession"]) == RolQuimico;
        }

        private bool PuedeModificar(TB_Prototipo prototipo)
        {
            return prototipo != null
                && EsQuimico()
                && prototipo.IdQuimico ==
                    Convert.ToInt32(Session["IdUsuarioSession"])
                && prototipo.TB_EstadoPrototipo != null
                && RegulatorioService.PuedeEditar(
                    prototipo.TB_EstadoPrototipo.NombreEstado);
        }

        #endregion

        #region Listado de registros regulatorios

        [HttpGet]
        public ActionResult Index(string estado = "")
        {
            if (!TieneAcceso())
                return RedirectToAction("Error404", "Error");

            try
            {
                using (var db = new BioquimiaDBEntities())
                {
                    var registros = db.TB_RegistroRegulatorio
                        .Include(r => r.TB_Prototipo)
                        .Include(r => r.TB_Prototipo.TB_EstadoPrototipo)
                        .ToList()
                        .Select(r => ConstruirModelo(r.TB_Prototipo, r))
                        .ToList();

                    if (!string.IsNullOrWhiteSpace(estado))
                    {
                        registros = registros
                            .Where(r => r.EstadoRegulatorio == estado)
                            .ToList();
                    }

                    ViewBag.EstadoSeleccionado = estado;

                    return View(registros
                        .OrderBy(r => r.FechaVencimiento)
                        .ToList());
                }
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(
                    ex, "RegistroRegulatorioController - Index");

                TempData["Error"] = MensajeErrorGenerico;

                return View(new RegistroRegulatorioModel[0]);
            }
        }

        #endregion

        #region Consulta de datos regulatorios

        [HttpGet]
        public ActionResult Detalle(int id)
        {
            if (!TieneAcceso())
                return RedirectToAction("Error404", "Error");

            try
            {
                using (var db = new BioquimiaDBEntities())
                {
                    var prototipo = db.TB_Prototipo
                        .Include(p => p.TB_EstadoPrototipo)
                        .FirstOrDefault(p => p.IdPrototipo == id);

                    if (prototipo == null)
                        return HttpNotFound();

                    var registro = db.TB_RegistroRegulatorio
                        .FirstOrDefault(r => r.IdPrototipo == id);

                    return View(ConstruirModelo(prototipo, registro));
                }
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(
                    ex, "RegistroRegulatorioController - Detalle");

                TempData["Error"] = MensajeErrorGenerico;

                return RedirectToAction("Index");
            }
        }

        #endregion

        #region Registro y edición de datos regulatorios

        [HttpGet]
        public ActionResult Editar(int id)
        {
            if (!EsQuimico())
                return RedirectToAction("Error404", "Error");

            try
            {
                using (var db = new BioquimiaDBEntities())
                {
                    var prototipo = db.TB_Prototipo
                        .Include(p => p.TB_EstadoPrototipo)
                        .FirstOrDefault(p => p.IdPrototipo == id);

                    if (prototipo == null)
                        return HttpNotFound();

                    if (!PuedeModificar(prototipo))
                        return RedirectToAction("Error404", "Error");

                    var registro = db.TB_RegistroRegulatorio
                        .FirstOrDefault(r => r.IdPrototipo == id);

                    return View(ConstruirModelo(prototipo, registro));
                }
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(
                    ex, "RegistroRegulatorioController - Editar GET");

                TempData["Error"] = MensajeErrorGenerico;

                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Editar(RegistroRegulatorioModel modelo)
        {
            if (!EsQuimico())
                return RedirectToAction("Error404", "Error");

            try
            {
                using (var db = new BioquimiaDBEntities())
                using (var transaccion =
                    db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var prototipo = db.TB_Prototipo
                        .Include(p => p.TB_EstadoPrototipo)
                        .FirstOrDefault(p =>
                            p.IdPrototipo == modelo.IdPrototipo);

                    if (prototipo == null)
                        return HttpNotFound();

                    if (!PuedeModificar(prototipo))
                        return RedirectToAction("Error404", "Error");

                    var registro = db.TB_RegistroRegulatorio
                        .FirstOrDefault(r =>
                            r.IdPrototipo == modelo.IdPrototipo);

                    modelo.NombrePrototipo = prototipo.NombrePrototipo;
                    modelo.PuedeEditar = true;
                    modelo.TieneRegistro = registro != null;

                    modelo.EstadoRegulatorio =
                        RegulatorioService.CalcularEstado(registro);

                    modelo.DiasRestantes = registro != null
                        ? (int?)RegulatorioService.CalcularDiasRestantes(
                            registro.FechaVencimiento)
                        : null;

                    ValidarDatos(db, modelo);

                    if (!ModelState.IsValid)
                        return View(modelo);

                    if (registro == null)
                    {
                        registro = new TB_RegistroRegulatorio
                        {
                            IdPrototipo = modelo.IdPrototipo,
                            FechaRegistro = DateTime.Now,
                            FechaAlertaEnviada = null
                        };

                        db.TB_RegistroRegulatorio.Add(registro);
                    }
                    else if (registro.FechaVencimiento.Date !=
                             modelo.FechaVencimiento.Value.Date)
                    {
                        // Una nueva fecha permite enviar una nueva alerta.
                        registro.FechaAlertaEnviada = null;
                    }

                    registro.NumeroRegistro =
                        modelo.NumeroRegistro.Trim();

                    registro.FechaEmision =
                        modelo.FechaEmision.Value.Date;

                    registro.FechaVencimiento =
                        modelo.FechaVencimiento.Value.Date;

                    registro.EtiquetaNombreProducto =
                        modelo.EtiquetaNombreProducto;

                    registro.EtiquetaIngredientes =
                        modelo.EtiquetaIngredientes;

                    registro.EtiquetaAdvertencias =
                        modelo.EtiquetaAdvertencias;

                    registro.EtiquetaInstrucciones =
                        modelo.EtiquetaInstrucciones;

                    registro.EtiquetaContenidoNeto =
                        modelo.EtiquetaContenidoNeto;

                    registro.EtiquetaLote =
                        modelo.EtiquetaLote;

                    registro.EtiquetaFabricante =
                        modelo.EtiquetaFabricante;

                    registro.EtiquetaFechaVencimiento =
                        modelo.EtiquetaFechaVencimiento;

                    registro.SdsPeligros =
                        modelo.SdsPeligros.Trim();

                    registro.SdsPrimerosAuxilios =
                        modelo.SdsPrimerosAuxilios.Trim();

                    registro.SdsAlmacenamiento =
                        modelo.SdsAlmacenamiento.Trim();

                    registro.SdsFechaRevision =
                        modelo.SdsFechaRevision.Value.Date;

                    db.SaveChanges();
                    transaccion.Commit();

                    TempData["Exito"] =
                        "Los datos regulatorios se guardaron correctamente.";

                    string estado =
                        RegulatorioService.CalcularEstado(registro);

                    if (estado == RegulatorioService.Vencido)
                    {
                        TempData["Advertencia"] =
                            "El registro sanitario está vencido.";
                    }
                    else if (estado == RegulatorioService.PorVencer)
                    {
                        int dias = RegulatorioService
                            .CalcularDiasRestantes(
                                registro.FechaVencimiento);

                        TempData["Advertencia"] =
                            "El registro sanitario vence en "
                            + dias + " día(s).";
                    }

                    return RedirectToAction(
                        "Detalle",
                        new { id = modelo.IdPrototipo });
                }
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(
                    ex, "RegistroRegulatorioController - Editar POST");

                TempData["Error"] = MensajeErrorGenerico;

                return RedirectToAction(
                    "Detalle",
                    new { id = modelo.IdPrototipo });
            }
        }

        #endregion

        #region Exportacion de documentos regulatorios

        [HttpGet]
        public ActionResult ExportarPdf(int id)
        {
            if (!TieneAcceso())
                return RedirectToAction("Error404", "Error");

            try
            {
                using (var db = new BioquimiaDBEntities())
                {
                    var prototipo = db.TB_Prototipo
                        .Include(p => p.TB_EstadoPrototipo)
                        .Include(p => p.TB_PrototipoIngrediente
                            .Select(i => i.TB_Ingrediente))
                        .FirstOrDefault(p => p.IdPrototipo == id);

                    if (prototipo == null)
                        return HttpNotFound();

                    var registro = db.TB_RegistroRegulatorio
                        .FirstOrDefault(r => r.IdPrototipo == id);

                    if (registro == null)
                    {
                        TempData["Advertencia"] =
                            "No se puede generar la ficha PDF porque " +
                            "el prototipo no tiene datos regulatorios.";

                        return RedirectToAction(
                            "Detalle", new { id = id });
                    }

                    byte[] archivo =
                        ReporteRegulatorioService.GenerarPdf(
                            prototipo, registro);

                    string nombreArchivo =
                        "Ficha_Regulatoria_" +
                        prototipo.IdPrototipo + ".pdf";

                    return File(
                        archivo,
                        "application/pdf",
                        nombreArchivo);
                }
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(
                    ex,
                    "RegistroRegulatorioController - ExportarPdf");

                TempData["Error"] = MensajeErrorGenerico;

                return RedirectToAction(
                    "Detalle", new { id = id });
            }
        }

        [HttpGet]
        public ActionResult ExportarCsv(string estado = "")
        {
            if (!TieneAcceso())
                return RedirectToAction("Error404", "Error");

            try
            {
                estado = (estado ?? string.Empty).Trim();

                if (!string.IsNullOrWhiteSpace(estado) &&
                    estado != RegulatorioService.Vigente &&
                    estado != RegulatorioService.PorVencer &&
                    estado != RegulatorioService.Vencido)
                {
                    TempData["Advertencia"] =
                        "El estado regulatorio seleccionado no es válido.";

                    return RedirectToAction("Index");
                }

                using (var db = new BioquimiaDBEntities())
                {
                    var registros = db.TB_RegistroRegulatorio
                        .Include(r => r.TB_Prototipo)
                        .ToList();

                    if (!string.IsNullOrWhiteSpace(estado))
                    {
                        registros = registros
                            .Where(r =>
                                RegulatorioService.CalcularEstado(r)
                                == estado)
                            .ToList();
                    }

                    registros = registros
                        .OrderBy(r => r.FechaVencimiento)
                        .ToList();

                    if (!registros.Any())
                    {
                        TempData["Advertencia"] =
                            "No existen registros regulatorios " +
                            "para el filtro seleccionado.";

                        return RedirectToAction(
                            "Index", new { estado = estado });
                    }

                    byte[] archivo =
                        ReporteRegulatorioService.GenerarCsv(
                            registros);

                    string nombreEstado =
                        string.IsNullOrWhiteSpace(estado)
                            ? "Todos"
                            : estado.Replace(" ", "_");

                    string nombreArchivo =
                        "Reporte_Regulatorio_" +
                        nombreEstado + "_" +
                        DateTime.Now.ToString("yyyyMMdd") +
                        ".csv";

                    return File(
                        archivo,
                        "text/csv; charset=utf-8",
                        nombreArchivo);
                }
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(
                    ex,
                    "RegistroRegulatorioController - ExportarCsv");

                TempData["Error"] = MensajeErrorGenerico;

                return RedirectToAction(
                    "Index", new { estado = estado });
            }
        }

        #endregion


        #region Validaciones

        private void ValidarDatos(
            BioquimiaDBEntities db,
            RegistroRegulatorioModel modelo)
        {
            if (!string.IsNullOrWhiteSpace(modelo.NumeroRegistro))
            {
                modelo.NumeroRegistro =
                    modelo.NumeroRegistro.Trim();

                if (modelo.NumeroRegistro.Length > 50)
                {
                    ModelState.AddModelError(
                        "NumeroRegistro",
                        "El número de registro no puede superar los 50 caracteres.");
                }

                bool duplicado = db.TB_RegistroRegulatorio.Any(r =>
                    r.NumeroRegistro == modelo.NumeroRegistro
                    && r.IdPrototipo != modelo.IdPrototipo);

                if (duplicado)
                {
                    ModelState.AddModelError(
                        "NumeroRegistro",
                        "Este número de registro sanitario ya está registrado.");
                }
            }

            if (modelo.FechaEmision.HasValue &&
                modelo.FechaVencimiento.HasValue)
            {
                if (!RegulatorioService.FechasValidas(
                    modelo.FechaEmision.Value,
                    modelo.FechaVencimiento.Value))
                {
                    ModelState.AddModelError(
                        "FechaVencimiento",
                        "La fecha de vencimiento debe ser posterior a la fecha de emisión.");
                }
            }

            ValidarLongitud(
                modelo.SdsPeligros, "SdsPeligros", 500);

            ValidarLongitud(
                modelo.SdsPrimerosAuxilios, "SdsPrimerosAuxilios", 500);

            ValidarLongitud(
                modelo.SdsAlmacenamiento, "SdsAlmacenamiento", 500);
        }

        private void ValidarLongitud(
            string texto, string campo, int maximo)
        {
            if (!string.IsNullOrEmpty(texto) &&
                texto.Length > maximo)
            {
                ModelState.AddModelError(
                    campo,
                    "Este campo no puede superar los "
                    + maximo + " caracteres.");
            }
        }

        #endregion

        #region Métodos auxiliares

        private RegistroRegulatorioModel ConstruirModelo(
            TB_Prototipo prototipo,
            TB_RegistroRegulatorio registro)
        {
            var modelo = new RegistroRegulatorioModel
            {
                IdPrototipo = prototipo.IdPrototipo,
                NombrePrototipo = prototipo.NombrePrototipo,
                PuedeEditar = PuedeModificar(prototipo),
                TieneRegistro = registro != null,
                EstadoRegulatorio =
                    RegulatorioService.CalcularEstado(registro)
            };

            if (registro == null)
                return modelo;

            modelo.NumeroRegistro = registro.NumeroRegistro;
            modelo.FechaEmision = registro.FechaEmision;
            modelo.FechaVencimiento = registro.FechaVencimiento;

            modelo.EtiquetaNombreProducto =
                registro.EtiquetaNombreProducto;

            modelo.EtiquetaIngredientes =
                registro.EtiquetaIngredientes;

            modelo.EtiquetaAdvertencias =
                registro.EtiquetaAdvertencias;

            modelo.EtiquetaInstrucciones =
                registro.EtiquetaInstrucciones;

            modelo.EtiquetaContenidoNeto =
                registro.EtiquetaContenidoNeto;

            modelo.EtiquetaLote =
                registro.EtiquetaLote;

            modelo.EtiquetaFabricante =
                registro.EtiquetaFabricante;

            modelo.EtiquetaFechaVencimiento =
                registro.EtiquetaFechaVencimiento;

            modelo.SdsPeligros = registro.SdsPeligros;

            modelo.SdsPrimerosAuxilios =
                registro.SdsPrimerosAuxilios;

            modelo.SdsAlmacenamiento =
                registro.SdsAlmacenamiento;

            modelo.SdsFechaRevision =
                registro.SdsFechaRevision;

            modelo.DiasRestantes =
                RegulatorioService.CalcularDiasRestantes(
                    registro.FechaVencimiento);

            return modelo;
        }

        #endregion
    }
}
