using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using ProyectoFinalBioquimia_G1.EF;
using ProyectoFinalBioquimia_G1.Services;

namespace ProyectoFinalBioquimia_G1.Controllers
{
    // RF-19 / HU-19: Catálogo de tipos de prueba de laboratorio, maneja 2 roles.
    // Químico: registra, edita, consulta y desactiva (eliminación lógica).
    // Gerente: solamente consulta el catálogo.
    public class TipoPruebaController : Controller
    {
        private const string MensajeErrorGenerico =
            "Ocurrió un error inesperado. Intente de nuevo o contacte al administrador.";

        private const int RolQuimico = 1;
        private const int RolGerente = 2;

        // Límite de la columna decimal(10,2) de TB_TipoPrueba.
        private const decimal LimiteDecimal = 99999999.99m;

        #region Validación de sesión y permisos

        private bool EsQuimico()
        {
            return TieneRol(RolQuimico);
        }

        private bool EsGerente()
        {
            return TieneRol(RolGerente);
        }

        // Verifica sesión válida, usuario activo y el rol esperado.
        private bool TieneRol(int rolEsperado)
        {
            if (Session["IdUsuarioSession"] == null ||
                Session["RolUsuarioSession"] == null ||
                Session["EstadoUsuarioSession"] == null)
            {
                return false;
            }

            int idUsuario;
            int idRol;
            bool estadoUsuario;

            return int.TryParse(Convert.ToString(Session["IdUsuarioSession"]), out idUsuario)
                   && int.TryParse(Convert.ToString(Session["RolUsuarioSession"]), out idRol)
                   && bool.TryParse(Convert.ToString(Session["EstadoUsuarioSession"]), out estadoUsuario)
                   && idUsuario > 0
                   && idRol == rolEsperado
                   && estadoUsuario;
        }

        // Verifica que exista una sesión iniciada y que el usuario esté activo.
        private bool TieneSesionActiva()
        {
            if (Session["IdUsuarioSession"] == null ||
                Session["RolUsuarioSession"] == null ||
                Session["EstadoUsuarioSession"] == null)
            {
                return false;
            }

            int idUsuario;
            bool estadoUsuario;

            return int.TryParse(Convert.ToString(Session["IdUsuarioSession"]), out idUsuario)
                   && bool.TryParse(Convert.ToString(Session["EstadoUsuarioSession"]), out estadoUsuario)
                   && idUsuario > 0
                   && estadoUsuario;
        }

        // Index: permitido para químico y gerente. Resto de acciones: solo químico.
        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            base.OnActionExecuting(filterContext);

            if (filterContext.Result != null)
                return;

            if (!TieneSesionActiva())
            {
                filterContext.Result = RedirectToAction("Login", "Auth");
                return;
            }

            string accion = filterContext.ActionDescriptor.ActionName;

            bool permitido = string.Equals(
                accion, "Index", StringComparison.OrdinalIgnoreCase)
                ? (EsQuimico() || EsGerente())
                : EsQuimico();

            if (!permitido)
            {
                filterContext.Result = RedirectToAction("Error404", "Error");
                return;
            }
        }

        #endregion

        #region Ver tipos de prueba

        [HttpGet]
        public ActionResult Index(string buscar, string filtro = "activos")
        {
            ViewBag.PuedeEditar = EsQuimico();

            try
            {
                using (var db = new BioquimiaDBEntities())
                {
                    var consulta = db.TB_TipoPrueba.AsQueryable();

                    if (filtro == "activos")
                        consulta = consulta.Where(t => t.Estado);
                    else if (filtro == "inactivos")
                        consulta = consulta.Where(t => !t.Estado);

                    if (!string.IsNullOrWhiteSpace(buscar))
                    {
                        string texto = buscar.Trim();

                        consulta = consulta.Where(t =>
                            t.NombreTipoPrueba.Contains(texto) ||
                            t.Unidad.Contains(texto));
                    }

                    // ToList() ejecuta la consulta antes de cerrar el contexto.
                    var lista = consulta
                        .OrderBy(t => t.NombreTipoPrueba)
                        .ToList();

                    ViewBag.Buscar = buscar;
                    ViewBag.Filtro = filtro;

                    return View(lista);
                }
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(ex,
                    "Ocurrió una excepción, TipoPruebaController - HttpGet -> Index()");

                TempData["Error"] = MensajeErrorGenerico;
                ViewBag.Buscar = buscar;
                ViewBag.Filtro = filtro;

                return View(new List<TB_TipoPrueba>());
            }
        }

