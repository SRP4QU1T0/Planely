using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Planely2
{
    public class Transacao
    {
        public int Id { get; set; }
        public int IdUser { get; set; }
        public DateTime DataMov { get; set; }
        public DateTime DataValor { get; set; }
        public string DescricaoMovimento { get; set; } = string.Empty;
        public decimal? Debito { get; set; }
        public decimal? Credito { get; set; }
        public int? IdCategoria { get; set; }
        public string NomeCategoria { get; set; }
    }
}
