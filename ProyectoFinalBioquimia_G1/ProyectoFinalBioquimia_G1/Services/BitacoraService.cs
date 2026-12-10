
using System;
using System.IO;
using System.Web;
using ProyectoFinalBioquimia_G1.EF;

namespace ProyectoFinalBioquimia_G1.Services
{
    public static class BitacoraService
    {
        public static void Registrar(Exception ex, string modulo)
        {
            if (ex == null)
                return;

            try
            {
                // Obtener el ID de usuario de forma segura.
                int? idUsuario = null;

                var contexto = HttpContext.Current;

                if (contexto?.Session != null)
                {
                    object valorSesion =
                        contexto.Session["IdUsuarioSession"];

                    if (valorSesion != null &&
                        int.TryParse(valorSesion.ToString(),
                            out int idUsuarioParseado))
                    {
                        idUsuario = idUsuarioParseado;
                    }
                }

                // Intentar registrar el error en la base de datos.
                using (var db = new BioquimiaDBEntities())
                {
                    var error = new TB_BitacoraError
                    {
                        FechaError = DateTime.Now,
                        Modulo = Cortar(modulo, 100),
                        Mensaje = Cortar(ex.Message, 1000),
                        Detalle = ex.ToString(),
                        IdUsuario = idUsuario
                    };

                    db.TB_BitacoraError.Add(error);
                    db.SaveChanges();
                }
            }
            catch (Exception exBitacora)
            {
                // Si falla la base de datos, intentar guardar el error
                // en un archivo sin depender de HttpContext.Current.
                try
                {
                    string carpetaAppData = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "App_Data"
                    );

                    Directory.CreateDirectory(carpetaAppData);

                    string ruta = Path.Combine(
                        carpetaAppData,
                        "errores.txt"
                    );

                    string registro =
                        DateTime.Now + " | " +
                        (modulo ?? "Modulo desconocido") + " | " +
                        ex.Message + " | Error de bitácora: " +
                        exBitacora.Message +
                        Environment.NewLine;

                    File.AppendAllText(ruta, registro);
                }
                catch
                {
                    // La bitácora nunca debe interrumpir la aplicación.
                }
            }
        }

        private static string Cortar(string texto, int max)
        {
            if (string.IsNullOrEmpty(texto))
                return "";

            return texto.Length <= max
                ? texto
                : texto.Substring(0, max);
        }
    }
}
