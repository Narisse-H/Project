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
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        for (int i = 0; i <= 6; i++)
        {
            Weekline.Items.Add(weekday[i]);
        }
        SetDate(0);
    }

    private string[] weekday = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];
    private sealed class DayCell
    {
        public string Text    { get; set; } = "";
        public bool   InMonth { get; set; } = true;
        public bool   IsToday { get; set; }
    }

    private void SetDate(int offset)
    {
        Daybox.Items.Clear();

        var today = DateTime.Today;
        var first = new DateTime(today.AddMonths(offset).Year, today.AddMonths(offset).Month, 1);
        int first_offset = (int)first.DayOfWeek;
        int days = DateTime.DaysInMonth(today.AddMonths(offset).Year, today.AddMonths(offset).Month);

        for (int i = 0; i < 42; i++)
        {
            var date = first.AddDays(i - first_offset);

            Daybox.Items.Add(new DayCell
            {
                Text    = date.Day.ToString(),
                InMonth = date.Month == today.Month && date.Year == today.Year,
                IsToday = date == today
            });
        }
    }
}