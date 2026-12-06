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

namespace BillCalendar;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class SubWindow : Window
{
    public SubWindow()
    {
        InitializeComponent();
    }

    private void Check_click(object sender, RoutedEventArgs e)
    {
        //MessageBox.Show("Check button clicked!");
    }
}