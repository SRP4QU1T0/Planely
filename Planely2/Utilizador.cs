using MySql.Data.MySqlClient;
using System;
using System.Diagnostics;

namespace Planely2
{
    class Utilizador
    {
        // Atributos / Propriedades (inicializados para evitar avisos de nulabilidade)
        public string Nome { get; set; } = string.Empty;
        public string Sobrenome { get; set; } = string.Empty;
        public string Gmail { get; set; } = string.Empty;
        public string Pass { get; set; } = string.Empty;

        public conexaoBd BD;

        // Construtor
        public Utilizador()
        {
            this.BD = new conexaoBd();
        }

        // Inserir utilizador com parâmetros
        public int Inserir()
        {
            string sql = "INSERT INTO utilizador (Nome, Sobrenome, Gmail, pass) " +
                         "VALUES (@Nome, @Sobrenome, @Gmail, @pass)";

            try
            {
                using (MySqlConnection conexao = new MySqlConnection(BD.StringdeLigacao()))
                {
                    conexao.Open();
                    using (MySqlCommand comando = new MySqlCommand(sql, conexao))
                    {
                        comando.Parameters.AddWithValue("@Nome", Nome);
                        comando.Parameters.AddWithValue("@Sobrenome", Sobrenome);
                        comando.Parameters.AddWithValue("@Gmail", Gmail);
                        comando.Parameters.AddWithValue("@pass", Pass);

                        return comando.ExecuteNonQuery(); // nº linhas inseridas
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Erro ao inserir utilizador: " + ex);
                return -1;
            }
        }

        // Autenticar utilizador
        public int Autenticar(string gmail, string pass)
        {
            string sql = "SELECT id, Nome FROM utilizador WHERE Gmail = @Gmail AND pass = @pass LIMIT 1";
            try
            {
                using (MySqlConnection conexao = new MySqlConnection(BD.StringdeLigacao()))
                {
                    conexao.Open();
                    using var comando = new MySqlCommand(sql, conexao);
                    comando.Parameters.AddWithValue("@Gmail", gmail);
                    comando.Parameters.AddWithValue("@pass", pass);

                    using var reader = comando.ExecuteReader();
                    if (reader.Read())
                    {
                        object idObj = reader["id"];
                        int id = Convert.ToInt32(idObj);
                        Nome = reader["Nome"]?.ToString() ?? string.Empty;
                        return id;
                    }

                    return 0; // credenciais inválidas
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Erro ao autenticar utilizador: " + ex);
                return -1; // erro
            }
        }
    }
}
