
using System;
using System.Linq;
using System.Collections.Generic;
using System.Web.Mvc;
using System.Data.Entity;
using ProyectoFinalBioquimia_G1.EF;
using ProyectoFinalBioquimia_G1.Services;

namespace ProyectoFinalBioquimia_G1.Controllers
{
    public class EmpresaPrototipoController : Controller
    {
        private const string MensajeErrorGenerico =
            "Ocurrió un error inesperado. Intente de nuevo o contacte al administrador.";

        // Verifica que exista una sesión válida, usuario activo y gerente.
        private bool EsGerente()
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
                   && idRol == 2
                   && estadoUsuario;
        }

        // Carga las listas necesarias para asociar empresas y prototipos.
        private void CargarListas(
            BioquimiaDBEntities db,
            int? idEmpresaSeleccionada = null,
            IEnumerable<int> idsPrototiposSeleccionados = null)
        {
            // RF-14: las empresas desactivadas (eliminación lógica) no se pueden asociar,
            // salvo la que ya está seleccionada para no perderla al editar.
            var empresas = db.TB_Empresa
                .Where(e => e.Estado || e.IdEmpresa == idEmpresaSeleccionada)
                .OrderBy(e => e.NombreEmpresa)
                .ToList();

            var prototipos = db.TB_Prototipo
                .OrderBy(p => p.NombrePrototipo)
                .ToList();

            ViewBag.Empresas = new SelectList(
                empresas,
                "IdEmpresa",
                "NombreEmpresa",
                idEmpresaSeleccionada);

            ViewBag.Prototipos = new MultiSelectList(
                prototipos,
                "IdPrototipo",
                "NombrePrototipo",
                idsPrototiposSeleccionados);
        }

        // Consultar empresas y sus prototipos asociados.
        [HttpGet]
        public ActionResult Index()
        {
            if (!EsGerente())
            {
                return RedirectToAction("Error404", "Error");
            }

            try
            {
                using (var db = new BioquimiaDBEntities())
                {
                    var empresas = db.TB_Empresa
                        .Include("TB_Prototipo")
                        .OrderBy(e => e.NombreEmpresa)
                        .ToList();

                    return View(empresas);
                }
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(
                    ex,
                    "Ocurrió una excepción, EmpresaPrototipoController - HttpGet -> Index()");

                TempData["Error"] = MensajeErrorGenerico;

                return RedirectToAction("Index", "Home");
            }
        }

        // Mostrar formulario para asociar prototipos a una empresa.
        [HttpGet]
        public ActionResult Crear()
        {
            if (!EsGerente())
            {
                return RedirectToAction("Error404", "Error");
            }

            try
            {
                using (var db = new BioquimiaDBEntities())
                {
                    CargarListas(db);

                    return View();
                }
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(
                    ex,
                    "Ocurrió una excepción, EmpresaPrototipoController - HttpGet -> Crear()");

                TempData["Error"] = MensajeErrorGenerico;

                return RedirectToAction("Index");
            }
        }

