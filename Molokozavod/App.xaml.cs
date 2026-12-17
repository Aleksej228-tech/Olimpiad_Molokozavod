using System.Windows;
using Molokozavod.Services;
using Molokozavod.ViewModels;

namespace Molokozavod;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var settings = Settings.Load();
        var database = new DatabaseService(settings.ConnectionString);
        var repository = new BatchRepository(database);
        var rules = new ProductionRulesService();
        var viewModel = new MainViewModel(repository, rules);
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        _ = viewModel.InitializeAsync();
    }
}
