# QuestTextToSql

批量解析 Lua 格式的任务数据文件，生成 SQL UPDATE 和 REPLACE INTO 语句的工具程序。

## 功能特性

- 支持批量拖入多个 txt 文件进行数据处理
- 自动解析 Lua 格式的任务数据
- 根据不同的消息类型生成对应的 SQL UPDATE 和 REPLACE INTO 语句
- 支持配置文件控制输出类型（UPDATE 或 REPLACE INTO）
- 自动去重，避免生成重复的 SQL 语句
- 支持 SQL 字符串特殊字符转义
- REPLACE INTO 语句只输出有数据的字段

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
| Emote1, Emote2, Emote3 | number | 表情动作 ID（可选，用于 REPLACE INTO 语句） |
| EmoteDelay1, EmoteDelay2, EmoteDelay3 | number | 表情延迟时间（可选，单位：毫秒，用于 REPLACE INTO 语句） |
| RewardText | string | 奖励文本（可选，用于 quest_offer_reward 表的 REPLACE INTO 语句） |
| CompletionText | string | 完成文本（可选，用于 quest_request_items 表的 REPLACE INTO 语句） |

## SQL 输出格式

### quest_offer_reward_locale 表

当 `msgType = "reward"` 时，生成：

UPDATE 语句：
```sql
UPDATE `quest_offer_reward_locale` SET `OfferRewardText` = '文本内容' WHERE `ID` = {questID} AND `Locale` = 'zhCN';
```

REPLACE INTO 语句：
```sql
REPLACE INTO `quest_offer_reward_locale` (`ID`, `Locale`, `OfferRewardText`, `VerifiedBuild`) VALUES ({questID}, 'zhCN', '文本内容', 26365);
```

### quest_request_items_locale 表

当 `msgType = "progress"` 时，生成：

UPDATE 语句：
```sql
UPDATE `quest_request_items_locale` SET `CompletionText` = '文本内容' WHERE `ID` = {questID} AND `Locale` = 'zhCN';
```

REPLACE INTO 语句：
```sql
REPLACE INTO `quest_request_items_locale` (`ID`, `Locale`, `CompletionText`, `VerifiedBuild`) VALUES ({questID}, 'zhCN', '文本内容', 26365);
```

### quest_offer_reward 表

当 `msgType = "reward"` 且有 `Emote1`、`Emote2`、`Emote3`、`EmoteDelay1`、`EmoteDelay2`、`EmoteDelay3`、`RewardText` 字段时，生成对应的 REPLACE INTO 语句：

```sql
REPLACE INTO `quest_offer_reward` (`ID`, `Emote1`, `EmoteDelay1`, `RewardText`) VALUES ({questID}, 1, 1000, '文本内容');
```

只包含有数据的字段，没有数据的字段不会出现在 SQL 语句中。

### quest_request_items 表

当 `msgType = "progress"` 且有 `Emote1`、`Emote2`、`Emote3`、`EmoteDelay1`、`EmoteDelay2`、`EmoteDelay3`、`CompletionText` 字段时，生成对应的 REPLACE INTO 语句：

```sql
REPLACE INTO `quest_request_items` (`ID`, `Emote1`, `EmoteDelay1`, `CompletionText`) VALUES ({questID}, 1, 1000, '文本内容');
```

只包含有数据的字段，没有数据的字段不会出现在 SQL 语句中。

## 配置文件

程序支持通过 `config.json` 配置文件控制 SQL 输出类型。

### 配置文件位置

配置文件应位于程序运行目录下（与 `.exe` 文件同目录）。

### 配置项说明

```json
{
  "OutputOptions": {
    "GenerateUpdateSql": true,
    "GenerateReplaceIntoSql": false
  }
}
```

| 配置项 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| GenerateUpdateSql | boolean | true | 是否生成 UPDATE 语句 |
| GenerateReplaceIntoSql | boolean | true | 是否生成 REPLACE INTO 语句 |

### 配置示例

#### 只生成 UPDATE 语句

```json
{
  "OutputOptions": {
    "GenerateUpdateSql": true,
    "GenerateReplaceIntoSql": false
  }
}
```

#### 只生成 REPLACE INTO 语句

```json
{
  "OutputOptions": {
    "GenerateUpdateSql": false,
    "GenerateReplaceIntoSql": true
  }
}
```

#### 同时生成两种语句

```json
{
  "OutputOptions": {
    "GenerateUpdateSql": true,
    "GenerateReplaceIntoSql": true
  }
}
```

### 配置文件处理规则

- 如果配置文件不存在，程序会使用默认配置（同时生成 UPDATE 和 REPLACE INTO 语句）
- 如果配置文件格式错误，程序会输出警告并使用默认配置
- 配置文件加载成功时，会在控制台输出配置路径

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

输出文件包含根据配置生成的内容：

### 同时生成 UPDATE 和 REPLACE INTO 语句（默认）

```sql
-- SQL UPDATE 语句生成时间: 2026-01-17 21:25:09
-- quest_offer_reward_locale 表更新语句

UPDATE `quest_offer_reward_locale` SET `OfferRewardText` = '你愿意帮忙就太好了，不过我们现在的形势非常吃紧，必须尽力而为。' WHERE `ID` = 28573 AND `Locale` = 'zhCN';

-- quest_request_items_locale 表更新语句

UPDATE `quest_request_items_locale` SET `CompletionText` = '事关激流堡存亡大计，$N。不要浪费时间。' WHERE `ID` = 26093 AND `Locale` = 'zhCN';

-- quest_offer_reward 表插入语句

REPLACE INTO `quest_offer_reward` (`ID`, `Emote1`, `EmoteDelay1`, `RewardText`) VALUES (28573, 1, 1000, '你愿意帮忙就太好了，不过我们现在的形势非常吃紧，必须尽力而为。');

-- quest_request_items 表插入语句

REPLACE INTO `quest_request_items` (`ID`, `Emote1`, `EmoteDelay1`, `CompletionText`) VALUES (26093, 1, 1000, '事关激流堡存亡大计，$N。不要浪费时间。');

-- quest_offer_reward_locale 表插入语句

REPLACE INTO `quest_offer_reward_locale` (`ID`, `Locale`, `OfferRewardText`, `VerifiedBuild`) VALUES (28573, 'zhCN', '你愿意帮忙就太好了，不过我们现在的形势非常吃紧，必须尽力而为。', 26365);

-- quest_request_items_locale 表插入语句

REPLACE INTO `quest_request_items_locale` (`ID`, `Locale`, `CompletionText`, `VerifiedBuild`) VALUES (26093, 'zhCN', '事关激流堡存亡大计，$N。不要浪费时间。', 26365);
```

### 只生成 UPDATE 语句

当配置文件中设置 `"GenerateReplaceIntoSql": false` 时，输出文件只包含 UPDATE 语句。

### 只生成 REPLACE INTO 语句

当配置文件中设置 `"GenerateUpdateSql": false` 时，输出文件只包含 REPLACE INTO 语句。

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
