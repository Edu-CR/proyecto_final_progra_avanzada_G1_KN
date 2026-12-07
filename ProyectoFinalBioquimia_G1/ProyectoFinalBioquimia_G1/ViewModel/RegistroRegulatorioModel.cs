
using System;
using System.ComponentModel.DataAnnotations;

namespace ProyectoFinalBioquimia_G1.ViewModels
{
    public class RegistroRegulatorioModel
    {
        public int IdPrototipo { get; set; }

        public string NombrePrototipo { get; set; }

        #region Registro sanitario

        [Required(ErrorMessage = "Ingrese el número de registro sanitario.")]
        [Display(Name = "Número de registro sanitario")]
        public string NumeroRegistro { get; set; }

        [Required(ErrorMessage = "Ingrese la fecha de emisión.")]
        [DataType(DataType.Date)]
        [Display(Name = "Fecha de emisión")]
        public DateTime? FechaEmision { get; set; }

        [Required(ErrorMessage = "Ingrese la fecha de vencimiento.")]
        [DataType(DataType.Date)]
        [Display(Name = "Fecha de vencimiento")]
        public DateTime? FechaVencimiento { get; set; }

        #endregion

        #region Checklist de etiquetado

        [Display(Name = "Nombre del producto")]
        public bool EtiquetaNombreProducto { get; set; }

        [Display(Name = "Ingredientes")]
        public bool EtiquetaIngredientes { get; set; }

        [Display(Name = "Advertencias")]
        public bool EtiquetaAdvertencias { get; set; }

        [Display(Name = "Instrucciones de uso")]
        public bool EtiquetaInstrucciones { get; set; }

        [Display(Name = "Contenido neto")]
        public bool EtiquetaContenidoNeto { get; set; }

        [Display(Name = "Número de lote")]
        public bool EtiquetaLote { get; set; }

        [Display(Name = "Fabricante")]
        public bool EtiquetaFabricante { get; set; }

        [Display(Name = "Fecha de vencimiento")]
        public bool EtiquetaFechaVencimiento { get; set; }

        #endregion

        #region Hoja de seguridad (SDS)

        [Required(ErrorMessage = "Ingrese la información de peligros.")]
        [Display(Name = "Peligros")]
        public string SdsPeligros { get; set; }

        [Required(ErrorMessage = "Ingrese la información de primeros auxilios.")]
        [Display(Name = "Primeros auxilios")]
        public string SdsPrimerosAuxilios { get; set; }

        [Required(ErrorMessage = "Ingrese las condiciones de almacenamiento.")]
        [Display(Name = "Almacenamiento")]
        public string SdsAlmacenamiento { get; set; }

        [Required(ErrorMessage = "Ingrese la fecha de revisión.")]
        [DataType(DataType.Date)]
        [Display(Name = "Fecha de revisión")]
        public DateTime? SdsFechaRevision { get; set; }

        #endregion

        #region Información de consulta

        public string EstadoRegulatorio { get; set; }

        public int? DiasRestantes { get; set; }

        public bool PuedeEditar { get; set; }

        public bool TieneRegistro { get; set; }

        #endregion
    }
}
