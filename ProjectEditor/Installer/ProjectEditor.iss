; ═══════════════════════════════════════════════════════════════════════════
;  ProjectEditor 安装包脚本（Inno Setup 6）
;
;  用法：
;    1. 先在项目根目录生成发布产物：
;         dotnet publish -c Release -r win-x64 --self-contained true
;    2. 用 Inno Setup 的 IDE 打开本文件按 Ctrl+F9
;       或命令行：ISCC.exe Installer\ProjectEditor.iss
;    3. 产物在 Installer\Output\ProjectEditor-Setup-<版本>.exe
; ═══════════════════════════════════════════════════════════════════════════

; ── 版本号等信息集中在这里，改版本只改这几行 ──
#define MyAppName      "ProjectEditor"
#define MyAppVersion   "0.1.0"
#define MyAppPublisher "Narisse-H"
#define MyAppExeName   "ProjectEditor.exe"

[Setup]
; AppId 是这个软件的唯一标识（升级时靠它识别"这是同一个软件"）
; ⚠️ 定下来之后不要再改，否则新版本会被当成"另一个软件"另装一份
AppId={{6E3B9D51-8A2C-4F47-9A3E-15C7B0D4E8A1}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}

; 装到当前用户目录 → 可写、不需要管理员、不弹 UAC
; （这很重要：程序会往 exe 旁边的 config 目录写配置文件）
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
PrivilegesRequired=lowest

; 输出位置
OutputDir=Output
OutputBaseFilename=ProjectEditor-Setup-{#MyAppVersion}

; 压缩：LZMA2 最高级别，130MB 大约能压到 50MB
Compression=lzma2/max
SolidCompression=yes

; 界面
WizardStyle=modern
DisableProgramGroupPage=yes

; 卸载列表里显示的图标
UninstallDisplayIcon={app}\{#MyAppExeName}

; 只允许 64 位系统
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
; 自带语言包里没有简体中文，所以用英文向导（功能完全一致）
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
; 让用户自己勾选要不要桌面快捷方式
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Additional shortcuts:"

[Files]
; 把发布产物的整个目录打进去
;   ..\ 是相对本 .iss 文件所在目录（Installer\）往上一级
Source: "..\bin\Release\net10.0-windows\win-x64\publish\*"; \
    DestDir: "{app}"; \
    Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
; 开始菜单快捷方式
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"
; 桌面快捷方式（只有勾选了上面的任务才创建）
Name: "{userdesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
; 安装完成后可以直接启动程序
Filename: "{app}\{#MyAppExeName}"; \
    Description: "Launch {#MyAppName}"; \
    Flags: nowait postinstall skipifsilent

; ── 关于用户配置（config\config.json） ──
; 这里刻意【不写】[UninstallDelete]：
; 安装器只会删除它自己装进去的文件，
; 而 config\config.json 是程序运行后才生成的 → 卸载时会被保留。
; 如果你希望卸载时连配置一起删掉，取消下面两行的注释：
; [UninstallDelete]
; Type: filesandordirs; Name: "{app}\config"
