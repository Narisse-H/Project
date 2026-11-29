using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
//using System.Windows.Shapes;
using System.IO;
using Microsoft.Win32;
using System.Text.Json;
using System.Net.Http;

namespace ProjectEditor;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var config = LoadSettings();
        if (config != null)
        {
            api_key = config.Config_api_key;
        }
    }

    //Script Part
    private string file_path = string.Empty;
    private string api_key = string.Empty;
    private static readonly HttpClient http = new();
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };
    private sealed class Config_file
    {
        public string Config_api_key { get; set; } = string.Empty;
        public string Base_url { get; set; } = "https://api.deepseek.com";
        public string Model { get; set; } = "deepseek-flash";
        public bool   Thinking_enabled { get; set; } = true;
        public string Reasoning_effort { get; set; } = "high";
    }
    private static async Task<string> AskAsync(string question)
    {
        var cfg = LoadSettings() ?? new Config_file();

        var payload = new Dictionary<string, object?>
        {
            ["model"]    = cfg.Model,
            ["stream"]   = false,
            ["thinking"] = new { type = cfg.Thinking_enabled ? "enabled" : "disabled" },
            ["messages"] = new[] { new { role = "user", content = question } }
        };

        if (cfg.Thinking_enabled)
            payload["reasoning_effort"] = cfg.Reasoning_effort;
        var json = JsonSerializer.Serialize(payload);

        using var req = new HttpRequestMessage(
            HttpMethod.Post, cfg.Base_url + "/chat/completions");
        req.Headers.Add("Authorization", "Bearer " + cfg.Config_api_key);
        req.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        using var resp = await http.SendAsync(req);
        resp.EnsureSuccessStatusCode();

        var text = await resp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(text);
        return doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString() ?? "";
    }

    private void OnOpenClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "打开文件",
            Filter = "代码/文本文件|*.c;*.cpp;*.cs;*.java;*.py;*.lua;*.json;*.txt",
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                EditorBox.Text = File.ReadAllText(dialog.FileName);         //EditorBox: from .xaml
                FileNameText.Text = Path.GetFileName(dialog.FileName);      //FileNameText: from .xaml
                FilePathText.Text = dialog.FileName;                        //FilePathText: from .xaml
                file_path = dialog.FileName;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打不开这个文件：{ex.Message}",
                                "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        //MessageBox.Show("按钮接通了(OnOpenClick)!");
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        if (file_path == string.Empty)
        {
            var dialog = new SaveFileDialog
            {
                Title = "保存文件",
                Filter = "代码/文本文件|*.c;*.cpp;*.cs;*.java;*.py;*.lua;*.json;*.txt",
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    File.WriteAllText(dialog.FileName, EditorBox.Text);
                    FileNameText.Text = Path.GetFileName(dialog.FileName);
                    FilePathText.Text = dialog.FileName;
                    file_path = dialog.FileName;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"无法保存文件：{ex.Message}",
                                    "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        else
        {
            try
            {
                File.WriteAllText(file_path, EditorBox.Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"无法保存文件：{ex.Message}",
                                "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        //MessageBox.Show("按钮接通了(OnSaveClick)!");
    }

    private static string GetSettingsPath()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "config");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "config.json");
    }

    private static void SaveSettings(Config_file s)
    {
        File.WriteAllText(GetSettingsPath(), JsonSerializer.Serialize(s, JsonOpts));
    }

    private static Config_file? LoadSettings()
    {
        var path = GetSettingsPath();
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<Config_file>(File.ReadAllText(path));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async void OnSendClick(object sender, RoutedEventArgs e)
    {
        var input = InputBox.Text.Trim();
        if (string.IsNullOrEmpty(api_key) || input == "/API Key")
        {
            var api_window = new SubWindow();
            api_window.Owner = this;
            if (api_window.ShowDialog() == true)
            {
                api_key = api_window.output_api_key;
                var cfg = LoadSettings() ?? new Config_file();
                cfg.Config_api_key = api_key;
                SaveSettings(cfg);
            }
            InputBox.Clear();
        }
        else if (input == "/Check API Key")
        {
            if (string.IsNullOrEmpty(api_key))
            {
                ChatContentText.Text += $"(API Key 未设置){Environment.NewLine}";
            }
            else
            {
                ChatContentText.Text += $"(当前 API Key:{api_key}){Environment.NewLine}";
            }
            InputBox.Clear();
        }
        else if (input.Length != 0)
        {
            ChatContentText.Text += $"你：{input}{Environment.NewLine}";
            InputBox.Clear();
            ChatScrollViewer.ScrollToEnd();

            try
            {
                var answer = await AskAsync(input);              // ← 关键的一行
                ChatContentText.Text += $"Deepseek:{answer}{Environment.NewLine}{Environment.NewLine}";
            }
            catch (Exception ex)
            {
                ChatContentText.Text += $"(请求失败：{ex.Message}){Environment.NewLine}";
            }
            finally
            {
                SendButton.IsEnabled = true;                     // 不管成功失败都恢复按钮
                ChatScrollViewer.ScrollToEnd();                  // 滚到底部
            }
        }
        //MessageBox.Show("按钮接通了(OnSendClick)!");
    }

}