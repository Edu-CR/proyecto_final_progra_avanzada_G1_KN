using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using System.Threading.Tasks;

namespace ProyectoFinalBioquimia_G1.Services
{
    public class EmailService
    {
        public async Task EnviarCorreo(string para, string asunto, string html)
        {
            var cuentaCorreo = "zelayompa@gmail.com";
            var contrasenaCorreo = "ohra lbli dhbc figt";

            if (string.IsNullOrEmpty(contrasenaCorreo))
                return;

            var mensaje = new MimeMessage();
            mensaje.From.Add(MailboxAddress.Parse(cuentaCorreo));
            mensaje.To.Add(MailboxAddress.Parse(para));
            mensaje.Subject = asunto;
            mensaje.Body = new BodyBuilder { HtmlBody = html }.ToMessageBody();

            using (var smtp = new SmtpClient())
            {
                await smtp.ConnectAsync("smtp.gmail.com", 587, SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(cuentaCorreo, contrasenaCorreo);
                await smtp.SendAsync(mensaje);
                await smtp.DisconnectAsync(true);
            }
        }

        public async Task EnviarAlertaRegulatoria(
            string para,
            string asunto,
            string html)
        {
            var cuentaCorreo = System.Environment
    .GetEnvironmentVariable("BIOQUIMIA_EMAIL");

            var contrasenaCorreo = System.Environment
                .GetEnvironmentVariable("BIOQUIMIA_EMAIL_PASSWORD");

            if (string.IsNullOrWhiteSpace(cuentaCorreo) ||
                string.IsNullOrWhiteSpace(contrasenaCorreo))
            {
                throw new System.InvalidOperationException(
                    "El servicio de correo no está configurado.");
            }

            var correoPrueba = System.Environment
                .GetEnvironmentVariable("BIOQUIMIA_SMTP_TEST_EMAIL");

            if (!string.IsNullOrWhiteSpace(correoPrueba))
            {
                asunto = "[PRUEBA - Destinatario original: "
                    + para + "] " + asunto;

                para = correoPrueba.Trim();
            }

            var mensaje = new MimeMessage();

            mensaje.From.Add(MailboxAddress.Parse(cuentaCorreo));
            mensaje.To.Add(MailboxAddress.Parse(para));
            mensaje.Subject = asunto;

            mensaje.Body = new BodyBuilder
            {
                HtmlBody = html
            }.ToMessageBody();

            using (var smtp = new SmtpClient())
            {
                await smtp.ConnectAsync(
                    "smtp.gmail.com",
                    587,
                    SecureSocketOptions.StartTls);

                await smtp.AuthenticateAsync(
                    cuentaCorreo,
                    contrasenaCorreo);

                await smtp.SendAsync(mensaje);

                await smtp.DisconnectAsync(true);
            }
        }
    }
}