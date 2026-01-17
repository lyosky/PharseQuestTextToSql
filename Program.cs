using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace QuestTextToSql
{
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

            Console.WriteLine($"开始处理 {args.Length} 个文件...");
            Console.WriteLine();

            var rewardUpdates = new HashSet<string>();
            var progressUpdates = new HashSet<string>();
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
                    var (rewards, progresses, questCount) = ParseQuestFile(filePath);
                    foreach (var sql in rewards)
                    {
                        rewardUpdates.Add(sql);
                    }
                    foreach (var sql in progresses)
                    {
                        progressUpdates.Add(sql);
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

            if (rewardUpdates.Count > 0 || progressUpdates.Count > 0)
            {
                string outputFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"update_sql_{DateTime.Now:yyyyMMdd_HHmmss}.sql");
                GenerateSqlFile(outputFile, rewardUpdates.ToList(), progressUpdates.ToList());
                Console.WriteLine($"SQL 语句已生成到: {outputFile}");
                Console.WriteLine($"  - quest_offer_reward_locale: {rewardUpdates.Count} 条");
                Console.WriteLine($"  - quest_request_items_locale: {progressUpdates.Count} 条");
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
        /// 解析 Lua 格式的任务数据文件
        /// </summary>
        static (List<string> rewardUpdates, List<string> progressUpdates, int questCount) ParseQuestFile(string filePath)
        {
            var rewardUpdates = new List<string>();
            var progressUpdates = new List<string>();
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
                    string sql = GenerateRewardUpdateSql(questId, rewardText);
                    rewardUpdates.Add(sql);
                }
                else if (msgType == "progress" && !string.IsNullOrEmpty(progressText))
                {
                    string sql = GenerateProgressUpdateSql(questId, progressText);
                    progressUpdates.Add(sql);
                }
            }

            return (rewardUpdates, progressUpdates, questMatches.Count);
        }

        /// <summary>
        /// 生成 quest_offer_reward_locale 表的 UPDATE SQL 语句
        /// </summary>
        static string GenerateRewardUpdateSql(int questId, string rewardText)
        {
            string escapedText = EscapeSqlString(rewardText);
            return $"UPDATE `quest_offer_reward_locale` SET `OfferRewardText` = '{escapedText}' WHERE `ID` = {questId} AND `Locale` = 'zhCN';";
        }

        /// <summary>
        /// 生成 quest_request_items_locale 表的 UPDATE SQL 语句
        /// </summary>
        static string GenerateProgressUpdateSql(int questId, string progressText)
        {
            string escapedText = EscapeSqlString(progressText);
            return $"UPDATE `quest_request_items_locale` SET `CompletionText` = '{escapedText}' WHERE `ID` = {questId} AND `Locale` = 'zhCN';";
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
        static void GenerateSqlFile(string outputPath, List<string> rewardUpdates, List<string> progressUpdates)
        {
            var sb = new StringBuilder();
            
            sb.AppendLine("-- SQL UPDATE 语句生成时间: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("-- quest_offer_reward_locale 表更新语句");
            sb.AppendLine();

            foreach (var sql in rewardUpdates)
            {
                sb.AppendLine(sql);
            }

            sb.AppendLine();
            sb.AppendLine("-- quest_request_items_locale 表更新语句");
            sb.AppendLine();

            foreach (var sql in progressUpdates)
            {
                sb.AppendLine(sql);
            }

            File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);
        }
    }
}
