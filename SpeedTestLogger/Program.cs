using Microsoft.Playwright;
using System.Diagnostics;

namespace SpeedTestLogger
{
    internal class Program
    {
        private static volatile bool _exitRequested = false;

        static async Task Main()
        {
            Console.WriteLine("SpeedTest Logger started");
            Console.WriteLine("Press 'Q' to quit.");

            // Start key listener
            _ = Task.Run(ListenForExit);

            while (!_exitRequested)
            {
                try
                {
                    Console.WriteLine("Starting next test...");
                    await RunTest();
                }
                catch (Exception ex)
                {
                    LogError(ex);
                }

                // Wait 10 minutes OR exit early if Q pressed
                for (int i = 0; i < 600 && !_exitRequested; i++)
                {
                    
                    Console.WriteLine($"Seconds until next test:{600 - i}");
                    await Task.Delay(1000);
                    ClearLastLine();
                }
                Console.Clear();
            }

            Console.WriteLine("Exiting...");
        }

        static void ListenForExit()
        {
            while (!_exitRequested)
            {
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(true);
                    if (key.Key == ConsoleKey.Q)
                    {
                        _exitRequested = true;
                        break;
                    }
                }

                Thread.Sleep(100);
            }
        }

        static async Task RunTest()
        {
            using var playwright = await Playwright.CreateAsync();
            await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = false });
            var context = await browser.NewContextAsync();
            var page = await context.NewPageAsync();
            await page.GotoAsync("https://www.speedtest.net", new PageGotoOptions() { Timeout = 1200000 });
            // Accept cookies if present
            var acceptButton = page.Locator("button:has-text(\"Continue\")");
            if (await acceptButton.IsVisibleAsync())
            {
                await acceptButton.ClickAsync();
            }
            // Click GO
            await page.ClickAsync(".start-button a");
            // Wait for results (can take ~1 min)
            await page.WaitForSelectorAsync(".result-container-speed");
            await Task.Delay(1000 * 60 * 1);
            // Extract results
            string download = await page.Locator(".download-speed").InnerTextAsync();
            string upload = await page.Locator(".upload-speed").InnerTextAsync();
            string ping = await page.Locator(".ping-speed").InnerTextAsync();
            string url = page.Url;

            Console.WriteLine($"Download: {download} Mbps"); 
            Console.WriteLine($"Upload: {upload} Mbps");
            Console.WriteLine($"Ping: {ping} ms");
            LogResult(download, upload, ping, url);
            
        }

        static void ClearLastLine()
        {
            int currentLine = Console.CursorTop - 1;
            if (currentLine < 0) return;

            Console.SetCursorPosition(0, currentLine);
            Console.Write(new string(' ', Console.WindowWidth));
            Console.SetCursorPosition(0, currentLine);
        }

        static void LogResult(string download, string upload, string ping, string url)
        {
            File.AppendAllText("speedtest_results.txt",$"{DateTime.UtcNow:O},Download:{download} Mbps,Upload:{upload} Mbps,Ping:{ping}, Result URL:{url}\n");
        }

        static void LogError(Exception ex)
        {
            File.AppendAllText(
                "speedtest_errors.log",
                $"{DateTime.UtcNow:O} {ex}\n"
            );
        }

    }
}
