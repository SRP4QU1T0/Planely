using Planely2.Security;
using System.Text.RegularExpressions;

namespace Planely2;

public partial class Registo : ContentPage
{
    private bool _isPasswordVisible;

    public Registo()
    {
        InitializeComponent();
    }

    private async void OnLabelTapped(object sender, EventArgs e)
    {
        // Navega para a SecondPage
        await Navigation.PushAsync(new Login());
    }

    private async void btnRegisto(object sender, EventArgs e)
    {
        if (!ValidarCampos())
        {
            return;
        }


        // Criar novo utilizador
        Utilizador utilizador = new Utilizador
        {
            Nome = Rnome.Text,
            Sobrenome = Rsobrenome.Text,
            Gmail = Rgmail.Text,
            Pass = Encrypt.EncryptString(Rpass.Text, "joao")
        };

        // Inserir na base de dados
        int resultado = utilizador.Inserir();
        await Navigation.PushAsync(new Login());
    }

    private bool ValidarCampos()
    {
        bool valido = true;
        OcultarMensagensErro();

        string nome = Rnome.Text?.Trim() ?? string.Empty;
        string sobrenome = Rsobrenome.Text?.Trim() ?? string.Empty;
        string email = Rgmail.Text?.Trim() ?? string.Empty;
        string password = Rpass.Text ?? string.Empty;
        string confirmar = RconfirmPass.Text ?? string.Empty;

        var apenasLetras = new Regex(@"^[A-Za-zÀ-ÿ\s]+$");

        if (string.IsNullOrWhiteSpace(nome) || !apenasLetras.IsMatch(nome))
        {
            NomeErroLabel.IsVisible = true;
            valido = false;
        }

        if (string.IsNullOrWhiteSpace(sobrenome) || !apenasLetras.IsMatch(sobrenome))
        {
            SobrenomeErroLabel.IsVisible = true;
            valido = false;
        }

        if (string.IsNullOrWhiteSpace(email) || !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.(com|pt)$", RegexOptions.IgnoreCase))
        {
            EmailErroLabel.IsVisible = true;
            valido = false;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            PasswordErroLabel.IsVisible = true;
            valido = false;
        }

        if (string.IsNullOrWhiteSpace(confirmar))
        {
            ConfirmPasswordErroLabel.IsVisible = true;
            valido = false;
        }
        else if (!string.Equals(password, confirmar, StringComparison.Ordinal))
        {
            ConfirmPasswordErroLabel.IsVisible = true;
            valido = false;
        }

        return valido;
    }

    private void OcultarMensagensErro()
    {
        NomeErroLabel.IsVisible = false;
        SobrenomeErroLabel.IsVisible = false;
        EmailErroLabel.IsVisible = false;
        PasswordErroLabel.IsVisible = false;
        ConfirmPasswordErroLabel.IsVisible = false;
    }

    private void OnTogglePasswordClicked(object sender, EventArgs e)
    {
        _isPasswordVisible = !_isPasswordVisible;
        Rpass.IsPassword = !_isPasswordVisible;
        // Corrigido: use a propriedade Source ao invés de ImageSource
        TogglePassButton.Source = "olho.png";
    }
}