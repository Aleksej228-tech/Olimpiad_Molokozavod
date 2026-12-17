using System.Collections.ObjectModel;
using System.Windows;
using Molokozavod.Models;
using Molokozavod.Services;

namespace Molokozavod;
public partial class AddBatchWindow : Window
{
    private readonly BatchRepository _repository; private readonly ProductionRulesService _rules;
    private readonly List<RawChoice> _allRawOptions = [];
    public ObservableCollection<Product> Products { get; } = []; public ObservableCollection<RawChoice> RawOptions { get; } = [];
    private Product? _selectedProduct;
    public Product? SelectedProduct { get => _selectedProduct; set { _selectedProduct = value; RefreshRawOptions(); } }
    public RawChoice? SelectedRaw { get; set; } public string RawQuantity { get; set; } = "";
    public AddBatchWindow(BatchRepository repository, ProductionRulesService rules) { InitializeComponent(); _repository = repository; _rules = rules; DataContext = this; Loaded += async (_, _) => await LoadAsync(); }
    private async Task LoadAsync() { foreach (var p in await _repository.GetProductsAsync()) Products.Add(p); _allRawOptions.AddRange((await _repository.GetRawOptionsAsync(0)).Select(r => new RawChoice(r))); RefreshRawOptions(); }
    private void RefreshRawOptions() { RawOptions.Clear(); if (SelectedProduct is null) return; foreach (var raw in _allRawOptions.Where(r => _rules.IsProductAllowed(r.ProductName, SelectedProduct.Name))) RawOptions.Add(raw); }
    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    private async void Create_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedProduct is null || SelectedRaw is null || !decimal.TryParse(RawQuantity, out var quantity) || quantity <= 0) { MessageBox.Show("Заполните продукт, сырьё и положительное количество.", "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        if (!_rules.IsProductAllowed(SelectedRaw.ProductName, SelectedProduct.Name)) { MessageBox.Show("Выбранное сырьё нельзя использовать для этого продукта.", "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        if (quantity > SelectedRaw.AvailableQuantity) { MessageBox.Show($"Недостаточно сырья. Доступно: {SelectedRaw.AvailableQuantity:N2} л.", "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        try { await _repository.AddBatchAsync(new BatchCreateRequest(SelectedProduct.Id, SelectedRaw.BatchId, quantity)); MessageBox.Show("Партия создана.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information); DialogResult = true; } catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
    public sealed class RawChoice(RawOption source) { public int BatchId => source.BatchId; public string ProductName => source.ProductName; public decimal AvailableQuantity => source.AvailableQuantity; public string DisplayName => $"#{BatchId}: {ProductName} — {AvailableQuantity:N2} л"; }
}
