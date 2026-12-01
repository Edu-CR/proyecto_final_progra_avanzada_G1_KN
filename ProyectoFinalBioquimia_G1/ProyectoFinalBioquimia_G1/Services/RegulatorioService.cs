
using System;
using ProyectoFinalBioquimia_G1.EF;

namespace ProyectoFinalBioquimia_G1.Services
{
    public static class RegulatorioService
    {
        public const string Vigente = "Vigente";
        public const string PorVencer = "Por vencer";
        public const string Vencido = "Vencido";
        public const string SinRegistro = "Sin registro";

        public const int DiasAlerta = 30;

        #region Estado regulatorio

        // Calcula los días restantes de vigencia del registro sanitario.
        public static int CalcularDiasRestantes(DateTime fechaVencimiento)
        {
            return (fechaVencimiento.Date - DateTime.Today).Days;
        }

        // Determina el estado sanitario según la fecha de vencimiento.
        public static string CalcularEstado(DateTime fechaVencimiento)
        {
            int diasRestantes = CalcularDiasRestantes(fechaVencimiento);

            if (diasRestantes < 0)
                return Vencido;

            if (diasRestantes <= DiasAlerta)
                return PorVencer;

            return Vigente;
        }

        // Permite calcular el estado directamente desde la entidad.
        public static string CalcularEstado(TB_RegistroRegulatorio registro)
        {
            if (registro == null)
                return SinRegistro;

            return CalcularEstado(registro.FechaVencimiento);
        }

        #endregion

        #region Validaciones regulatorias

        // Verifica que la fecha de vencimiento sea posterior a la emisión.
        public static bool FechasValidas(
            DateTime fechaEmision,
            DateTime fechaVencimiento)
        {
            return fechaVencimiento.Date > fechaEmision.Date;
        }

        // Verifica si el prototipo permite modificar datos regulatorios.
        public static bool PuedeEditar(string estadoPrototipo)
        {
            return estadoPrototipo == "Borrador"
                || estadoPrototipo == "Devuelto";
        }

        // Verifica si se cumplen todos los elementos del etiquetado.
        public static bool EtiquetadoCompleto(
            TB_RegistroRegulatorio registro)
        {
            if (registro == null)
                return false;

            return registro.EtiquetaNombreProducto
                && registro.EtiquetaIngredientes
                && registro.EtiquetaAdvertencias
                && registro.EtiquetaInstrucciones
                && registro.EtiquetaContenidoNeto
                && registro.EtiquetaLote
                && registro.EtiquetaFabricante
                && registro.EtiquetaFechaVencimiento;
        }

        #endregion
    }
}