        // Asociar uno o varios prototipos a una empresa.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Crear(int idEmpresa, int[] idsPrototipos)
        {
            if (!EsGerente())
            {
                return RedirectToAction("Error404", "Error");
            }

            try
            {
                using (var db = new BioquimiaDBEntities())
                {
                    var empresa = db.TB_Empresa
                        .Include("TB_Prototipo")
                        .FirstOrDefault(e => e.IdEmpresa == idEmpresa);

                    if (empresa == null)
                    {
                        return HttpNotFound();
                    }

                    if (!empresa.Estado)
                    {
                        TempData["Error"] =
                            "La empresa seleccionada está desactivada y no se puede asociar.";

                        CargarListas(db);

                        return View();
                    }

                    if (idsPrototipos == null || idsPrototipos.Length == 0)
                    {
                        TempData["Error"] =
                            "Debe seleccionar al menos un prototipo.";

                        CargarListas(db, idEmpresa);

                        return View();
                    }

                    idsPrototipos = idsPrototipos
                        .Distinct()
                        .ToArray();

                    var prototipos = db.TB_Prototipo
                        .Where(p => idsPrototipos.Contains(p.IdPrototipo))
                        .ToList();

                    if (prototipos.Count != idsPrototipos.Length ||
                        idsPrototipos.Any(id => id <= 0))
                    {
                        TempData["Error"] =
                            "Uno o varios prototipos seleccionados no son válidos.";

                        CargarListas(db, idEmpresa, idsPrototipos);

                        return View();
                    }

                    // Evitar asociaciones duplicadas.
                    bool yaAsociado = empresa.TB_Prototipo
                        .Any(p => idsPrototipos.Contains(p.IdPrototipo));

                    if (yaAsociado)
                    {
                        TempData["Error"] =
                            "Uno o varios prototipos ya están asociados a esta empresa.";

                        CargarListas(db, idEmpresa, idsPrototipos);

                        return View();
                    }

                    foreach (var prototipo in prototipos)
                    {
                        empresa.TB_Prototipo.Add(prototipo);
                    }

                    db.SaveChanges();

                    TempData["Exito"] =
                        "Los prototipos se asociaron correctamente a la empresa.";

                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(
                    ex,
                    "Ocurrió una excepción, EmpresaPrototipoController - HttpPost -> Crear()");

                TempData["Error"] = MensajeErrorGenerico;

                return RedirectToAction("Index");
            }
        }

        // Mostrar los prototipos asociados a una empresa.
        [HttpGet]
        public ActionResult Editar(int id)
        {
            if (!EsGerente())
            {
                return RedirectToAction("Error404", "Error");
            }

            try
            {
                using (var db = new BioquimiaDBEntities())
                {
                    var empresa = db.TB_Empresa
                        .Include("TB_Prototipo")
                        .FirstOrDefault(e => e.IdEmpresa == id);

                    if (empresa == null)
                    {
                        return HttpNotFound();
                    }

                    var idsSeleccionados = empresa.TB_Prototipo
                        .Select(p => p.IdPrototipo)
                        .ToList();

                    CargarListas(
                        db,
                        empresa.IdEmpresa,
                        idsSeleccionados);

                    return View(empresa);
                }
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(
                    ex,
                    "Ocurrió una excepción, EmpresaPrototipoController - HttpGet -> Editar()");

                TempData["Error"] = MensajeErrorGenerico;

                return RedirectToAction("Index");
            }
        }

        // Actualizar los prototipos asociados a una empresa.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Editar(int id, int[] idsPrototipos)
        {
            if (!EsGerente())
            {
                return RedirectToAction("Error404", "Error");
            }

            try
            {
                using (var db = new BioquimiaDBEntities())
                {
                    var empresa = db.TB_Empresa
                        .Include("TB_Prototipo")
                        .FirstOrDefault(e => e.IdEmpresa == id);

                    if (empresa == null)
                    {
                        return HttpNotFound();
                    }

                    if (idsPrototipos == null)
                    {
                        idsPrototipos = new int[0];
                    }

                    idsPrototipos = idsPrototipos
                        .Distinct()
                        .ToArray();

                    var prototipos = db.TB_Prototipo
                        .Where(p => idsPrototipos.Contains(p.IdPrototipo))
                        .ToList();

                    if (idsPrototipos.Any(idPrototipo => idPrototipo <= 0) ||
                        prototipos.Count != idsPrototipos.Length)
                    {
                        TempData["Error"] =
                            "Uno o varios prototipos seleccionados no son válidos.";

                        CargarListas(db, id, idsPrototipos);

                        return View(empresa);
                    }

                    // Eliminar asociaciones que ya no fueron seleccionadas.
                    var asociacionesActuales = empresa.TB_Prototipo.ToList();

                    foreach (var actual in asociacionesActuales)
                    {
                        if (!idsPrototipos.Contains(actual.IdPrototipo))
                        {
                            empresa.TB_Prototipo.Remove(actual);
                        }
                    }

                    // Agregar nuevas asociaciones.
                    foreach (var prototipo in prototipos)
                    {
                        bool yaAsociado = empresa.TB_Prototipo
                            .Any(p => p.IdPrototipo == prototipo.IdPrototipo);

                        if (!yaAsociado)
                        {
                            empresa.TB_Prototipo.Add(prototipo);
                        }
                    }

                    db.SaveChanges();

                    TempData["Exito"] =
                        "Las asociaciones de prototipos se actualizaron correctamente.";

                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(
                    ex,
                    "Ocurrió una excepción, EmpresaPrototipoController - HttpPost -> Editar()");

                TempData["Error"] = MensajeErrorGenerico;

                return RedirectToAction("Index");
            }
        }
    }
}
