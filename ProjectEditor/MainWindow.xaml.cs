// ══════════════════════════════════════════════════════════════════════════════
//  MainWindow.xaml.cs —— 主窗口的逻辑
//
//  这份文件里有两块"值得慢慢读"的地方：
//    ① JSON 相关：Config_file 类 / SaveSettings / LoadSettings / AskAsync 里的请求体组装
//    ② 网络相关：AskAsync 里的「建请求 → 加头 → 装 Body → 发送 → 解析」五步
//  其余是打开/保存文件和聊天界面的胶水代码。
//
//  ⚠️ 记住一条：这里有两份完全不同的 JSON，别混了
//     · config.json      → 你自己的配置文件，键名 = C# 属性名（PascalCase）
//     · 请求体 JSON       → DeepSeek 的接口，键名必须精确匹配（全小写 snake_case）
// ══════════════════════════════════════════════════════════════════════════════

using System.Text;
using System.Windows;                   // Window / MessageBox / RoutedEventArgs
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
//using System.Windows.Shapes;
using System.IO;                        // File / Path / Directory
using Microsoft.Win32;                  // OpenFileDialog / SaveFileDialog（WPF 自带的文件对话框）
using System.Text.Json;                 // JsonSerializer / JsonSerializerOptions / JsonDocument / JsonException
using System.Net.Http;                  // HttpClient / HttpRequestMessage / HttpMethod / StringContent

namespace ProjectEditor;                // 文件作用域命名空间：整个文件都属于它，不用写大括号包起来

/// <summary>
/// 主窗口。XAML 里 x:Class="ProjectEditor.MainWindow" 指向这个类。
/// </summary>
public partial class MainWindow : Window   // partial：这个类被拆成两半，另一半由 XAML 编译时生成（含 InitializeComponent）
{
    public MainWindow()                     // 构造函数：new MainWindow() 时最先执行
    {
        InitializeComponent();              // 编译器生成的方法：加载 XAML、创建控件、把 x:Name 的元素赋值成同名字段
                                            // 必须在访问 EditorBox / InputBox 之前调用，否则字段还是 null

        var config = LoadSettings();        // 读 config.json（文件不存在 / 内容坏了都会返回 null）
        if (config != null)                 // 只有真的读到了才用，避免空引用
        {
            api_key = config.Config_api_key;   // 把 key 装进内存字段，发送请求时用
        }
    }

    private string file_path = string.Empty;
    private string api_key = string.Empty;

