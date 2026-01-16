using Planely2.Security;

namespace Planely2;

public partial class Login : ContentPage
{
    public Login()
    {
        InitializeComponent();
    }
    private async void OnLabelTapped(object sender, EventArgs e)
    {
        // Navega para a SecondPage
        await Navigation.PushAsync(new Registo());
    }

    private async void btnEntrar(object sender, EventArgs e)
    {
        bool dentro = false;
        ValidarEmail.IsVisible = false;
        ValidarPass.IsVisible = false;
        ValidarLogin.IsVisible = false;
        bool txtVazio = false;

            dentro = false;
            if (string.IsNullOrEmpty(Lgmail.Text))
            {
                ValidarEmail.IsVisible = true;
                txtVazio = true;
                dentro = true;
                
            }
            if (string.IsNullOrEmpty(Lpass.Text))
            {
                ValidarPass.IsVisible = true;
                txtVazio = true;
                dentro = true;
                
            }

        if (dentro == true)
            return;
        
        string gmail = Lgmail.Text?.Trim() ?? string.Empty;
        string pass = Encrypt.EncryptString(Lpass.Text, "joao") ?? string.Empty;
        
        Utilizador utilizador = new Utilizador();
        int resultado = utilizador.Autenticar(gmail, pass);

        if (resultado > 0)
        {

            string nomeUtilizador = utilizador.Nome;
            SessaoAtual.Definir(resultado, string.IsNullOrWhiteSpace(nomeUtilizador) ? gmail : nomeUtilizador);
            await Navigation.PushAsync(new Pagina());
        }
        else if (resultado == 0)
        {
            if (txtVazio == false)
                ValidarLogin.IsVisible = true;

        }
        else
        {
            await DisplayAlert("Erro", "Erro ao conectar � base de dados.", "OK");
        }
    }
}