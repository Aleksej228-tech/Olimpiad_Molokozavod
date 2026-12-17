using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using Molokozavod.Models;
using Molokozavod.Services;

namespace Molokozavod.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly BatchRepository _repository;
    private readonly ProductionRulesService _rules;
    private readonly List<Batch> _allBatches = [];
    private string _selectedStatus = "Все статусы";
    private string _selectedAge = "Все партии";
    private string _message = "Подключение к базе данных...";
    public ObservableCollection<Batch> Batches { get; } = [];
    public ObservableCollection<string> StatusFilters { get; } = ["Все статусы", "Произведено", "Реализовано", "На переработке", "Переработано", "На утилизации", "Утилизировано"];
    public ObservableCollection<string> AgeFilters { get; } = ["Все партии", "Менее 75%", "Более 75%", "Истёк срок"];
    public string SelectedStatus { get => _selectedStatus; set { _selectedStatus = value; ApplyFilters(); OnPropertyChanged(); } }
    public string SelectedAge { get => _selectedAge; set { _selectedAge = value; ApplyFilters(); OnPropertyChanged(); } }
    public string Message { get => _message; private set { _message = value; OnPropertyChanged(); } }
    public ICommand AddBatchCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand ChangeStatusCommand { get; }
    public MainViewModel(BatchRepository repository, ProductionRulesService rules)
    {
        _repository = repository; _rules = rules;
        AddBatchCommand = new RelayCommand(async () => await AddBatchAsync());
        RefreshCommand = new RelayCommand(async () => await LoadAsync());
        ChangeStatusCommand = new RelayCommand(async () => await ChangeSelectedStatusAsync(), () => SelectedBatch is not null && NextStatuses.Count > 0);
    }
    private Batch? _selectedBatch;
    public Batch? SelectedBatch { get => _selectedBatch; set { _selectedBatch = value; NextStatuses = value is null ? [] : new ObservableCollection<string>(_rules.GetAllowedTransitions(value, DateTime.Now)); OnPropertyChanged(); OnPropertyChanged(nameof(NextStatuses)); ((RelayCommand)ChangeStatusCommand).Refresh(); } }
    public ObservableCollection<string> NextStatuses { get; private set; } = [];
    public async Task InitializeAsync() { try { await LoadAsync(); } catch (Exception ex) { Message = $"Ошибка подключения: {ex.Message}"; } }
    private async Task LoadAsync()
    {
        _allBatches.Clear(); _allBatches.AddRange(await _repository.GetBatchesAsync()); ApplyFilters(); Message = $"Обновлено: {DateTime.Now:dd.MM.yyyy HH:mm:ss}. Найдено партий: {Batches.Count}";
    }
    private void ApplyFilters()
    {
        Batches.Clear();
        foreach (var batch in _allBatches.Where(x => (_selectedStatus == "Все статусы" || x.StatusName == _selectedStatus) && (_selectedAge == "Все партии" || _rules.GetAgeBucket(x, DateTime.Now) == _selectedAge))) Batches.Add(batch);
        if (_allBatches.Count > 0 && Batches.Count == 0) Message = "По выбранным фильтрам результатов нет.";
    }
    private async Task AddBatchAsync()
    {
        var dialog = new AddBatchWindow(_repository, _rules) { Owner = Application.Current.MainWindow };
        if (dialog.ShowDialog() == true) await LoadAsync();
    }
    private async Task ChangeSelectedStatusAsync()
    {
        if (SelectedBatch is null || NextStatuses.Count == 0) return;
        var next = NextStatuses[0];
        if (MessageBox.Show($"Перевести партию №{SelectedBatch.Id} в статус «{next}»?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        await _repository.ChangeStatusAsync(SelectedBatch.Id, next); await LoadAsync();
    }
}