    private static readonly HttpClient http = new();
    //  ★ 网络核心对象，三条修饰各有原因：
    //    static  ：全程序共用一个。每次 new 都会占一个 socket，反复 new 会耗尽端口
    //    readonly：赋值后不能再指向别的 HttpClient（防止被意外换掉）
    //    new()   ：C# 9 的 target-typed new，等价于 new HttpClient()

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };
    //  JSON 序列化的选项：
    //    WriteIndented = true → 生成的 JSON 带缩进和换行（人能看懂）；false 会挤成一整行
    //    做成 static    → JsonSerializer 会针对同一个 Options 实例缓存元数据，复用才快

    /// <summary>
    /// config.json 的结构。**属性名就是 JSON 里的键名**。
    /// </summary>
    private sealed class Config_file        // 嵌套类：只有 MainWindow 内部用；sealed = 禁止被继承
    {
        public string Config_api_key   { get; set; } = string.Empty;                 // API Key
        public string Base_url         { get; set; } = "https://api.deepseek.com";   // 服务地址
        public string Model            { get; set; } = "deepseek-flash";             // 必须填 id，不能填显示名 DeepSeek-V4.1-Flash
        public bool   Thinking_enabled { get; set; } = true;                         // 思考模式开关
        public string Reasoning_effort { get; set; } = "high";                       // 思考强度：low / high / max
        //  { get; set; } 两个都不能少：
        //    少了 set → JsonSerializer 反序列化时设不进去（结果全是默认值）
        //    写成字段（无大括号）→ JsonSerializer 默认**不序列化字段**，文件会变成 {}
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  ★★★ AskAsync —— 整份文件最核心的方法：问 AI 一句话，返回它的回答 ★★★
    //  async Task<string> 的含义："异步方法，将来会产出一个 string"
    //    async → 允许方法内部写 await
    //    Task  → 不能直接返回 string，因为结果还没算出来，只能给一张"取货单"
    // ─────────────────────────────────────────────────────────────────────────
    private static async Task<string> AskAsync(string question)
    {
        var cfg = LoadSettings() ?? new Config_file();
        //  ?? 是"空合并运算符"：左边不是 null 就用左边，是 null 就用右边
        //  翻译：读配置文件；读不到就用一套默认值。这样下一行的 cfg.Model 一定不会空引用

        // ══════════ ① 组装请求体 —— 这一步决定"发出去的 JSON 长什么样" ══════════
        var payload = new Dictionary<string, object?>
        {
            ["model"]    = cfg.Model,
            ["stream"]   = false,
            ["thinking"] = new { type = cfg.Thinking_enabled ? "enabled" : "disabled" },
            //               ↑ 匿名对象：不用定义类，现场造一个 → JSON 里是 {"type":"enabled"}
            //               ↑ 三元运算符 a ? b : c —— 开关为 true 用 b，否则用 c
            ["messages"] = new[] { new { role = "user", content = question } }
            //               ↑ new[]       = 数组（API 要求 messages 是数组，哪怕只有一条）
            //               ↑ new { ... } = 匿名对象 → {"role":"user","content":"你说的话"}
        };
        //  ⚠️ 这里的键名会**原样**变成 JSON 的键。必须精确匹配 API 的参数名（全小写 snake_case）。
        //     写成 "Reasoning_effort"（大写 R）不会报错，但会被服务端静默忽略 —— 最难查的一类 bug。

        if (cfg.Thinking_enabled)                                   // 只有开启思考时才发强度
            payload["reasoning_effort"] = cfg.Reasoning_effort;     // 值：low / high / max
        //  为什么放在 if 里：关掉思考时还发 effort，有可能被当成"要思考"的信号

        var json = JsonSerializer.Serialize(payload);               // 字典/对象 → JSON 字符串（到这一步才真的变成文本）

        // ══════════ ② 发 HTTP 请求 ══════════
        using var req = new HttpRequestMessage(
            HttpMethod.Post, cfg.Base_url + "/chat/completions");
        //  ↑ using var：离开方法时自动调用 Dispose()（释放内部的流等资源）。
        //               等价于外面包一层 try/finally { req.Dispose(); }
        //  ↑ POST 到 {BaseUrl}/chat/completions

        req.Headers.Add("Authorization", "Bearer " + cfg.Config_api_key);
        //  ↑ 认证头，服务端靠它认人。格式固定是 "Bearer 空格 key"，那个空格少一个就 401

        req.Content = new StringContent(json, Encoding.UTF8, "application/json");
        //  ↑ 把 JSON 装进请求体。三个参数：
        //      json                —— 装什么
        //      Encoding.UTF8       —— 用什么编码（中文必须 UTF-8，否则乱码/400）
        //      "application/json"  —— 媒体类型，告诉服务端"我寄的是 JSON"

        using var resp = await http.SendAsync(req);
        //  ↑ 真正发出去。await 的意思是"在这里暂停，等结果回来再从这一行继续"——
        //    但它**不会冻结界面**（暂停的是这个方法，不是 UI 线程）

        resp.EnsureSuccessStatusCode();
        //  ↑ 状态码不是 2xx 就抛异常（401 没权限 / 402 没余额 / 429 太频繁 / 5xx 服务端错）
        //    不写这一行，后面解析的是"错误响应体"，会得到一个莫名其妙的异常，掩盖真实原因

        // ══════════ ③ 解析响应 ══════════
        var text = await resp.Content.ReadAsStringAsync();      // 把响应正文读成字符串（此时还是一段 JSON 文本）
        using var doc = JsonDocument.Parse(text);               // JSON 文本 → 可查询的结构（它也实现了 IDisposable，所以要 using）

        return doc.RootElement                                  // 根节点（整个 {}）
                .GetProperty("choices")[0]                      // {"choices":[...]} → 取数组的第 0 个元素
                .GetProperty("message")                         // → {"message":{...}}
                .GetProperty("content")                         // → {"content":"AI 的回答"}
                .GetString() ?? "";                             // 取值转成 string；万一是 null 就返回空串（避免把 null 抛给调用方）
        // GetProperty 找不到键会抛 KeyNotFoundException；[0] 越界会抛 IndexOutOfRange
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  「打开文件」按钮
    // ─────────────────────────────────────────────────────────────────────────
    private void OnOpenClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "打开文件",
            Filter = "代码/文本文件|*.c;*.cpp;*.cs;*.java;*.py;*.lua;*.json;*.txt",
            //  ↑ Filter 格式：显示名|通配符|显示名|通配符，竖线分隔，同一组里多个通配符用分号
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                EditorBox.Text = File.ReadAllText(dialog.FileName);      // 整个文件读成字符串 → 塞进编辑区
                FileNameText.Text = Path.GetFileName(dialog.FileName);   // 只取文件名（去掉目录）显示在顶栏
                FilePathText.Text = dialog.FileName;                     // 完整路径显示在右侧
                file_path = dialog.FileName;                             // 记住它，点"保存"时才不用再弹框
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打不开这个文件：{ex.Message}",            // $"..." 字符串插值：{} 里放表达式
                                "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                //              ↑ 标题  ↑ 按钮组合（枚举）   ↑ 图标（枚举）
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
                    File.WriteAllText(dialog.FileName, EditorBox.Text);       // 写文件（不存在则创建，存在则整个覆盖）
                    FileNameText.Text = Path.GetFileName(dialog.FileName);    // 更新顶栏文件名
                    FilePathText.Text = dialog.FileName;                      // 更新顶栏路径
                    file_path = dialog.FileName;                              // 记住路径，下次直接写回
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
        //  ↑ AppContext.BaseDirectory = exe 所在目录（dotnet run / F5 / 双击 exe 三种方式都正确）
        //                              不要用 Environment.CurrentDirectory（dotnet run 时它是"项目目录"）
        //  ↑ Path.Combine 安全拼接：自动补分隔符、处理多余的斜杠

        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "config.json");
    }

    private static void SaveSettings(Config_file s)
    {
        File.WriteAllText(GetSettingsPath(),
                          JsonSerializer.Serialize(s, JsonOpts));
    }

    private static Config_file? LoadSettings()
    //                    ↑ 问号：返回值"可能是 null"，逼调用方检查
    {
        var path = GetSettingsPath();
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<Config_file>(File.ReadAllText(path));
            //  ↑ 泛型 <Config_file> 告诉它"要还原成什么类型"
            //  ↑ 文件内容不是合法 JSON 时抛 JsonException
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async void OnSendClick(object sender, RoutedEventArgs e)
    //       ↑ async void：事件处理器的**唯一合法**用法。
    //         普通方法必须用 async Task，否则异常会被静默吞掉。
    {
        var input = InputBox.Text.Trim();               // 取输入并去掉首尾空白（用户可能手滑打了空格）
        if (string.IsNullOrEmpty(api_key) || input == "/API Key")
        //  ↑ 没配 key，或用户手动输入了命令 "/API Key"
        {
            var api_window = new SubWindow();           // 创建设置窗口对象
            api_window.Owner = this;                    // ★ 指定所有者：让它居中于主窗口，并"压住"主窗口
                                                        //   ⚠️ 必须在 ShowDialog 之前设置
            if (api_window.ShowDialog() == true)        // 模态显示，阻塞到用户关窗；true = 点了 Save
            {
                api_key = api_window.output_api_key;    // 从子窗口的公开属性里取回用户填的 key
                var cfg = LoadSettings() ?? new Config_file();   // 读现有配置（读不到就用默认值）
                cfg.Config_api_key = api_key;                    // 只改 key 这一个字段
                SaveSettings(cfg);                               // 写回文件
                //  ↑ 这里必须"先读、再改、再写"。如果直接 new 一个 Config_file 存进去，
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
            ChatContentText.Text += $"你：{input}{Environment.NewLine}";   // 把自己的话追加到聊天区
            InputBox.Clear();                                              // 清空输入框
            ChatScrollViewer.ScrollToEnd();                                // 滚到最底部

            try
            {
                var answer = await AskAsync(input);              // ★ 关键的一行：真正调 AI
                ChatContentText.Text += $"Deepseek:{answer}{Environment.NewLine}{Environment.NewLine}";
            }
            catch (Exception ex)                                 // 网络错误 / 401 / 429 / 超时都会落到这里
            {
                ChatContentText.Text += $"(请求失败：{ex.Message}){Environment.NewLine}";
                //  ↑ ex.Message 是异常自带的说明文字（比如 "Response status code does not indicate success: 401"）
            }
            finally
            {
                SendButton.IsEnabled = true;
                ChatScrollViewer.ScrollToEnd();
            }
        }
        //MessageBox.Show("按钮接通了(OnSendClick)!");
    }

}
