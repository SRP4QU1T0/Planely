using System;

namespace Planely2
{
    public class Categoria
    {
        public int Id { get; set; }
        public string Tipo { get; set; }

        public override string ToString()
        {
            return Tipo;
        }
    }
}
