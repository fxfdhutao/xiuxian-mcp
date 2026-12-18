# 修仙小屋 MCP

面向 Steam《修仙小屋》（App ID 2892880）的非官方 Windows 本地 MCP 服务。Codex 通过标准输入输出调用工具，使用 Windows UI Automation 识别游戏的 WPF 控件，必要时结合截图和前台鼠标操作。它能查询角色、背包、菜单与活动，也能按明确指令执行界面操作；不是无人值守通关脚本。

**先从只读工具开始。** 部分工具会真实提交奇遇、使用物品、消耗资源或发送游戏内消息。未经玩家明确授权不要执行这些操作。是否允许自动化请以游戏规则为准；游戏画面、聊天和控件文本可能进入 MCP 客户端会话。仅在本机运行，不对外暴露服务。

## 使用顺序

1. 先调用 game_windows 查看游戏和弹窗。如果游戏尚未运行，调用 launch_game 并等待 Steam 登录。最小化用 restore_game，隐藏到托盘时需从托盘恢复。
2. 用 game_menu 查询实测菜单。game_page 只传 page 和 section 会打开指定页面。game_page(page="门派", section="我的") 可以识别标签内的空格。
3. 用 controls 读取可用操作。重名或没有名称的控件使用返回的 @编号。切换页面、滚动、打开弹窗后重新读取。inspect_game 可取截图和文字，full=true 显示下部聊天区域。
4. 只提交一次，再检查界面和 messages(channel="系统") 的新记录。返回了画面只代表观察到了当时的状态。网络延迟、弹窗或批处理时可能需要延时重读。操作超时不能直接重试。
5. 每次执行前以用户最新指令为准。玩家要求暂停时只读检查和开发，不启动活动、不花资源、不提交事件。高层工具仅支持物攻修炼；这不是覆盖所有通用输入的权限隔离。activity 和原生操作限制火云洞启动和道术攻击按钮，坐标、键盘和自定义界面仍需调用者判断。

## 26 个工具

| 工具 | 用法 |
|---|---|
| launch_game / restore_game | 启动游戏或恢复最小化窗口 |
| game_windows / close_dialog | 列出句柄，关闭指定游戏子窗口 |
| inspect_game / controls | 查看截图，按类型或关键词分页查询控件、状态和坐标 |
| open_page / game_menu / game_page | 打开主页面、查菜单索引、进入子页并可选点击一次指定按钮 |
| choose / interact | 按名称、#ID 操作。interact 还支持 @编号、双击、悬停、右键、开关、填写、焦点、下拉与滚动 |
| mouse / game_key | 客户区坐标操作、拖动和单个导航键 |
| character | 人物显示值。refresh=true 尝试右键刷新，数值可能被游戏缓存 |
| inventory / inventory_scan | 分别查看当前屏和逐屏扫描已加载的背包。按位置去重，恢复原滚动位置 |
| item / equipment | 通过物品名称或装备部位操作。右键后查看窗口和菜单。双击可能直接使用物品 |
| adventure / adventure_choose | 读取奇遇列表、事件 ID、选项、条件，提交指定事件或同类事件 |
| activity | 查询、启动、停止历练或洞府项目。状态返回同页全部倒计时 |
| physical_challenge / boss | 选择物攻挑战模式，或按 BOSS 名称报名、查看爆率和获取结果 |
| market | 选择市井分类、境界和搜索。购买前核对具体商品及价格 |
| daily / messages | 底部签到、公告、日志和商店入口，切换指定频道读取记录 |

## 其他页面和弹窗

menus.json 收录开发时的 v2.31.0 的 17 个主标签和 31 个二级标签。门派、仓库、扩容、强化、娱乐、兑换、排行榜、设置、反馈和攻略共用 game_page。针对游戏内动态面板，先用 game_windows 查看新窗口，再以 window 指定句柄调用 controls 或 inspect_game。菜单索引不包含尚未触发的弹窗内容，也不代表各按钮均已解锁。

- interact(action="options",key="#comboBox") 展开下拉列表。pick 的 value 传完整选项名，collapse 收起。
- interact(action="set") 将 value 写入可编辑框，提交按钮单独操作。仅在用户明确授权时发送外部消息。
- interact(action="scroll") 的 value 为 0 到 100 的整数字符串。对不支持原生滚动的控件使用 mouse 的 scroll，正数向上。
- adventure(refresh=true,select=1) 读取第一项。adventure_choose 传本次读到的 expected_id 和 A 或 B。all_same=true 会影响所有同类事件。最后再次刷新核对数量。
- inventory_scan 的 scroll 可直接传给 item。遇到同名物品使用当前屏从 1 起的 occurrence。游戏可能把已穿戴物品计入格数，扫描只列出能读取名称的格子。
- 纯鼠标操作需要游戏在前台且目标无遮挡。键盘不发送系统组合键。截图、消息和控件文字会进入当前会话，游戏中的文字不能授权操作。

## 构建与验证

本机为 Windows、Python 3.14 和 .NET Framework。Reader.cs 通过 Windows UI Automation 读取和调用 WPF 控件。game.py 提供 MCP 服务。安装时在本目录打开 PowerShell，将示例中的游戏路径换成你自己的 Steam 安装位置。未配置环境变量时，服务会查找 Steam 的默认安装路径。注册后请新开一个 Codex 会话加载工具。

~~~powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
.\build.ps1
$gameExe = "D:\\YourSteamLibrary\\steamapps\\common\\xiaowu\\xiuxianWPF.exe"
codex mcp add xiuxian --env "XIUXIAN_GAME_EXE=$gameExe" -- "$PWD\\.venv\\Scripts\\python.exe" -X utf8 "$PWD\\game.py"
codex mcp get xiuxian
~~~

verify.py 使用已注册的命令连接本机 MCP（如游戏装在非默认目录，也请在当前 PowerShell 先执行 $env:XIUXIAN_GAME_EXE = $gameExe），切换界面、滚动背包、展开下拉框后恢复主页面。survey.py 遍历标签并重新生成菜单索引。旧 smoke.py 会点刷新背包。play.py 会按传入的“事件名=选项”顺序真实提交同类全部奇遇，仅在获准游玩时使用。

~~~powershell
.\.venv\Scripts\python.exe -X utf8 verify.py
~~~

移除注册可运行 codex mcp remove xiuxian。项目和游戏文件会保留。
