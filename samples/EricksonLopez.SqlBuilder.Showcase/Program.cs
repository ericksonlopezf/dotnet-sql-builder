// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Showcase.Levels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace EricksonLopez.SqlBuilder.Showcase;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        using IHost host = Host.CreateDefaultBuilder(args)
            .ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.SetMinimumLevel(LogLevel.Warning);
                logging.AddConsole();
            })
            .ConfigureServices((_, services) =>
            {
                services.AddOpenTelemetry()
                    .WithTracing(tracer => tracer.AddSource(SqlBuilderDiagnostics.ActivitySource.Name))
                    .WithMetrics(meter => meter.AddMeter(SqlBuilderDiagnostics.Meter.Name));
            })
            .Build();

        SqlBuilderDiagnostics.LoggerFactory = host.Services.GetRequiredService<ILoggerFactory>();

        ILevel[] levels =
        [
            new Level00_ConceptualFoundation(),
            new Level01_QuickStart(),
            new Level02_ConfigurationAndAotSerialization(),
            new Level03_RealWorldDomainScenarios(),
            new Level04_PipelinesAndCompileTimeTooling(),
            new Level05_ExecutionMechanicsAndBatching(),
            new Level06_FaultModelsAndErrorHandling(),
            new Level07_HighThroughputAndScalability(),
            new Level08_ExtensibilityAndSeams(),
            new Level09_SatellitePackagesAndAdapters(),
            new Level10_EnterpriseArchitecture(),
            new Level11_ComprehensiveApiCoverage()
        ];

        bool runAll = args.Any(a =>
            string.Equals(a, "--all", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a, "-a", StringComparison.OrdinalIgnoreCase));

        if (runAll || Console.IsInputRedirected)
        {
            return await RunAllLevelsAsync(levels);
        }

        while (true)
        {
            PrintHeader();
            Console.WriteLine(" Select a pedagogical level to execute:");
            Console.WriteLine(" -------------------------------------------------------------------------------");
            foreach (ILevel level in levels)
            {
                Console.WriteLine($" [{level.LevelNumber,2}] Level {level.LevelNumber:D2} - {level.Title}");
            }
            Console.WriteLine(" [A]  Run ALL levels sequentially");
            Console.WriteLine(" [Q]  Quit");
            Console.WriteLine(" -------------------------------------------------------------------------------");
            Console.Write(" Enter an option: ");

            string? input = Console.ReadLine()?.Trim().ToUpperInvariant();
            if (input is null or "Q")
            {
                break;
            }

            if (input == "A")
            {
                await RunAllLevelsAsync(levels);
                continue;
            }

            if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out int chosen))
            {
                ILevel? selected = levels.FirstOrDefault(l => l.LevelNumber == chosen);
                if (selected is not null)
                {
                    try
                    {
                        await selected.RunAsync();
                    }
                    catch (Exception ex)
                    {
                        Console.Error.WriteLine($"[ERROR] Level {selected.LevelNumber:D2} failed: {ex.Message}");
                    }
                    continue;
                }
            }

            Console.WriteLine("Invalid option. Please try again.");
        }

        return 0;
    }

    private static async Task<int> RunAllLevelsAsync(ILevel[] levels)
    {
        PrintHeader();
        Console.WriteLine(" >> RUNNING FULL SQLBUILDER SHOWCASE (LEVELS 00 THROUGH 11) <<\n");
        var totalSw = Stopwatch.StartNew();

        foreach (ILevel level in levels)
        {
            var levelSw = Stopwatch.StartNew();
            try
            {
                await level.RunAsync();
                levelSw.Stop();
                Console.WriteLine($"[PASS] Level {level.LevelNumber:D2}: {level.Title} ({levelSw.ElapsedMilliseconds} ms)");
            }
            catch (Exception ex)
            {
                levelSw.Stop();
                Console.Error.WriteLine($"[FAIL] Level {level.LevelNumber:D2}: {ex}");
                return 1;
            }
        }

        totalSw.Stop();
        Console.WriteLine("\n================================================================================");
        Console.WriteLine($" [OK] SQLBUILDER SHOWCASE COMPLETED ALL {levels.Length} LEVELS IN {totalSw.ElapsedMilliseconds} ms");
        Console.WriteLine("================================================================================\n");
        return 0;
    }

    private static void PrintHeader()
    {
        try
        {
            if (!Console.IsOutputRedirected)
            {
                Console.Clear();
            }
        }
        catch
        {
            // Ignore in non-interactive environments
        }

        Console.WriteLine("================================================================================");
        Console.WriteLine("               ERICKSONLOPEZ.SQLBUILDER - OFFICIAL SHOWCASE                     ");
        Console.WriteLine("          Executable Reference Implementation & Progressive API Guide             ");
        Console.WriteLine("================================================================================");
    }
}
