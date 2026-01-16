using System;
using System.Collections.Generic;
using System.Diagnostics;
using MySql.Data.MySqlClient;

namespace Planely2
{
    class conexaoBd
    {
        // Dados de configuração
        
        private readonly string host = "localhost";
        private readonly string bd = "planilyexemplo";
        private readonly string utilizador = "paquito";
        private readonly string pass = "2649fofusko";
        private readonly int port = 3306;

        // Método que devolve a string de ligação
        public string StringdeLigacao()
        {
           
            return $"Server={host};Port={port};Database={bd};Uid={utilizador};Pwd={pass};";
        }

        // Executa INSERT
        public int NonQuery(string sql)
        {
            try
            {
                using (MySqlConnection conexao = new MySqlConnection(StringdeLigacao()))
                {
                    conexao.Open();
                    using (MySqlCommand comando = new MySqlCommand(sql, conexao))
                    {
                        return comando.ExecuteNonQuery(); // devolve nº de linhas afetadas
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Erro na execução do comando: " + ex);
                return -1; // sinaliza erro
            }
        }

        public bool InserirExtrato(Transacao t)
        {
            try
            {
                using (var conexao = new MySqlConnection(StringdeLigacao()))
                {
                    conexao.Open();

                    string sql = @"INSERT INTO extmovs_bpi
(id_user, data_mov, data_valor, descricao_movimento, debito, credito, id_categoria)
VALUES (@id_user, @data_mov, @data_valor, @descricao_movimento, @debito, @credito, @id_categoria)";

                    using (var cmd = new MySqlCommand(sql, conexao))
                    {
                        cmd.Parameters.AddWithValue("@id_user", t.IdUser);
                        cmd.Parameters.AddWithValue("@data_mov", t.DataMov);
                        cmd.Parameters.AddWithValue("@data_valor", t.DataValor);
                        cmd.Parameters.AddWithValue("@descricao_movimento", t.DescricaoMovimento ?? string.Empty);

                        object debito = t.Debito.HasValue ? t.Debito.Value : DBNull.Value;
                        object credito = t.Credito.HasValue ? t.Credito.Value : DBNull.Value;

                        cmd.Parameters.AddWithValue("@debito", debito);
                        cmd.Parameters.AddWithValue("@credito", credito);

                        object idCat = t.IdCategoria.HasValue ? t.IdCategoria.Value : DBNull.Value;
                        cmd.Parameters.AddWithValue("@id_categoria", idCat);

                        int linhasAfetadas = cmd.ExecuteNonQuery();
                        
                        if (linhasAfetadas <= 0)
                        {
                            Debug.WriteLine("Nenhuma linha foi inserida na base de dados.");
                            return false;
                        }
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Erro ao inserir extrato: " + ex.Message);
                Debug.WriteLine("Stack trace: " + ex.StackTrace);
                if (ex.InnerException != null)
                {
                    Debug.WriteLine("Inner exception: " + ex.InnerException.Message);
                }
                throw; // Re-lança a exceção para que possa ser capturada no método chamador
            }
        }

        // Buscar todas as transações de um utilizador
        public List<Transacao> BuscarTransacoes(int idUser)
        {
            var lista = new List<Transacao>();
            try
            {
                using (var conexao = new MySqlConnection(StringdeLigacao()))
                {
                    conexao.Open();
                    string sql = @"SELECT t.id, t.id_user, t.data_mov, t.data_valor, t.descricao_movimento, t.debito, t.credito, t.id_categoria, c.Tipo as nome_categoria
                                   FROM extmovs_bpi t
                                   LEFT JOIN categoria c ON t.id_categoria = c.id_categoria
                                   WHERE t.id_user = @id_user 
                                   ORDER BY t.data_mov DESC, t.id DESC";

                    using (var cmd = new MySqlCommand(sql, conexao))
                    {
                        cmd.Parameters.AddWithValue("@id_user", idUser);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var transacao = new Transacao
                                {
                                    Id = Convert.ToInt32(reader["id"]),
                                    IdUser = Convert.ToInt32(reader["id_user"]),
                                    DataMov = Convert.ToDateTime(reader["data_mov"]),
                                    DataValor = Convert.ToDateTime(reader["data_valor"]),
                                    DescricaoMovimento = reader["descricao_movimento"]?.ToString() ?? string.Empty,
                                    IdCategoria = reader["id_categoria"] != DBNull.Value ? Convert.ToInt32(reader["id_categoria"]) : null,
                                    NomeCategoria = reader["nome_categoria"]?.ToString()
                                };

                                if (reader["debito"] != DBNull.Value)
                                    transacao.Debito = Convert.ToDecimal(reader["debito"]);

                                if (reader["credito"] != DBNull.Value)
                                    transacao.Credito = Convert.ToDecimal(reader["credito"]);

                                lista.Add(transacao);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Erro ao buscar transações: " + ex.Message);
                throw;
            }
            return lista;
        }

        // Atualizar uma transação
        public bool AtualizarTransacao(Transacao t)
        {
            try
            {
                using (var conexao = new MySqlConnection(StringdeLigacao()))
                {
                    conexao.Open();
                    string sql = @"UPDATE extmovs_bpi 
                                   SET data_mov = @data_mov, 
                                       data_valor = @data_valor, 
                                       descricao_movimento = @descricao_movimento, 
                                       debito = @debito, 
                                       credito = @credito,
                                       id_categoria = @id_categoria
                                   WHERE id = @id AND id_user = @id_user";

                    using (var cmd = new MySqlCommand(sql, conexao))
                    {
                        cmd.Parameters.AddWithValue("@id", t.Id);
                        cmd.Parameters.AddWithValue("@id_user", t.IdUser);
                        cmd.Parameters.AddWithValue("@data_mov", t.DataMov);
                        cmd.Parameters.AddWithValue("@data_valor", t.DataValor);
                        cmd.Parameters.AddWithValue("@descricao_movimento", t.DescricaoMovimento ?? string.Empty);

                        object debito = t.Debito.HasValue ? t.Debito.Value : DBNull.Value;
                        object credito = t.Credito.HasValue ? t.Credito.Value : DBNull.Value;

                        cmd.Parameters.AddWithValue("@debito", debito);
                        cmd.Parameters.AddWithValue("@credito", credito);

                        object idCat = t.IdCategoria.HasValue ? t.IdCategoria.Value : DBNull.Value;
                        cmd.Parameters.AddWithValue("@id_categoria", idCat);

                        int linhasAfetadas = cmd.ExecuteNonQuery();
                        return linhasAfetadas > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Erro ao atualizar transação: " + ex.Message);
                throw;
            }
        }

        // Eliminar uma transação
        public bool EliminarTransacao(int id, int idUser)
        {
            try
            {
                using (var conexao = new MySqlConnection(StringdeLigacao()))
                {
                    conexao.Open();
                    string sql = @"DELETE FROM extmovs_bpi 
                                   WHERE id = @id AND id_user = @id_user";

                    using (var cmd = new MySqlCommand(sql, conexao))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@id_user", idUser);
                        int linhasAfetadas = cmd.ExecuteNonQuery();
                        return linhasAfetadas > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Erro ao eliminar transação: " + ex.Message);
                throw;
            }
        }


        public List<Categoria> BuscarCategorias()
        {
            var lista = new List<Categoria>();
            try
            {
                using (var conexao = new MySqlConnection(StringdeLigacao()))
                {
                    conexao.Open();
                    string sql = "SELECT id_categoria, Tipo FROM categoria ORDER BY Tipo";
                    using (var cmd = new MySqlCommand(sql, conexao))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new Categoria
                                {
                                    Id = Convert.ToInt32(reader["id_categoria"]),
                                    Tipo = reader["Tipo"].ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Erro ao buscar categorias: " + ex.Message);
            }
            return lista;
        }

        public bool AtualizarCategoriaTransacao(int idTransacao, int? idCategoria)
        {
            try
            {
                using (var conexao = new MySqlConnection(StringdeLigacao()))
                {
                    conexao.Open();
                    string sql = "UPDATE extmovs_bpi SET id_categoria = @id_categoria WHERE id = @id";
                    using (var cmd = new MySqlCommand(sql, conexao))
                    {
                        cmd.Parameters.AddWithValue("@id", idTransacao);
                        object catVal = idCategoria.HasValue ? idCategoria.Value : DBNull.Value;
                        cmd.Parameters.AddWithValue("@id_categoria", catVal);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Erro ao atualizar categoria: " + ex.Message);
                return false;
            }
        }

        public int InserirCategoria(string nome)
        {
            try
            {
                using (var conexao = new MySqlConnection(StringdeLigacao()))
                {
                    conexao.Open();
                    string sql = "INSERT INTO categoria (Tipo) VALUES (@tipo); SELECT LAST_INSERT_ID();";
                    using (var cmd = new MySqlCommand(sql, conexao))
                    {
                        cmd.Parameters.AddWithValue("@tipo", nome);
                        return Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Erro ao inserir categoria: " + ex.Message);
                return -1;
            }
        }
    }

}
