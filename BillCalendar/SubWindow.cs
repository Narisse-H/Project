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

    public string Income_content { get; private set; } = "";
    public string Expense_content { get; private set; } = "";
    public bool Is_income { get; private set; } = false;
    public bool Is_expense { get; private set; } = false;

    private void Check_click(object sender, RoutedEventArgs e)
    {
        Income_content = IncomeTextBox.Text;
        Expense_content = ExpenseTextBox.Text;
        Is_income = IncomeCheckBox.IsChecked ?? false;
        Is_expense = ExpenseCheckBox.IsChecked ?? false;
        //MessageBox.Show("Check button clicked!");
    }

    private void YearChanged(object sender, TextChangedEventArgs e)
    {
        // Handle year text change event
        // You can add your logic here to respond to changes in the year input
    }

    private void MonthChanged(object sender, SelectionChangedEventArgs e)
    {
        // Handle month selection change event
        // You can add your logic here to respond to changes in the month selection
    }
}