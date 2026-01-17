using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace QuestTextToSql
{
    /// <summary>
    /// 配置选项类
    /// </summary>
    class Config
    {
        public required OutputOptions OutputOptions { get; set; }
    }

    /// <summary>
    /// 输出选项类
    /// </summary>
    class OutputOptions
    {
        public bool GenerateUpdateSql { get; set; }
        public bool GenerateReplaceIntoSql { get; set; }
    }

    class Program
    {
        static void Main(string[] args)
        {
            if (args.Length == 0)
            {
                Console.WriteLine("请将需要处理的 txt 文件拖放到此程序上");
                Console.WriteLine("按任意键退出...");
                Console.ReadKey();
                return;
            }

            Config config = LoadConfig();
            Console.WriteLine($"开始处理 {args.Length} 个文件...");
            Console.WriteLine($"配置: UPDATE = {config.OutputOptions.GenerateUpdateSql}, REPLACE INTO = {config.OutputOptions.GenerateReplaceIntoSql}");
            Console.WriteLine();

            var rewardLocaleUpdates = new HashSet<string>();
            var progressLocaleUpdates = new HashSet<string>();
            var rewardLocaleReplaces = new HashSet<string>();
            var progressLocaleReplaces = new HashSet<string>();
            var rewardUpdates = new HashSet<string>();
            var progressUpdates = new HashSet<string>();
            var rewardReplaces = new HashSet<string>();
            var progressReplaces = new HashSet<string>();
            int processedFiles = 0;
            int totalQuests = 0;

            foreach (string filePath in args)
            {
                if (!File.Exists(filePath))
                {
                    Console.WriteLine($"文件不存在: {filePath}");
                    continue;
                }

                try
                {
                    var (rLocaleUpdates, rLocaleReplaces, pLocaleUpdates, pLocaleReplaces, rUpdates, rReplaces, pUpdates, pReplaces, questCount) = ParseQuestFile(filePath, config);
                    foreach (var sql in rLocaleUpdates)
                    {
                        rewardLocaleUpdates.Add(sql);
                    }
                    foreach (var sql in rLocaleReplaces)
                    {
                        rewardLocaleReplaces.Add(sql);
                    }
                    foreach (var sql in pLocaleUpdates)
                    {
                        progressLocaleUpdates.Add(sql);
                    }
                    foreach (var sql in pLocaleReplaces)
                    {
                        progressLocaleReplaces.Add(sql);
                    }
                    foreach (var sql in rUpdates)
                    {
                        rewardUpdates.Add(sql);
                    }
                    foreach (var sql in rReplaces)
                    {
                        rewardReplaces.Add(sql);
                    }
                    foreach (var sql in pUpdates)
                    {
                        progressUpdates.Add(sql);
                    }
                    foreach (var sql in pReplaces)
                    {
                        progressReplaces.Add(sql);
                    }
                    processedFiles++;
                    totalQuests += questCount;
                    Console.WriteLine($"已处理: {Path.GetFileName(filePath)} ({questCount} 条任务数据)");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"处理文件 {Path.GetFileName(filePath)} 时出错: {ex.Message}");
                }
            }

            Console.WriteLine();
            Console.WriteLine($"处理完成: {processedFiles} 个文件, 共 {totalQuests} 条任务数据");

            if (rewardLocaleUpdates.Count > 0 || progressLocaleUpdates.Count > 0 || rewardLocaleReplaces.Count > 0 || progressLocaleReplaces.Count > 0 ||
                rewardUpdates.Count > 0 || progressUpdates.Count > 0 || rewardReplaces.Count > 0 || progressReplaces.Count > 0)
            {
                string outputFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"update_sql_{DateTime.Now:yyyyMMdd_HHmmss}.sql");
                GenerateSqlFile(outputFile, config, rewardLocaleUpdates.ToList(), progressLocaleUpdates.ToList(), rewardLocaleReplaces.ToList(), progressLocaleReplaces.ToList(),
                    rewardUpdates.ToList(), progressUpdates.ToList(), rewardReplaces.ToList(), progressReplaces.ToList());
                Console.WriteLine($"SQL 语句已生成到: {outputFile}");
                Console.WriteLine($"  - quest_offer_reward_locale UPDATE: {rewardLocaleUpdates.Count} 条");
                Console.WriteLine($"  - quest_offer_reward_locale REPLACE: {rewardLocaleReplaces.Count} 条");
                Console.WriteLine($"  - quest_request_items_locale UPDATE: {progressLocaleUpdates.Count} 条");
                Console.WriteLine($"  - quest_request_items_locale REPLACE: {progressLocaleReplaces.Count} 条");
                Console.WriteLine($"  - quest_offer_reward UPDATE: {rewardUpdates.Count} 条");
                Console.WriteLine($"  - quest_offer_reward REPLACE: {rewardReplaces.Count} 条");
                Console.WriteLine($"  - quest_request_items UPDATE: {progressUpdates.Count} 条");
                Console.WriteLine($"  - quest_request_items REPLACE: {progressReplaces.Count} 条");
            }
            else
            {
                Console.WriteLine("没有生成任何 SQL 语句");
            }

            Console.WriteLine();
            Console.WriteLine("按任意键退出...");
            Console.ReadKey();
        }

        /// <summary>
        /// 加载配置文件
        /// </summary>
        static Config LoadConfig()
        {
            string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
            
            if (!File.Exists(configPath))
            {
                Console.WriteLine("配置文件不存在，使用默认配置: 生成 UPDATE 和 REPLACE INTO 语句");
                return new Config
                {
                    OutputOptions = new OutputOptions
                    {
                        GenerateUpdateSql = true,
                        GenerateReplaceIntoSql = true
                    }
                };
            }

            try
            {
                string jsonContent = File.ReadAllText(configPath, Encoding.UTF8);
                Config? config = JsonSerializer.Deserialize<Config>(jsonContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                
                if (config?.OutputOptions == null)
                {
                    Console.WriteLine("配置文件格式错误，使用默认配置");
                    return new Config
                    {
                        OutputOptions = new OutputOptions
                        {
                            GenerateUpdateSql = true,
                            GenerateReplaceIntoSql = true
                        }
                    };
                }

                Console.WriteLine($"已加载配置文件: {configPath}");
                return config;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"读取配置文件时出错: {ex.Message}，使用默认配置");
                return new Config
                {
                    OutputOptions = new OutputOptions
                    {
                        GenerateUpdateSql = true,
                        GenerateReplaceIntoSql = true
                    }
                };
            }
        }

        /// <summary>
        /// 解析 Lua 格式的任务数据文件
        /// </summary>
        static (List<string> rewardLocaleUpdates, List<string> rewardLocaleReplaces, List<string> progressLocaleUpdates, List<string> progressLocaleReplaces,
            List<string> rewardUpdates, List<string> rewardReplaces, List<string> progressUpdates, List<string> progressReplaces, int questCount) ParseQuestFile(string filePath, Config config)
        {
            var rewardLocaleUpdates = new List<string>();
            var rewardLocaleReplaces = new List<string>();
            var progressLocaleUpdates = new List<string>();
            var progressLocaleReplaces = new List<string>();
            var rewardUpdates = new List<string>();
            var rewardReplaces = new List<string>();
            var progressUpdates = new List<string>();
            var progressReplaces = new List<string>();
            string content = File.ReadAllText(filePath, Encoding.UTF8);

            content = content.Replace("[\"", "[\"").Replace("\"]", "\"]");

            var questMatches = Regex.Matches(content, @"\{\s*\[\s*""questID""\s*\]\s*=\s*(\d+)\s*,\s*\[\s*""msgType""\s*\]\s*=\s*""(\w+)""\s*,\s*(?:\[\s*""rewardText""\s*\]\s*=\s*""([^""]*)""\s*,|\[\s*""progressText""\s*\]\s*=\s*""([^""]*)""\s*,)\s*\}");

            foreach (Match match in questMatches)
            {
                int questId = int.Parse(match.Groups[1].Value);
                string msgType = match.Groups[2].Value;
                string rewardText = match.Groups[3].Value;
                string progressText = match.Groups[4].Value;

                if (msgType == "reward" && !string.IsNullOrEmpty(rewardText))
                {
                    if (config.OutputOptions.GenerateUpdateSql)
                    {
                        string localeUpdateSql = GenerateRewardLocaleUpdateSql(questId, rewardText);
                        string updateSql = GenerateRewardUpdateSql(questId, rewardText);
                        rewardLocaleUpdates.Add(localeUpdateSql);
                        rewardUpdates.Add(updateSql);
                    }
                    if (config.OutputOptions.GenerateReplaceIntoSql)
                    {
                        string localeReplaceSql = GenerateRewardLocaleReplaceSql(questId, rewardText);
                        string replaceSql = GenerateRewardReplaceSql(questId, rewardText);
                        rewardLocaleReplaces.Add(localeReplaceSql);
                        rewardReplaces.Add(replaceSql);
                    }
                }
                else if (msgType == "progress" && !string.IsNullOrEmpty(progressText))
                {
                    if (config.OutputOptions.GenerateUpdateSql)
                    {
                        string localeUpdateSql = GenerateProgressLocaleUpdateSql(questId, progressText);
                        string updateSql = GenerateProgressUpdateSql(questId, progressText);
                        progressLocaleUpdates.Add(localeUpdateSql);
                        progressUpdates.Add(updateSql);
                    }
                    if (config.OutputOptions.GenerateReplaceIntoSql)
                    {
                        string localeReplaceSql = GenerateProgressLocaleReplaceSql(questId, progressText);
                        string replaceSql = GenerateProgressReplaceSql(questId, progressText);
                        progressLocaleReplaces.Add(localeReplaceSql);
                        progressReplaces.Add(replaceSql);
                    }
                }
            }

            return (rewardLocaleUpdates, rewardLocaleReplaces, progressLocaleUpdates, progressLocaleReplaces, rewardUpdates, rewardReplaces, progressUpdates, progressReplaces, questMatches.Count);
        }

        /// <summary>
        /// 生成 quest_offer_reward_locale 表的 UPDATE SQL 语句
        /// </summary>
        static string GenerateRewardLocaleUpdateSql(int questId, string rewardText)
        {
            string escapedText = EscapeSqlString(rewardText);
            return $"UPDATE `quest_offer_reward_locale` SET `OfferRewardText` = '{escapedText}' WHERE `ID` = {questId} AND `Locale` = 'zhCN';";
        }

        /// <summary>
        /// 生成 quest_offer_reward_locale 表的 REPLACE INTO SQL 语句
        /// </summary>
        static string GenerateRewardLocaleReplaceSql(int questId, string rewardText)
        {
            string escapedText = EscapeSqlString(rewardText);
            return $"REPLACE INTO `quest_offer_reward_locale` (`ID`, `Locale`, `OfferRewardText`, `VerifiedBuild`) VALUES ({questId}, 'zhCN', '{escapedText}', 26365);";
        }

        /// <summary>
        /// 生成 quest_offer_reward 表的 UPDATE SQL 语句
        /// </summary>
        static string GenerateRewardUpdateSql(int questId, string rewardText)
        {
            string escapedText = EscapeSqlString(rewardText);
            return $"UPDATE `quest_offer_reward` SET `RewardText` = '{escapedText}' WHERE `ID` = {questId};";
        }

        /// <summary>
        /// 生成 quest_offer_reward 表的 REPLACE INTO SQL 语句
        /// </summary>
        static string GenerateRewardReplaceSql(int questId, string rewardText)
        {
            string escapedText = EscapeSqlString(rewardText);
            return $"REPLACE INTO `quest_offer_reward` (`ID`, `RewardText`, `VerifiedBuild`) VALUES ({questId}, '{escapedText}', 26365);";
        }

        /// <summary>
        /// 生成 quest_request_items_locale 表的 UPDATE SQL 语句
        /// </summary>
        static string GenerateProgressLocaleUpdateSql(int questId, string progressText)
        {
            string escapedText = EscapeSqlString(progressText);
            return $"UPDATE `quest_request_items_locale` SET `CompletionText` = '{escapedText}' WHERE `ID` = {questId} AND `Locale` = 'zhCN';";
        }

        /// <summary>
        /// 生成 quest_request_items_locale 表的 REPLACE INTO SQL 语句
        /// </summary>
        static string GenerateProgressLocaleReplaceSql(int questId, string progressText)
        {
            string escapedText = EscapeSqlString(progressText);
            return $"REPLACE INTO `quest_request_items_locale` (`ID`, `Locale`, `CompletionText`, `VerifiedBuild`) VALUES ({questId}, 'zhCN', '{escapedText}', 26365);";
        }

        /// <summary>
        /// 生成 quest_request_items 表的 UPDATE SQL 语句
        /// </summary>
        static string GenerateProgressUpdateSql(int questId, string progressText)
        {
            string escapedText = EscapeSqlString(progressText);
            return $"UPDATE `quest_request_items` SET `CompletionText` = '{escapedText}' WHERE `ID` = {questId};";
        }

        /// <summary>
        /// 生成 quest_request_items 表的 REPLACE INTO SQL 语句
        /// </summary>
        static string GenerateProgressReplaceSql(int questId, string progressText)
        {
            string escapedText = EscapeSqlString(progressText);
            return $"REPLACE INTO `quest_request_items` (`ID`, `CompletionText`, `VerifiedBuild`) VALUES ({questId}, '{escapedText}', 26365);";
        }

        /// <summary>
        /// 转义 SQL 字符串中的特殊字符
        /// </summary>
        static string EscapeSqlString(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return "";
            }
            return input.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\"", "\\\"");
        }

        /// <summary>
        /// 生成 SQL 输出文件
        /// </summary>
        static void GenerateSqlFile(string outputPath, Config config, List<string> rewardLocaleUpdates, List<string> progressLocaleUpdates, List<string> rewardLocaleReplaces, List<string> progressLocaleReplaces,
            List<string> rewardUpdates, List<string> progressUpdates, List<string> rewardReplaces, List<string> progressReplaces)
        {
            var sb = new StringBuilder();
            
            sb.AppendLine("-- SQL 语句生成时间: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine();

            if (config.OutputOptions.GenerateUpdateSql)
            {
                sb.AppendLine("-- ============================================");
                sb.AppendLine("-- UPDATE 语句（仅更新已存在的记录）");
                sb.AppendLine("-- ============================================");
                sb.AppendLine();
                sb.AppendLine("-- quest_offer_reward_locale 表更新语句");
                sb.AppendLine();

                foreach (var sql in rewardLocaleUpdates)
                {
                    sb.AppendLine(sql);
                }

                sb.AppendLine();
                sb.AppendLine("-- quest_request_items_locale 表更新语句");
                sb.AppendLine();

                foreach (var sql in progressLocaleUpdates)
                {
                    sb.AppendLine(sql);
                }

                sb.AppendLine();
                sb.AppendLine("-- quest_offer_reward 表更新语句");
                sb.AppendLine();

                foreach (var sql in rewardUpdates)
                {
                    sb.AppendLine(sql);
                }

                sb.AppendLine();
                sb.AppendLine("-- quest_request_items 表更新语句");
                sb.AppendLine();

                foreach (var sql in progressUpdates)
                {
                    sb.AppendLine(sql);
                }

                sb.AppendLine();
            }

            if (config.OutputOptions.GenerateReplaceIntoSql)
            {
                sb.AppendLine("-- ============================================");
                sb.AppendLine("-- REPLACE INTO 语句（插入新记录或替换已存在记录）");
                sb.AppendLine("-- ============================================");
                sb.AppendLine();
                sb.AppendLine("-- quest_offer_reward_locale 表替换语句");
                sb.AppendLine();

                foreach (var sql in rewardLocaleReplaces)
                {
                    sb.AppendLine(sql);
                }

                sb.AppendLine();
                sb.AppendLine("-- quest_request_items_locale 表替换语句");
                sb.AppendLine();

                foreach (var sql in progressLocaleReplaces)
                {
                    sb.AppendLine(sql);
                }

                sb.AppendLine();
                sb.AppendLine("-- quest_offer_reward 表替换语句");
                sb.AppendLine();

                foreach (var sql in rewardReplaces)
                {
                    sb.AppendLine(sql);
                }

                sb.AppendLine();
                sb.AppendLine("-- quest_request_items 表替换语句");
                sb.AppendLine();

                foreach (var sql in progressReplaces)
                {
                    sb.AppendLine(sql);
                }
            }

            File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);
        }
    }
}
