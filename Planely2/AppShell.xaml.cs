using Microsoft.Maui.Controls;

namespace Planely2
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Define a página de registo como a primeira página exibida
            var regPage = new Login();

            // Insere a página de registo no topo da coleção de itens do Shell
            // Se preferir manter apenas a página de registo, descomente a linha abaixo:
            // this.Items.Clear()
            this.Items.Insert(0, new ShellContent { Content = regPage, Title = "Login" });
            this.CurrentItem = this.Items[0];
        }
    }
}
