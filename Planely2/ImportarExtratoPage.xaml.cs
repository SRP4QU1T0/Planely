namespace Planely2;

using ClosedXML.Excel;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

public partial class ImportarExtratoPage : ContentPage
{
    conexaoBd conexao = new conexaoBd();

    public ImportarExtratoPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        AtualizarAvatar();
        FecharMenu();
        CarregarCategorias();
    }

    private void CarregarCategorias()
    {
        var categorias = conexao.BuscarCategorias();
        pkCategoria.ItemsSource = categorias;
    }

    private void MostrarExcel(object sender, EventArgs e)
    {
        ExcelView.IsVisible = true;
        ManualView.IsVisible = false;
    }

    private void MostrarManual(object sender, EventArgs e)
    {
        ExcelView.IsVisible = false;
        ManualView.IsVisible = true;
    }

    private async void GuardarManual(object sender, EventArgs e)
    {
        bool dentro = false;
        ValidarDescricao.IsVisible = false;
        ValidarValor.IsVisible = false;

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
                dentro = true;
            }

            if (string.IsNullOrWhiteSpace(valorText))
            {
                ValidarValor.IsVisible = true;
                dentro = true;
            }

            if (dentro)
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

            var transacao = new Transacao
            {
                IdUser = SessaoAtual.IdUtilizador,
                DataMov = dataSelecionada,
                DataValor = dataSelecionada,
                DescricaoMovimento = descricao,
                Debito = debito,
                Credito = credito
            };

            var categoriaSelecionada = pkCategoria.SelectedItem as Categoria;
            transacao.IdCategoria = categoriaSelecionada?.Id;

            try
            {
                var inseriu = conexao.InserirExtrato(transacao);
                if (inseriu)
                {
                    await DisplayAlert("Sucesso", "Transação guardada com sucesso.", "OK");

                    if (txtDescricao != null)
                        txtDescricao.Text = string.Empty;
                    if (txtValor != null)
                        txtValor.Text = string.Empty;
                    if (pkTipo != null)
                        pkTipo.SelectedIndex = -1;
                    if (dpData != null)
                        dpData.Date = DateTime.Today;
                    if (pkCategoria != null)
                        pkCategoria.SelectedIndex = -1;
                }
            }
            catch (Exception exDb)
            {
                await DisplayAlert("Erro na Base de Dados", $"Erro ao guardar transação: {exDb.Message}\n\nDetalhes: {exDb.GetType().Name}", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Ocorreu um erro: {ex.Message}", "OK");
        }
    }

    private async void OnImportClicked(object sender, EventArgs e)
    {
        try
        {
            if (!SessaoAtual.EstaAutenticado)
            {
                await DisplayAlert("Sessão expirada", "Por favor volte a iniciar sessão.", "OK");
                await Navigation.PopToRootAsync();
                return;
            }

            var result = await FilePicker.PickAsync(new PickOptions
            {
                PickerTitle = "Selecione o ficheiro Excel do extrato",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.WinUI, new[] { ".xlsx", ".xls" } },
                    { DevicePlatform.Android, new[] { "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "application/vnd.ms-excel" } },
                    { DevicePlatform.iOS, new[] { "com.microsoft.excel.xls", "org.openxmlformats.spreadsheetml.sheet" } },
                    { DevicePlatform.MacCatalyst, new[] { "com.microsoft.excel.xls", "org.openxmlformats.spreadsheetml.sheet" } }
                })
            });

            if (result == null)
                return;

            using var stream = await result.OpenReadAsync();
            var transacoes = await LerExcelAsync(stream);

            if (transacoes.Count == 0)
            {
                lblStatus.Text = "❌ Nenhuma transação encontrada.";
                lblStatus.TextColor = Colors.Red;
            }
            else
            {
                int inseridas = 0;
                foreach (var t in transacoes)
                {
                    try
                    {
                        t.IdUser = SessaoAtual.IdUtilizador;
                        bool ok = conexao.InserirExtrato(t);
                        if (ok) inseridas++;
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Erro ao inserir transação: {ex.Message}");
                    }
                }

                if (inseridas > 0)
                {
                    lblStatus.Text = "✔ Extrato importado com sucesso!";
                    lblStatus.TextColor = Colors.Green;
                }
                else
                {
                    lblStatus.Text = "❌ Nenhuma transação encontrada.";
                    lblStatus.TextColor = Colors.Red;
                }
            }

            lblStatus.IsVisible = true;
            await lblStatus.FadeTo(1, 600);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Ocorreu um erro: {ex.Message}", "OK");
        }
    }

    private async Task<List<Transacao>> LerExcelAsync(Stream excelStream)
    {
        var lista = new List<Transacao>();
        using var workbook = new XLWorkbook(excelStream);
        var sheet = workbook.Worksheets.Worksheet(1);

        const int headerRowIndex = 13;
        foreach (var row in sheet.RowsUsed())
        {
            if (row.RowNumber() <= headerRowIndex)
                continue;

            try
            {
                var dataMov = ParseDateFromCell(row.Cell(1));
                var dataValor = ParseDateFromCell(row.Cell(2));
                var descricao = row.Cell(3).GetString().Trim();

                var debito = ParseDecimalFromCell(row.Cell(4));
                var credito = ParseDecimalFromCell(row.Cell(5));

                bool linhaVazia = dataMov == null && dataValor == null &&
                  string.IsNullOrWhiteSpace(descricao) &&
                  !debito.HasValue && !credito.HasValue;
                if (linhaVazia) continue;

                lista.Add(new Transacao
                {
                    DataMov = dataMov ?? dataValor ?? DateTime.MinValue,
                    DataValor = dataValor ?? dataMov ?? DateTime.MinValue,
                    DescricaoMovimento = descricao,
                    Debito = debito,
                    Credito = credito
                });
            }
            catch
            {
                // ignora linhas inválidas
            }
        }

        return lista;
    }

    private decimal? ParseDecimalFromCell(IXLCell cell)
    {
        if (cell == null || cell.IsEmpty()) return null;

        try
        {
            if (cell.DataType == XLDataType.Number)
            {
                if (cell.TryGetValue<double>(out var d))
                    return Convert.ToDecimal(d);
            }
        }
        catch { }

        var s = cell.GetString();
        if (string.IsNullOrWhiteSpace(s)) return null;

        s = s.Trim();
        s = s.Replace("\u00A0", "");
        s = s.Replace(" ", "");
        s = s.Replace("€", "");
        s = s.Replace("$", "");

        bool isNegative = false;
        if (s.StartsWith("(") && s.EndsWith(")"))
        {
            isNegative = true;
            s = s.Substring(1, s.Length - 2);
        }

        if (s.Contains(".") && s.Contains(","))
        {
            s = s.Replace(".", "");
            s = s.Replace(",", ".");
        }
        else if (s.Contains(",") && !s.Contains("."))
        {
            s = s.Replace(",", ".");
        }

        s = Regex.Replace(s, @"[^\d\.\-]", "");

        if (string.IsNullOrEmpty(s)) return null;

        if (decimal.TryParse(s, NumberStyles.Number | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var result))
        {
            if (isNegative) result = -result;
            return result;
        }

        return null;
    }

    private DateTime? ParseDateFromCell(IXLCell cell)
    {
        if (cell == null || cell.IsEmpty()) return null;

        try
        {
            if (cell.DataType == XLDataType.DateTime || cell.DataType == XLDataType.Number)
            {
                if (cell.TryGetValue<DateTime>(out var dt))
                    return dt;
            }
        }
        catch { }

        var s = cell.GetString()?.Trim();
        if (string.IsNullOrEmpty(s)) return null;

        var formats = new[] { "dd-MM-yyyy", "dd/MM/yyyy", "dd-MM-yyyy HH:mm:ss", "dd/MM/yyyy HH:mm:ss", "yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss" };

        if (DateTime.TryParseExact(s, formats, CultureInfo.GetCultureInfo("pt-PT"), DateTimeStyles.None, out var exactDt))
            return exactDt;

        if (DateTime.TryParse(s, CultureInfo.GetCultureInfo("pt-PT"), DateTimeStyles.AssumeLocal, out var dt2))
            return dt2;

        if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dt3))
            return dt3;

        return null;
    }

    private async void OnAvatarClicked(object sender, EventArgs e)
    {
        if (!SessaoAtual.EstaAutenticado)
        {
            await DisplayAlert("Sessão expirada", "Por favor volte a iniciar sessão.", "OK");
            await Navigation.PopToRootAsync();
            return;
        }

        UserMenu.IsVisible = !UserMenu.IsVisible;
    }

    private void AtualizarAvatar()
    {
        if (AvatarButton == null)
            return;

        // TODO: quando houver imagem por utilizador, substituir esta fonte
        AvatarButton.Source = "avatar.png";
    }

    private void FecharMenu()
    {
        if (UserMenu != null)
            UserMenu.IsVisible = false;
    }

    private async void OnConfiguracoesClicked(object sender, EventArgs e)
    {
        FecharMenu();

        if (!SessaoAtual.EstaAutenticado)
        {
            await DisplayAlert("Sessão expirada", "Por favor volte a iniciar sessão.", "OK");
            await Navigation.PopToRootAsync();
            return;
        }

        await DisplayAlert("Configurações", "A página de configurações ainda não está disponível.", "OK");
        // TODO: Navegar para a página de configurações quando existir.
    }

    private async void OnTerminarSessaoClicked(object sender, EventArgs e)
    {
        FecharMenu();

        SessaoAtual.Terminar();
        await Navigation.PopToRootAsync();
    }
}