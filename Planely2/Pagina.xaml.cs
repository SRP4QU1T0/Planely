using System.Diagnostics; // Adicione esta linha no topo do arquivo

namespace Planely2;

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

public partial class Pagina : ContentPage
{
    private conexaoBd conexao = new conexaoBd();
    private ObservableCollection<TransacaoViewModel> transacoes = new ObservableCollection<TransacaoViewModel>();
    private bool _ignoreSelectAllEvent = false;
    private bool _isBulkUpdating = false;

	public Pagina()
	{
		InitializeComponent();
        listaTransacoes.ItemsSource = transacoes;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        CarregarTransacoes();
    }

    private void CarregarTransacoes()
    {
        try
        {
            if (!SessaoAtual.EstaAutenticado)
            {
                transacoes.Clear();
                lblSemTransacoes.IsVisible = true;
                return;
            }

            var transacoesDb = conexao.BuscarTransacoes(SessaoAtual.IdUtilizador);
            transacoes.Clear();

            foreach (var t in transacoesDb)
            {
                var vm = new TransacaoViewModel(t);
                vm.PropertyChanged += Transacao_PropertyChanged;
                transacoes.Add(vm);
            }

            lblSemTransacoes.IsVisible = transacoes.Count == 0;
        }
        catch (Exception ex)
        {
            DisplayAlert("Erro", $"Erro ao carregar transações: {ex.Message}", "OK");
        }
    }

