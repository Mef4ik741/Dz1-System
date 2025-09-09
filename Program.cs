using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SP_MutexSemaphore
{
    public class Assignments
    {
        private readonly string baseDir;

        public Assignments()
        {
            baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SP_Assignment");
            Directory.CreateDirectory(baseDir);
        }

        // ------------------ Задание 4 + 5 ------------------
        public void RunTasks45(Action<string> log)
        {
            try
            {
                log("Запуск задач 4 и 5...");

                string file1 = Path.Combine(baseDir, "numbers.txt");
                string file2 = Path.Combine(baseDir, "primes.txt");
                string file3 = Path.Combine(baseDir, "primes_last7.txt");
                string report = Path.Combine(baseDir, "report.txt");

                foreach (var f in new[] { file1, file2, file3, report })
                    if (File.Exists(f)) File.Delete(f);

                ManualResetEvent evt1Done = new(false);
                ManualResetEvent evt2Done = new(false);

                // Поток 1
                Thread t1 = new(() =>
                {
                    log("Поток1: генерация чисел");
                    var rnd = new Random();
                    using var sw = new StreamWriter(file1, false, Encoding.UTF8);
                    for (int i = 0; i < 1000; i++)
                        sw.WriteLine(rnd.Next(1, 100000));
                    log("Поток1: готово");
                    evt1Done.Set();
                });

                // Поток 2
                Thread t2 = new(() =>
                {
                    evt1Done.WaitOne();
                    log("Поток2: фильтрация простых");
                    var nums = File.ReadLines(file1).Select(int.Parse);
                    var primes = nums.Where(IsPrime).ToList();
                    File.WriteAllLines(file2, primes.Select(x => x.ToString()));
                    log("Поток2: готово");
                    evt2Done.Set();
                });

                // Поток 3
                Thread t3 = new(() =>
                {
                    evt2Done.WaitOne();
                    log("Поток3: фильтрация простых с последней цифрой 7");
                    var nums = File.ReadLines(file2).Select(int.Parse);
                    var last7 = nums.Where(n => n % 10 == 7).ToList();
                    File.WriteAllLines(file3, last7.Select(x => x.ToString()));
                    log("Поток3: готово");
                });

                // Поток 4
                Thread t4 = new(() =>
                {
                    evt2Done.WaitOne();
                    Thread.Sleep(200);
                    log("Поток4: формирую отчёт");
                    var sb = new StringBuilder();
                    foreach (var f in new[] { file1, file2, file3 })
                    {
                        if (!File.Exists(f)) continue;
                        var lines = File.ReadAllLines(f);
                        long size = new FileInfo(f).Length;
                        sb.AppendLine($"Файл {Path.GetFileName(f)}:");
                        sb.AppendLine($"  Количество чисел: {lines.Length}");
                        sb.AppendLine($"  Размер: {size} байт");
                        sb.AppendLine("  Содержимое (первые 50):");
                        foreach (var line in lines.Take(50))
                            sb.AppendLine("   " + line);
                        sb.AppendLine(new string('-', 40));
                    }
                    File.WriteAllText(report, sb.ToString(), Encoding.UTF8);
                    log("Поток4: отчёт готов");
                });

                t1.Start(); t2.Start(); t3.Start(); t4.Start();
            }
            catch (Exception ex)
            {
                log("Ошибка: " + ex.Message);
            }
        }

        private static bool IsPrime(int n)
        {
            if (n <= 1) return false;
            if (n <= 3) return true;
            if (n % 2 == 0) return n == 2;
            int r = (int)Math.Sqrt(n);
            for (int i = 3; i <= r; i += 2)
                if (n % i == 0) return false;
            return true;
        }

        // ------------------ Задание 6 ------------------
        public void RunCasinoSimulation(Action<string> log)
        {
            try
            {
                log("Запуск симуляции казино...");

                string reportFile = Path.Combine(baseDir, "casino_report.txt");
                if (File.Exists(reportFile)) File.Delete(reportFile);

                var rnd = new Random();
                int totalPlayers = rnd.Next(20, 101);
                log($"Всего игроков за день: {totalPlayers}");

                using SemaphoreSlim table = new(5, 5);
                var results = new List<(int id, int start, int end)>();
                object lockObj = new();

                var tasks = new List<Task>();
                for (int i = 1; i <= totalPlayers; i++)
                {
                    int pid = i;
                    tasks.Add(Task.Run(async () =>
                    {
                        await table.WaitAsync();
                        try
                        {
                            int start = rnd.Next(50, 1001);
                            int money = start;
                            int bet = Math.Min(money, rnd.Next(1, money / 2 + 1));
                            int chosen = rnd.Next(0, 37);
                            int spin = rnd.Next(0, 37);
                            if (chosen == spin) money += bet;
                            else money -= bet;
                            lock (lockObj)
                                results.Add((pid, start, money));
                        }
                        finally { table.Release(); }
                    }));
                }
                Task.WaitAll(tasks.ToArray());

                var sb = new StringBuilder();
                foreach (var r in results.OrderBy(x => x.id))
                    sb.AppendLine($"Игрок{r.id} {r.start} {r.end}");
                File.WriteAllText(reportFile, sb.ToString(), Encoding.UTF8);
                log($"Отчёт казино сохранён: {reportFile}");
            }
            catch (Exception ex)
            {
                log("Ошибка казино: " + ex.Message);
            }
        }
    }
}