        #endregion

        #region Crear tipo de prueba

        [HttpGet]
        public ActionResult Crear()
        {
            try
            {
                var modelo = new TB_TipoPrueba { Estado = true };
                PrepararTextos(modelo, null, null);

                return View(modelo);
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(ex,
                    "Ocurrió una excepción, TipoPruebaController - HttpGet -> Crear()");

                TempData["Error"] = MensajeErrorGenerico;

                return RedirectToAction("Index");
            }
        }

        // ValorMinimo y ValorMaximo se leen del formulario como texto para evitar
        // problemas de cultura (coma o punto decimal) con el model binder.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Crear(
            [Bind(Include = "NombreTipoPrueba,Unidad,Obligatoria")]
            TB_TipoPrueba modelo,
            string ValorMinimoTexto,
            string ValorMaximoTexto)
        {
            try
            {
                if (modelo == null)
                    modelo = new TB_TipoPrueba();

                Normalizar(modelo);
                Validar(modelo, ValorMinimoTexto, ValorMaximoTexto);

                using (var db = new BioquimiaDBEntities())
                {
                    if (ModelState.IsValid &&
                        ExisteNombre(db, modelo.NombreTipoPrueba, null))
                    {
                        ModelState.AddModelError(
                            "NombreTipoPrueba",
                            "Ya existe un tipo de prueba con ese nombre.");
                    }

                    if (!ModelState.IsValid)
                    {
                        modelo.Estado = true;
                        PrepararTextos(modelo, ValorMinimoTexto, ValorMaximoTexto);
                        return View(modelo);
                    }

                    decimal minimo;
                    decimal maximo;
                    TryParseDecimal(ValorMinimoTexto, out minimo);
                    TryParseDecimal(ValorMaximoTexto, out maximo);

                    modelo.ValorMinimo = minimo;
                    modelo.ValorMaximo = maximo;
                    modelo.Estado = true;

                    db.TB_TipoPrueba.Add(modelo);
                    db.SaveChanges();
                }

                TempData["Exito"] = "El tipo de prueba se registró correctamente.";

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(ex,
                    "Ocurrió una excepción, TipoPruebaController - HttpPost -> Crear()");

                TempData["Error"] = MensajeErrorGenerico;

                if (modelo == null)
                    modelo = new TB_TipoPrueba { Estado = true };

                PrepararTextos(modelo, ValorMinimoTexto, ValorMaximoTexto);

                return View(modelo);
            }
        }

        #endregion

        #region Editar tipo de prueba

        [HttpGet]
        public ActionResult Editar(int id)
        {
            try
            {
                using (var db = new BioquimiaDBEntities())
                {
                    var tipo = db.TB_TipoPrueba.Find(id);

                    if (tipo == null)
                    {
                        TempData["Error"] = "El tipo de prueba no existe.";
                        return RedirectToAction("Index");
                    }

                    PrepararTextos(tipo, null, null);

                    return View(tipo);
                }
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(ex,
                    "Ocurrió una excepción, TipoPruebaController - HttpGet -> Editar()");

                TempData["Error"] = MensajeErrorGenerico;

                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Editar(
            [Bind(Include = "IdTipoPrueba,NombreTipoPrueba,Unidad,Obligatoria")]
            TB_TipoPrueba modelo,
            string ValorMinimoTexto,
            string ValorMaximoTexto)
        {
            try
            {
                if (modelo == null)
                {
                    TempData["Error"] = "Los datos enviados no son válidos.";
                    return RedirectToAction("Index");
                }

                Normalizar(modelo);
                Validar(modelo, ValorMinimoTexto, ValorMaximoTexto);

                using (var db = new BioquimiaDBEntities())
                {
                    var tipo = db.TB_TipoPrueba.Find(modelo.IdTipoPrueba);

                    if (tipo == null)
                    {
                        TempData["Error"] = "El tipo de prueba no existe.";
                        return RedirectToAction("Index");
                    }

                    if (ModelState.IsValid &&
                        ExisteNombre(db, modelo.NombreTipoPrueba, modelo.IdTipoPrueba))
                    {
                        ModelState.AddModelError(
                            "NombreTipoPrueba",
                            "Ya existe un tipo de prueba con ese nombre.");
                    }

                    if (!ModelState.IsValid)
                    {
                        // Se conserva el estado original porque no se recibe desde el formulario.
                        modelo.Estado = tipo.Estado;
                        PrepararTextos(modelo, ValorMinimoTexto, ValorMaximoTexto);

                        return View(modelo);
                    }

                    decimal minimo;
                    decimal maximo;
                    TryParseDecimal(ValorMinimoTexto, out minimo);
                    TryParseDecimal(ValorMaximoTexto, out maximo);

                    tipo.NombreTipoPrueba = modelo.NombreTipoPrueba;
                    tipo.Unidad = modelo.Unidad;
                    tipo.ValorMinimo = minimo;
                    tipo.ValorMaximo = maximo;
                    tipo.Obligatoria = modelo.Obligatoria;

                    db.SaveChanges();
                }

                TempData["Exito"] = "El tipo de prueba se actualizó correctamente.";

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(ex,
                    "Ocurrió una excepción, TipoPruebaController - HttpPost -> Editar()");

                TempData["Error"] = MensajeErrorGenerico;

                if (modelo == null)
                    return RedirectToAction("Index");

                PrepararTextos(modelo, ValorMinimoTexto, ValorMaximoTexto);

                return View(modelo);
            }
        }

        #endregion

        #region Desactivar / Activar tipo de prueba

        // Eliminación lógica: las pruebas ya registradas conservan su tipo.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Desactivar(int id)
        {
            try
            {
                using (var db = new BioquimiaDBEntities())
                {
                    var tipo = db.TB_TipoPrueba.Find(id);

                    if (tipo == null)
                    {
                        TempData["Error"] = "El tipo de prueba no existe.";
                        return RedirectToAction("Index");
                    }

                    tipo.Estado = false;

                    db.SaveChanges();

                    TempData["Exito"] =
                        "El tipo de prueba \"" + tipo.NombreTipoPrueba +
                        "\" se desactivó correctamente.";
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(ex,
                    "Ocurrió una excepción, TipoPruebaController - HttpPost -> Desactivar()");

                TempData["Error"] = MensajeErrorGenerico;

                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Activar(int id)
        {
            try
            {
                using (var db = new BioquimiaDBEntities())
                {
                    var tipo = db.TB_TipoPrueba.Find(id);

                    if (tipo == null)
                    {
                        TempData["Error"] = "El tipo de prueba no existe.";

                        return RedirectToAction("Index", new { filtro = "inactivos" });
                    }

                    tipo.Estado = true;

                    db.SaveChanges();

                    TempData["Exito"] =
                        "El tipo de prueba \"" + tipo.NombreTipoPrueba +
                        "\" se activó correctamente.";
                }

                return RedirectToAction("Index", new { filtro = "inactivos" });
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(ex,
                    "Ocurrió una excepción, TipoPruebaController - HttpPost -> Activar()");

                TempData["Error"] = MensajeErrorGenerico;

                return RedirectToAction("Index", new { filtro = "inactivos" });
            }
        }

        #endregion

        #region Normalización y validaciones

        private static void Normalizar(TB_TipoPrueba modelo)
        {
            if (modelo == null)
                return;

            modelo.NombreTipoPrueba = modelo.NombreTipoPrueba?.Trim();
            modelo.Unidad = modelo.Unidad?.Trim();
        }

        // Validaciones manuales según los límites de la tabla TB_TipoPrueba.
        private void Validar(TB_TipoPrueba modelo, string minimoTexto, string maximoTexto)
        {
            if (modelo == null)
            {
                ModelState.AddModelError("", "Los datos enviados no son válidos.");
                return;
            }

            if (string.IsNullOrWhiteSpace(modelo.NombreTipoPrueba))
            {
                ModelState.AddModelError(
                    "NombreTipoPrueba",
                    "El nombre del tipo de prueba es obligatorio.");
            }
            else if (modelo.NombreTipoPrueba.Length > 100)
            {
                ModelState.AddModelError(
                    "NombreTipoPrueba",
                    "El nombre no puede tener más de 100 caracteres.");
            }

            if (string.IsNullOrWhiteSpace(modelo.Unidad))
            {
                ModelState.AddModelError(
                    "Unidad",
                    "La unidad de medida es obligatoria.");
            }
            else if (modelo.Unidad.Length > 20)
            {
                ModelState.AddModelError(
                    "Unidad",
                    "La unidad no puede tener más de 20 caracteres.");
            }

            decimal minimo;
            decimal maximo;

            bool minimoValido = ValidarNumero(
                minimoTexto, "ValorMinimoTexto", "El valor mínimo", out minimo);
            bool maximoValido = ValidarNumero(
                maximoTexto, "ValorMaximoTexto", "El valor máximo", out maximo);

            if (minimoValido && maximoValido && minimo > maximo)
            {
                ModelState.AddModelError(
                    "ValorMinimoTexto",
                    "El valor mínimo no puede ser mayor que el valor máximo.");
            }
        }

        private bool ValidarNumero(string texto, string campo, string etiqueta, out decimal valor)
        {
            if (string.IsNullOrWhiteSpace(texto))
            {
                valor = 0;
                ModelState.AddModelError(campo, etiqueta + " es obligatorio.");
                return false;
            }

            if (!TryParseDecimal(texto, out valor))
            {
                ModelState.AddModelError(campo, etiqueta + " debe ser un número válido.");
                return false;
            }

            if (Math.Abs(valor) > LimiteDecimal || decimal.Round(valor, 2) != valor)
            {
                ModelState.AddModelError(
                    campo,
                    etiqueta + " debe tener máximo 2 decimales y no superar 99999999.99.");
                return false;
            }

            return true;
        }

        // Acepta punto o coma como separador decimal.
        private static bool TryParseDecimal(string texto, out decimal valor)
        {
            valor = 0;

            if (string.IsNullOrWhiteSpace(texto))
                return false;

            return decimal.TryParse(
                texto.Trim().Replace(',', '.'),
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out valor);
        }

        // Deja los valores numéricos como texto (con punto) para los input del formulario.
        private void PrepararTextos(TB_TipoPrueba modelo, string minimoTexto, string maximoTexto)
        {
            bool esNuevo = modelo.IdTipoPrueba == 0 &&
                           minimoTexto == null && maximoTexto == null;

            ViewBag.ValorMinimoTexto = minimoTexto ??
                (esNuevo ? "" : modelo.ValorMinimo.ToString("0.##", CultureInfo.InvariantCulture));

            ViewBag.ValorMaximoTexto = maximoTexto ??
                (esNuevo ? "" : modelo.ValorMaximo.ToString("0.##", CultureInfo.InvariantCulture));
        }

        // La comparación no distingue mayúsculas porque la intercalación de SQL Server es CI.
        private static bool ExisteNombre(
            BioquimiaDBEntities db,
            string nombre,
            int? idExcluir)
        {
            return db.TB_TipoPrueba.Any(t =>
                t.NombreTipoPrueba == nombre &&
                (idExcluir == null || t.IdTipoPrueba != idExcluir));
        }

        #endregion
    }
}
