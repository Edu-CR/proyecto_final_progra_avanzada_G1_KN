
using System;
using System.Threading;
using System.Web;
using System.Web.Hosting;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using ProyectoFinalBioquimia_G1.Services;

namespace ProyectoFinalBioquimia_G1
{
    public class MvcApplication : HttpApplication
    {
        private static Timer _temporizadorAlertas;

        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(
                GlobalFilters.Filters);

            RouteConfig.RegisterRoutes(
                RouteTable.Routes);

            //BundleConfig.RegisterBundles(BundleTable.Bundles);

            IniciarRevisionAlertas();
        }

        private static void IniciarRevisionAlertas()
        {
            _temporizadorAlertas = new Timer(
                RevisarAlertas,
                null,
                TimeSpan.FromSeconds(30),
                TimeSpan.FromMinutes(5));
        }

        private static void RevisarAlertas(object estado)
        {
            try
            {
                HostingEnvironment.QueueBackgroundWorkItem(
                    async cancellationToken =>
                    {
                        if (!cancellationToken.IsCancellationRequested)
                        {
                            await AlertaRegulatoriaService
                                .RevisarAlertasAsync();
                        }
                    });
            }
            catch (Exception ex)
            {
                BitacoraService.Registrar(
                    ex,
                    "Global.asax - Alertas regulatorias");
            }
        }

        protected void Application_End()
        {
            if (_temporizadorAlertas != null)
            {
                _temporizadorAlertas.Dispose();
                _temporizadorAlertas = null;
            }
        }
    }
}
