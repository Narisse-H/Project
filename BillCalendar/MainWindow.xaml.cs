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
using System.Collections.ObjectModel;

namespace BillCalendar;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        for (int i = 0; i <= 6; i++)
        {
            Weekline.Items.Add(weekday[i]);
        }
        SetDate(month_offset);
    }

    private int month_offset = 0;
    private readonly string[] weekday = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];
    private readonly string[] monthname = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
    private readonly List<DayCell> daycells = [];
    private sealed class DayCell
    {
        public string Text    { get; set; } = "";
        public bool   InMonth { get; set; } = true;
        public bool   IsToday { get; set; }
        public ObservableCollection<string> Lines { get; } = [];
    }

    private void SetDate(int offset)
    {
        Daybox.Items.Clear();
        daycells.Clear();

        var today = DateTime.Today;
        var output_month = today.AddMonths(offset).Month;
        var output_year = today.AddMonths(offset).Year;
        var first = new DateTime(output_year, output_month, 1);
        int first_offset = (int)first.DayOfWeek;
        int days = DateTime.DaysInMonth(output_year, output_month);

        for (int i = 0; i < 42; i++)
        {
            var date = first.AddDays(i - first_offset);

            var a_day = new DayCell
            {
                Text    = date.Day.ToString(),
                InMonth = date.Month == output_month && date.Year == output_year,
                IsToday = date == today
            };
            daycells.Add(a_day);
            Daybox.Items.Add(a_day);
        }

        MonthText.Text = $"{monthname[output_month - 1]} {output_year}";
    }

    private void NextMonth(object sender, RoutedEventArgs e)
    {
        month_offset++;
        SetDate(month_offset);
        //MessageBox.Show("Next Month button clicked!");
    }

    private void LastMonth(object sender, RoutedEventArgs e)
    {
        month_offset--;
        SetDate(month_offset);
        //MessageBox.Show("Last Month button clicked!");
    }

    private void AddBill(object sender, RoutedEventArgs e)
    {
        var subwindow = new SubWindow();
        subwindow.Owner = this;
        if (subwindow.ShowDialog() == true)
        {
            //WIP
        }
        //MessageBox.Show("Add Bill button clicked!");
    }
}