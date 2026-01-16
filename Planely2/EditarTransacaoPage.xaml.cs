namespace Planely2;

using System.Globalization;

public partial class EditarTransacaoPage : ContentPage
{
    private Transacao transacao;
    private conexaoBd conexao = new conexaoBd();

    public EditarTransacaoPage(Transacao transacao)
    {
        InitializeComponent();
        this.transacao = transacao;
        CarregarDados();
        CarregarCategorias();
    }

    private void CarregarDados()
    {
        txtDescricao.Text = transacao.DescricaoMovimento;
        dpData.Date = transacao.DataMov;

        if (transacao.Debito.HasValue)
        {
            txtValor.Text = Math.Abs(transacao.Debito.Value).ToString("F2", CultureInfo.GetCultureInfo("pt-PT"));
            pkTipo.SelectedIndex = 0; // Despesa
        }
        else if (transacao.Credito.HasValue)
        {
            txtValor.Text = transacao.Credito.Value.ToString("F2", CultureInfo.GetCultureInfo("pt-PT"));
            pkTipo.SelectedIndex = 1; // Receita
        }
    }

    private void CarregarCategorias()
    {
        var categorias = conexao.BuscarCategorias();
        pkCategoria.ItemsSource = categorias;

        if (transacao.IdCategoria.HasValue)
        {
            pkCategoria.SelectedItem = categorias.FirstOrDefault(c => c.Id == transacao.IdCategoria.Value);
        }
    }

    private async void OnGuardarClicked(object sender, EventArgs e)
    {
        bool dentro = false;
        ValidarDescricao.IsVisible = false;
        ValidarValor.IsVisible = false;
        bool txtVazio = false;

        try
        {
            if (!SessaoAtual.EstaAutenticado)
            {
                await DisplayAlert("Sessão expirada", "Por favor volte a iniciar sessão.", "OK");
                await Navigation.PopToRootAsync();
                return;
            }

            var descricao = txtDescricao?.Text?.Trim() ?? string.Empty;
            var valorText = txtValor?.Text?.Trim() ?? string.Empty;
            var dataSelecionada = dpData?.Date ?? DateTime.Today;
            var tipo = pkTipo?.SelectedItem as string ?? string.Empty;

            if (string.IsNullOrWhiteSpace(descricao))
            {
                ValidarDescricao.IsVisible = true;
                txtVazio = true;
                dentro = true;
            }

            if (string.IsNullOrWhiteSpace(valorText))
            {
                ValidarValor.IsVisible = true;
                txtVazio = true;
                dentro = true;
            }

            if (dentro == true)
                return;

            // Tentar parse do valor
            if (!decimal.TryParse(valorText, NumberStyles.Number | NumberStyles.AllowCurrencySymbol, CultureInfo.GetCultureInfo("pt-PT"), out var valorParsed))
            {
                var s = valorText.Replace("€", "").Replace(" ", "").Replace("\u00A0", "");
                s = s.Replace(".", "").Replace(",", ".");
                if (!decimal.TryParse(s, NumberStyles.Number | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out valorParsed))
                {
                    await DisplayAlert("Erro", "Valor inválido. Use um número válido (ex.: 1234,56).", "OK");
                    return;
                }
            }

            // Definir debito/credito conforme o tipo escolhido
            decimal? debito = null;
            decimal? credito = null;

            if (string.Equals(tipo, "Despesa", StringComparison.OrdinalIgnoreCase))
            {
                debito = -Math.Abs(valorParsed);
                credito = null;
            }
            else if (string.Equals(tipo, "Receita", StringComparison.OrdinalIgnoreCase))
            {
                debito = Math.Abs(valorParsed);
                credito = null;
            }
            else
            {
                await DisplayAlert("Erro", "Selecione o tipo (Despesa ou Receita).", "OK");
                return;
            }

            // Atualizar transação
            transacao.DataMov = dataSelecionada;
            transacao.DataValor = dataSelecionada;
            transacao.DescricaoMovimento = descricao;
            transacao.Debito = debito;
            transacao.Credito = credito;
            
            var categoriaSelecionada = pkCategoria.SelectedItem as Categoria;
            transacao.IdCategoria = categoriaSelecionada?.Id;

            try
            {
                var atualizou = conexao.AtualizarTransacao(transacao);
                if (atualizou)
                {
                    await DisplayAlert("Sucesso", "Transação atualizada com sucesso.", "OK");
                    await Navigation.PopAsync();
                }
                else
                {
                    await DisplayAlert("Erro", "Não foi possível atualizar a transação.", "OK");
                }
            }
            catch (Exception exDb)
            {
                await DisplayAlert("Erro na Base de Dados", $"Erro ao atualizar transação: {exDb.Message}", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Ocorreu um erro: {ex.Message}", "OK");
        }
    }

    private async void OnCancelarClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}
