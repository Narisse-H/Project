using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Launcher;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void CloseWindow(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OptionsWindow(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("OptionsWindow clicked!");
    }
    private void LoginWindow(object sender, RoutedEventArgs e)
    {
        var login_window = new Login
        {
            Owner = this
        };
        login_window.Show();
        //MessageBox.Show("OptionsWindow clicked!");
    }
}