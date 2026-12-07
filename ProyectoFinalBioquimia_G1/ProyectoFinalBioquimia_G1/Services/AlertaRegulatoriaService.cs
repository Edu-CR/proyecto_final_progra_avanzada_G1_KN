using System;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Net;
using ProyectoFinalBioquimia_G1.EF;

namespace ProyectoFinalBioquimia_G1.Services
{
    public static class AlertaRegulatoriaService
    {
        private const int RolGerente = 2;

        private static readonly SemaphoreSlim Bloqueo =
            new SemaphoreSlim(1, 1);

        public static async Task RevisarAlertasAsync()
        {
            if (!await Bloqueo.WaitAsync(0))
                return;

            try
            {
                using (var db = new BioquimiaDBEntities())
                {
                    DateTime hoy = DateTime.Today;
                    DateTime limite = hoy.AddDays(31);

                    var control = db.TB_ControlAlertas
                        .OrderByDescending(c => c.UltimaRevision)
                        .FirstOrDefault();

                    // Evitar más de una revisión diaria.
                    if (control != null &&
                        control.UltimaRevision.Date >= hoy)
                    {
                        return;
                    }

                    var registros = db.TB_RegistroRegulatorio
                        .Include(r => r.TB_Prototipo.TB_Usuario)
                        .Where(r =>
                            r.FechaVencimiento >= hoy &&
                            r.FechaVencimiento < limite &&
                            r.FechaAlertaEnviada == null)
                        .ToList();

                    var gerentes = db.TB_Usuario
                        .Where(u =>
                            u.IdRol == RolGerente &&
                            u.Estado)
                        .Select(u => u.CorreoElectronico)
                        .ToList();

                    var emailService = new EmailService();

                    foreach (var registro in registros)
                    {
                        try
                        {
                            var prototipo = registro.TB_Prototipo;

                            if (prototipo == null ||
                                prototipo.TB_Usuario == null)
                            {
                                throw new InvalidOperationException(
                                    "No se encontró el químico responsable.");
                            }

                            if (!gerentes.Any() ||
                                gerentes.Any(string.IsNullOrWhiteSpace))
                            {
                                throw new InvalidOperationException(
                                    "No hay gerentes con correo válido.");
                            }

                            string correoQuimico =
                                prototipo.TB_Usuario.CorreoElectronico;

                            if (string.IsNullOrWhiteSpace(correoQuimico))
                            {
                                throw new InvalidOperationException(
                                    "El químico no tiene correo registrado.");
                            }

                            var destinatarios = gerentes
                                .Concat(new[] { correoQuimico })
                                .Select(c => c.Trim())
                                .Distinct(StringComparer.OrdinalIgnoreCase)
                                .ToList();

                            string asunto =
                                "Bioquimia - Alerta de vencimiento sanitario";

                            string mensaje = ConstruirMensaje(registro);

                            DateTime vencimientoOriginal =
                                registro.FechaVencimiento;

                            foreach (string correo in destinatarios)
                            {
                                await emailService.EnviarAlertaRegulatoria(
                                    correo,
                                    asunto,
                                    mensaje);
                            }

                            // Marcar como enviada solamente si la fecha
                            // de vencimiento no cambió durante el envío.
                            db.Database.ExecuteSqlCommand(
                                @"UPDATE TB_RegistroRegulatorio
                                  SET FechaAlertaEnviada = @p0
                                  WHERE IdRegistroRegulatorio = @p1
                                  AND FechaVencimiento = @p2
                                  AND FechaAlertaEnviada IS NULL",
                                DateTime.Now,
                                registro.IdRegistroRegulatorio,
                                vencimientoOriginal);
                        }
                        catch (Exception ex)
                        {
                            BitacoraService.Registrar(
                                ex,
                                "AlertaRegulatoriaService - Registro " +
                                registro.IdRegistroRegulatorio);
                        }
                    }

                    if (control == null)
                    {
                        control = new TB_ControlAlertas
                        {
                            UltimaRevision = DateTime.Now
                        };

                        db.TB_ControlAlertas.Add(control);
                    }
                    else
                    {
                        control.UltimaRevision = DateTime.Now;
                    }

                    db.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(
                    ex,
                    "AlertaRegulatoriaService - Revision diaria");
            }
            finally
            {
                Bloqueo.Release();
            }
        }

        private static string ConstruirMensaje(
            TB_RegistroRegulatorio registro)
        {
            int dias = RegulatorioService.CalcularDiasRestantes(
                registro.FechaVencimiento);

            string nombre = WebUtility.HtmlEncode(
                registro.TB_Prototipo.NombrePrototipo);

            string numero = WebUtility.HtmlEncode(
                registro.NumeroRegistro);

            return $@"
                <div style='font-family:Arial,sans-serif;
                            max-width:650px;margin:auto;
                            border:1px solid #dddddd;'>

                    <div style='background:#198754;
                                color:white;padding:20px;'>
                        <h2>Bioquimia S.R.L.</h2>
                        <p>Alerta de cumplimiento regulatorio</p>
                    </div>

                    <div style='padding:25px;'>

                        <h3 style='color:#b58105;'>
                            Registro sanitario próximo a vencer
                        </h3>

                        <p>
                            Se informa que el siguiente registro
                            sanitario se encuentra próximo a vencer.
                        </p>

                        <p><strong>Prototipo:</strong> {nombre}</p>

                        <p><strong>Número de registro:</strong>
                            {numero}
                        </p>

                        <p><strong>Fecha de vencimiento:</strong>
                            {registro.FechaVencimiento:dd/MM/yyyy}
                        </p>

                        <p><strong>Días restantes:</strong> {dias}</p>

                        <p>
                            Se recomienda gestionar oportunamente
                            la renovación del registro sanitario.
                        </p>

                        <hr>

                        <small style='color:#777777;'>
                            Notificación automática del Sistema
                            de Prototipos de Bioquimia S.R.L.
                            No responda a este correo.
                        </small>

                    </div>
                </div>";
        }
    }
}