    private async void OnEditarClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is TransacaoViewModel transacao)
        {
            try
            {
                if (!SessaoAtual.EstaAutenticado)
                {
                    await DisplayAlert("Sessão expirada", "Por favor volte a iniciar sessão.", "OK");
                    await Navigation.PopToRootAsync();
                    return;
                }

                // Criar página de edição ou modal
                var paginaEdicao = new EditarTransacaoPage(transacao.Transacao);
                await Navigation.PushAsync(paginaEdicao);
            }
            catch (Exception ex)
            {
                await DisplayAlert("Erro", $"Erro ao editar transação: {ex.Message}", "OK");
            }
        }
    }

    private async void OnEliminarClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is TransacaoViewModel transacao)
        {
            try
            {
                if (!SessaoAtual.EstaAutenticado)
                {
                    await DisplayAlert("Sessão expirada", "Por favor volte a iniciar sessão.", "OK");
                    await Navigation.PopToRootAsync();
                    return;
                }

                bool confirmar = await DisplayAlert(
                    "Confirmar Eliminação",
                    $"Tem certeza que deseja eliminar a transação:\n{transacao.DescricaoMovimento}?",
                    "Sim",
                    "Não");

                if (confirmar)
                {
                    bool eliminado = conexao.EliminarTransacao(transacao.Transacao.Id, SessaoAtual.IdUtilizador);
                    if (eliminado)
                    {
                        await DisplayAlert("Sucesso", "Transação eliminada com sucesso.", "OK");
                        CarregarTransacoes();
                    }
                    else
                    {
                        await DisplayAlert("Erro", "Não foi possível eliminar a transação.", "OK");
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Erro", $"Erro ao eliminar transação: {ex.Message}", "OK");
            }
        }
    }

    private async void OnCategoriaClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is TransacaoViewModel transacao)
        {
            try
            {
                if (!SessaoAtual.EstaAutenticado)
                {
                    await DisplayAlert("Sessão expirada", "Por favor volte a iniciar sessão.", "OK");
                    await Navigation.PopToRootAsync();
                    return;
                }

                // Mostrar diálogo para escolher categoria
                // Atualizado conforme nova lista
                string[] categorias = { 
                    "Comunicações", "Crédito Pessoal", "Cuidados Pessoais", "Diversos", 
                    "Educação", "Energia e Água", "Férias", "Habitação e Rendas", 
                    "Impostos e Contribuições", "Lazer", "Levantamentos", "Mobiliário e Eletrodomésticos", 
                    "Poupança e Investimentos", "Restauração", "Saúde", "Seguros", 
                    "Supermercado", "Transportes", "Vestuário e acessórios" 
                };
                string categoriaEscolhida = await DisplayActionSheet(
                    "Escolher Categoria",
                    "Cancelar",
                    null,
                    categorias);

                if (!string.IsNullOrEmpty(categoriaEscolhida) && categoriaEscolhida != "Cancelar")
                {
                    // Buscar categorias da BD para encontrar o ID correspondente
                    var todasCategorias = conexao.BuscarCategorias();
                    var categoriaObj = todasCategorias.FirstOrDefault(c => c.Tipo.Equals(categoriaEscolhida, StringComparison.OrdinalIgnoreCase));

                    if (categoriaObj != null)
                    {
                        // Existe, usar ID
                        bool sucesso = conexao.AtualizarCategoriaTransacao(transacao.Transacao.Id, categoriaObj.Id);
                        if (sucesso)
                        {
                            await DisplayAlert("Sucesso", $"Categoria '{categoriaEscolhida}' associada à transação.", "OK");
                            transacao.Transacao.IdCategoria = categoriaObj.Id;
                            transacao.Transacao.NomeCategoria = categoriaObj.Tipo;
                            // CarregarTransacoes(); // Opcional
                        }
                        else
                        {
                            await DisplayAlert("Erro", "Não foi possível atualizar a categoria na base de dados.", "OK");
                        }
                    }
                    else
                    {
                        // Não existe, criar
                        int newId = conexao.InserirCategoria(categoriaEscolhida);
                        if (newId != -1)
                        {
                            bool sucesso = conexao.AtualizarCategoriaTransacao(transacao.Transacao.Id, newId);
                            if (sucesso)
                            {
                                await DisplayAlert("Sucesso", $"Categoria '{categoriaEscolhida}' criada e associada.", "OK");
                                transacao.Transacao.IdCategoria = newId;
                                transacao.Transacao.NomeCategoria = categoriaEscolhida;
                            }
                            else
                            {
                                await DisplayAlert("Erro", "Categoria criada, mas falha ao associar.", "OK");
                            }
                        }
                        else
                        {
                             await DisplayAlert("Erro", $"Falha ao criar categoria '{categoriaEscolhida}'.", "OK");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Erro", $"Erro ao adicionar categoria: {ex.Message}", "OK");
            }
        }
    }

    private void OnSelecionarTodasCheckedChanged(object sender, CheckedChangedEventArgs e)
    {
        if (_ignoreSelectAllEvent) return;

        bool selecionar = e.Value;
        
        _isBulkUpdating = true;
        try
        {
            foreach (var transacao in transacoes)
            {
                // Evitar disparar eventos desnecessários se o valor já for o mesmo
                if (transacao.IsSelected != selecionar)
                {
                    transacao.IsSelected = selecionar;
                }
            }
        }
        finally
        {
            _isBulkUpdating = false;
        }
        
        AtualizarContadorSelecionadas();
    }

    private void Transacao_PropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TransacaoViewModel.IsSelected))
        {
            // Se estivermos numa atualização em massa (Select All), não verificamos cada item
            // para evitar re-entrância desnecessária ou desmarcar o "Select All" prematuramente
            if (!_isBulkUpdating)
            {
                VerificarSeTodasSelecionadas();
            }
            AtualizarContadorSelecionadas();
        }
    }

    private void VerificarSeTodasSelecionadas()
    {
        if (transacoes.Count == 0) return;

        bool todasSelecionadas = transacoes.All(t => t.IsSelected);
        
        // Evitar loop infinito atualizando a checkbox sem disparar o evento
        if (chkSelecionarTodas.IsChecked != todasSelecionadas)
        {
            _ignoreSelectAllEvent = true;
            chkSelecionarTodas.IsChecked = todasSelecionadas;
            _ignoreSelectAllEvent = false;
        }
    }


    public void AtualizarContadorSelecionadas()
    {
        int selecionadas = transacoes.Count(t => t.IsSelected);
        lblContadorSelecionadas.Text = $"{selecionadas} selecionada(s)";
        barraAcoesSelecionadas.IsVisible = selecionadas > 0;
    }

    private async void OnEliminarSelecionadasClicked(object sender, EventArgs e)
    {
        try
        {
            if (!SessaoAtual.EstaAutenticado)
            {
                await DisplayAlert("Sessão expirada", "Por favor volte a iniciar sessão.", "OK");
                await Navigation.PopToRootAsync();
                return;
            }

            var selecionadas = transacoes.Where(t => t.IsSelected).ToList();
            
            if (selecionadas.Count == 0)
            {
                await DisplayAlert("Aviso", "Selecione pelo menos uma transação.", "OK");
                return;
            }

            bool confirmar = await DisplayAlert(
                "Confirmar Eliminação",
                $"Tem certeza que deseja eliminar {selecionadas.Count} transação(ões)?",
                "Sim",
                "Não");

            if (confirmar)
            {
                int eliminadas = 0;
                foreach (var transacao in selecionadas)
                {
                    try
                    {
                        bool eliminado = conexao.EliminarTransacao(transacao.Transacao.Id, SessaoAtual.IdUtilizador);
                        if (eliminado) eliminadas++;
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Erro ao eliminar transação {transacao.Transacao.Id}: {ex.Message}");
                    }
                }

                await DisplayAlert("Sucesso", 
                    $"{eliminadas} transação(ões) eliminada(s) com sucesso.", 
                    "OK");
                
                // Recarregar transações e sair do modo seleção
                CarregarTransacoes();
                AtualizarContadorSelecionadas();
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Erro ao eliminar transações: {ex.Message}", "OK");
        }
    }

    private async void OnCategorizarSelecionadasClicked(object sender, EventArgs e)
    {
        try
        {
            if (!SessaoAtual.EstaAutenticado)
            {
                await DisplayAlert("Sessão expirada", "Por favor volte a iniciar sessão.", "OK");
                await Navigation.PopToRootAsync();
                return;
            }

            var selecionadas = transacoes.Where(t => t.IsSelected).ToList();
            
            if (selecionadas.Count == 0)
            {
                await DisplayAlert("Aviso", "Selecione pelo menos uma transação.", "OK");
                return;
            }

            // Lista de categorias fixa conforme imagem do utilizador
            string[] nomesCategorias = { 
                "Comunicações", "Crédito Pessoal", "Cuidados Pessoais", "Diversos", 
                "Educação", "Energia e Água", "Férias", "Habitação e Rendas", 
                "Impostos e Contribuições", "Lazer", "Levantamentos", "Mobiliário e Eletrodomésticos", 
                "Poupança e Investimentos", "Restauração", "Saúde", "Seguros", 
                "Supermercado", "Transportes", "Vestuário e acessórios" 
            };

            string categoriaEscolhida = await DisplayActionSheet(
                $"Categorizar {selecionadas.Count} transação(ões)",
                "Cancelar",
                null,
                nomesCategorias);

            if (!string.IsNullOrEmpty(categoriaEscolhida) && categoriaEscolhida != "Cancelar")
            {
                // Verificar se categoria existe na BD, senão criar
                var categoriasDb = conexao.BuscarCategorias();
                var categoriaObj = categoriasDb.FirstOrDefault(c => c.Tipo.Equals(categoriaEscolhida, StringComparison.OrdinalIgnoreCase));
                
                int idCategoria;

                if (categoriaObj == null)
                {
                    // Categoria não existe, criar nova
                    idCategoria = conexao.InserirCategoria(categoriaEscolhida);
                    if (idCategoria == -1)
                    {
                        await DisplayAlert("Erro", "Falha ao criar nova categoria na base de dados.", "OK");
                        return;
                    }
                }
                else
                {
                    idCategoria = categoriaObj.Id;
                }

                // Aplicar categoria a todas as selecionadas
                int sucesso = 0;
                foreach (var transacao in selecionadas)
                {
                    try
                    {
                        if (conexao.AtualizarCategoriaTransacao(transacao.Transacao.Id, idCategoria))
                        {
                            sucesso++;
                            // Atualizar na view model também para refletir (se houver UI para isso)
                            transacao.Transacao.IdCategoria = idCategoria;
                            transacao.Transacao.NomeCategoria = categoriaEscolhida;
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Erro ao categorizar transação {transacao.Transacao.Id}: {ex.Message}");
                    }
                }

                await DisplayAlert("Sucesso", 
                    $"Categoria '{categoriaEscolhida}' aplicada a {sucesso} transação(ões).", 
                    "OK");
                
                
                // Limpar seleção
                foreach(var t in transacoes) t.IsSelected = false;
                chkSelecionarTodas.IsChecked = false;
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Erro ao categorizar transações: {ex.Message}", "OK");
        }
    }

    private async void OnAdicionarTransacaoClicked(object sender, EventArgs e)
    {
        try
        {
            if (!SessaoAtual.EstaAutenticado)
            {
                await DisplayAlert("Sessão expirada", "Por favor volte a iniciar sessão.", "OK");
                await Navigation.PopToRootAsync();
                return;
            }

            // Navegar para a página de importar extrato
            await Navigation.PushAsync(new ImportarExtratoPage());
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Erro ao navegar: {ex.Message}", "OK");
        }
    }
}

// Classe ViewModel para exibir transações com propriedades calculadas
public class TransacaoViewModel : INotifyPropertyChanged
{
    public Transacao Transacao { get; private set; }
    public string DescricaoMovimento => Transacao.DescricaoMovimento;
    public DateTime DataMov => Transacao.DataMov;
    public string ValorFormatado { get; private set; }
    public Color CorValor { get; private set; }

    private bool _isSelected = false;
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected != value)
            {
                _isSelected = value;
                OnPropertyChanged(nameof(IsSelected));
                OnPropertyChanged(nameof(CorFundo));
            }
        }
    }

    public Color CorFundo => _isSelected ? Color.FromRgba(0, 89, 255, 0.1) : Colors.White;

    public event PropertyChangedEventHandler PropertyChanged;

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public TransacaoViewModel(Transacao transacao)
    {
        Transacao = transacao;
        CalcularValor();
    }

    private void CalcularValor()
    {
        if (Transacao.Debito.HasValue)
        {
            ValorFormatado = $"Débito: {Transacao.Debito.Value.ToString("C", CultureInfo.GetCultureInfo("pt-PT"))}";
            CorValor = Colors.Red;
        }
        else if (Transacao.Credito.HasValue)
        {
            ValorFormatado = $"Crédito: {Transacao.Credito.Value.ToString("C", CultureInfo.GetCultureInfo("pt-PT"))}";
            CorValor = Colors.Green;
        }
        else
        {
            ValorFormatado = "Valor: €0,00";
            CorValor = Colors.Gray;
        }
    }
}
