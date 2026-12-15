using System;
using System.Web;

namespace ProyectoFinalBioquimia_G1.Services
{
    // Centraliza la validacion de sesión y roles para no repetir en cada controller.
    public static class AutorizacionService
    {
        public const int RolQuimico = 1;
        public const int RolGerente = 2;

        // Sesión válida, existen los 3 datos, el id es > 0 y el usuario ta activo.
        public static bool TieneSesionActiva(HttpSessionStateBase session)
        {
            int idRol;
            return LeerSesion(session, out idRol);
        }

        // Sesión válida usuario activo y con el rol esperado.
        public static bool TieneRol(HttpSessionStateBase session, int rolEsperado)
        {
            int idRol;
            return LeerSesion(session, out idRol) && idRol == rolEsperado;
        }

        public static bool EsQuimico(HttpSessionStateBase session)
        {
            return TieneRol(session, RolQuimico);
        }

        public static bool EsGerente(HttpSessionStateBase session)
        {
            return TieneRol(session, RolGerente);
        }

        // Para pantallas compartidas (Histórico, Registro Regulatorio)
        public static bool EsQuimicoOGerente(HttpSessionStateBase session)
        {
            int idRol;
            return LeerSesion(session, out idRol)
                   && (idRol == RolQuimico || idRol == RolGerente);
        }

        private static bool LeerSesion(HttpSessionStateBase session, out int idRol)
        {
            idRol = 0;

            if (session == null)
                return false;

            int idUsuario;
            bool estadoUsuario;

            return int.TryParse(Convert.ToString(session["IdUsuarioSession"]), out idUsuario)
                   && int.TryParse(Convert.ToString(session["RolUsuarioSession"]), out idRol)
                   && bool.TryParse(Convert.ToString(session["EstadoUsuarioSession"]), out estadoUsuario)
                   && idUsuario > 0
                   && estadoUsuario;
        }
    }
}