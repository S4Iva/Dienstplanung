using System.Windows;
using Dienstplan.WPF.ViewModels;

namespace Dienstplan.WPF.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
    }
}
