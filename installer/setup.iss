[Setup]
AppId=BijiuPet-63B97F11-41B7-49FF-893B-156D9A90E705
AppName=鼻啾桌宠
AppVersion=1.0.0
AppVerName=鼻啾桌宠
VersionInfoVersion=1.0.0.0
VersionInfoDescription=鼻啾桌宠安装程序
DefaultDirName={localappdata}\Programs\BijiuPet
PrivilegesRequired=lowest
MinVersion=10.0
DisableProgramGroupPage=yes
DisableDirPage=yes
DisableWelcomePage=no
DisableReadyPage=yes
UninstallDisplayIcon={app}\鼻啾桌宠.exe
UninstallDisplayName=鼻啾桌宠
SetupIconFile=..\src\Bijiu.ico
WizardStyle=modern
WizardImageFile=welcome.bmp
WizardSmallImageFile=badge.bmp
OutputDir=..\dist
OutputBaseFilename=鼻啾桌宠-安装版
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
UsePreviousTasks=no

[Languages]
Name: "zh"; MessagesFile: "{#ChineseFile}"

[Messages]
WelcomeLabel1=和鼻啾见个面吧
WelcomeLabel2=鼻啾是一只住在桌面上的粉色小象。%n%n点点它，会有小回应。按住它，可以拖到你喜欢的位置。右键就能把它藏起来，或彻底退出。%n%n仅为当前用户安装，不会开机自启。
FinishedHeadingLabel=鼻啾准备好啦
FinishedLabel=右键点击小象或托盘里的小象图标，选择“退出鼻啾”就能关闭。下次想见它，从开始菜单打开“鼻啾桌宠”就好。

[Tasks]
Name: "desktopicon"; Description: "在桌面创建鼻啾的快捷方式"; GroupDescription: "快捷方式"

[Files]
Source: "..\dist\鼻啾桌宠.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\鼻啾桌宠"; Filename: "{app}\鼻啾桌宠.exe"
Name: "{userdesktop}\鼻啾桌宠"; Filename: "{app}\鼻啾桌宠.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\鼻啾桌宠.exe"; Description: "现在让鼻啾出来陪你"; Flags: postinstall nowait skipifsilent
