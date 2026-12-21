using System.Windows;
using System.Windows.Controls;
using DataVault.App.ViewModels;

namespace DataVault.App.Views;

/// <summary>
/// Представление компонента сохранения корректно распознанных данных.
/// Является <see cref="UserControl"/>, поэтому встраивается в любое окно или контейнер
/// CheckControl без собственного <c>App</c>.
/// </summary>
public partial class DataVaultView : UserControl
{
    private readonly DataVaultViewModel _viewModel;

    public DataVaultView(DataVaultViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
    }

    /// <summary>ViewModel компонента (доступна хосту для дополнительной интеграции).</summary>
    public DataVaultViewModel ViewModel => _viewModel;

    private void View_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void View_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            e.Handled = true;
            await _viewModel.ImportFilesAsync(files);
        }
    }
}
