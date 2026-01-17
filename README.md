# QuestTextToSql

批量解析 Lua 格式的任务数据文件，生成 SQL UPDATE 语句的工具程序。

## 功能特性

- 支持批量拖入多个 txt 文件进行数据处理
- 自动解析 Lua 格式的任务数据
- 根据不同的消息类型生成对应的 SQL UPDATE 语句
- 自动去重，避免生成重复的 SQL 语句
- 支持 SQL 字符串特殊字符转义

## 支持的数据格式

程序处理 Lua 格式的任务数据，例如：

```lua
MyQuestData = { 
	{ 
		["questID"] = 28573, 
		["msgType"] = "reward", 
		["rewardText"] = "你愿意帮忙就太好了，不过我们现在的形势非常吃紧，必须尽力而为。", 
	}, 
	{ 
		["questID"] = 26093, 
		["msgType"] = "progress", 
		["progressText"] = "事关激流堡存亡大计，$N。不要浪费时间。", 
	}, 
}
```

## 字段说明

| 字段 | 类型 | 说明 |
|------|------|------|
| questID | number | 任务 ID |
| msgType | string | 消息类型，支持 `reward` 或 `progress` |
| rewardText | string | 奖励文本（当 msgType 为 reward 时使用） |
| progressText | string | 进度文本（当 msgType 为 progress 时使用） |

## SQL 输出格式

### quest_offer_reward_locale 表

当 `msgType = "reward"` 时，生成：

```sql
UPDATE `quest_offer_reward_locale` SET `OfferRewardText` = '文本内容' WHERE `ID` = {questID} AND `Locale` = 'zhCN';
```

### quest_request_items_locale 表

当 `msgType = "progress"` 时，生成：

```sql
UPDATE `quest_request_items_locale` SET `CompletionText` = '文本内容' WHERE `ID` = {questID} AND `Locale` = 'zhCN';
```

## 编译项目

### 使用命令行编译

```bash
dotnet build
```

### 使用 Visual Studio 编译

1. 双击 `QuestTextToSql.sln` 打开项目
2. 按 `F6` 或点击"生成 → 生成解决方案"

## 运行程序

### 方式一：拖放文件（推荐）

1. 编译项目后，找到生成的 `.exe` 文件
   - 路径：`bin\Debug\net8.0\QuestTextToSql.exe`
2. 将需要处理的一个或多个 txt 文件拖放到 `.exe` 文件上
3. 程序会自动处理并生成 SQL 文件

### 方式二：命令行运行

```bash
# 运行单个文件
dotnet run ABC.txt

# 运行多个文件
dotnet run ABC.txt DEF.txt GHI.txt
```

## 输出结果

程序会在运行目录生成一个带时间戳的 SQL 文件，文件名格式：`update_sql_YYYYMMDD_HHMMSS.sql`

输出文件包含两个部分：

```sql
-- SQL UPDATE 语句生成时间: 2026-01-17 21:25:09
-- quest_offer_reward_locale 表更新语句

UPDATE `quest_offer_reward_locale` SET `OfferRewardText` = '你愿意帮忙就太好了，不过我们现在的形势非常吃紧，必须尽力而为。' WHERE `ID` = 28573 AND `Locale` = 'zhCN';

-- quest_request_items_locale 表更新语句

UPDATE `quest_request_items_locale` SET `CompletionText` = '事关激流堡存亡大计，$N。不要浪费时间。' WHERE `ID` = 26093 AND `Locale` = 'zhCN';
```

## 去重机制

程序使用 HashSet 自动去重，即使多个 txt 文件中包含相同的 questID 和文本内容，最终也只会生成一条 SQL UPDATE 语句。

## 项目结构

```
QuestTextToSql/
├── QuestTextToSql.sln      # Visual Studio 解决方案文件
├── QuestTextToSql.csproj   # 项目配置文件
├── Program.cs              # 主程序代码
├── README.md               # 项目说明文档
└── ABC.txt                 # 示例数据文件
```

## 系统要求

- .NET 8.0 或更高版本
- Windows 操作系统
- Visual Studio 2022（可选）

## 开发说明

### 使用 Visual Studio 开发

1. 打开 `QuestTextToSql.sln`
2. 在 Visual Studio 中编辑代码
3. 按 `F5` 开始调试或 `Ctrl+F5` 直接运行

### 使用命令行开发

```bash
# 还原依赖
dotnet restore

# 编译项目
dotnet build

# 运行项目
dotnet run [文件1.txt] [文件2.txt] ...
```

## 许可证

本项目仅供学习和个人使用。
