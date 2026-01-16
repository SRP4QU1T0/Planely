namespace Planely2
{
    /// <summary>
    /// Armazena dados da sessão do utilizador atualmente autenticado.
    /// </summary>
    public static class SessaoAtual
    {
        public static int IdUtilizador { get; private set; }
        public static string NomeUtilizador { get; private set; } = string.Empty;

        public static bool EstaAutenticado => IdUtilizador > 0;

        public static void Definir(int idUtilizador, string nome)
        {
            IdUtilizador = idUtilizador;
            NomeUtilizador = nome;
        }

        public static void Terminar()
        {
            IdUtilizador = 0;
            NomeUtilizador = string.Empty;
        }
    }
}

