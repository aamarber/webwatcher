using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using DiffPlex;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;
using HtmlAgilityPack;
using HtmlAgilityPack.CssSelectors.NetCore;

namespace WebWatcher
{
    class Program
    {
        private static string url = null,
                            cssSelector = null;

        private static int seconds = 0;

        static void Main(string[] args)
        {
            ConfigureWatcher(args);

            Console.WriteLine($"Started checking {url}");

            string previousWebResult = string.Empty;
            using var httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30)
            };

            while (true)
            {
                string nextWebResult;
                try
                {
                    nextWebResult = GetRequestedUrl(httpClient, url, cssSelector);
                }
                catch (HttpRequestException ex)
                {
                    Console.Error.WriteLine($"Request failed for {url}: {ex.Message} Retrying in {seconds} seconds.");
                    Wait(seconds);
                    continue;
                }
                catch (TaskCanceledException ex)
                {
                    Console.Error.WriteLine($"Request timed out for {url}: {ex.Message} Retrying in {seconds} seconds.");
                    Wait(seconds);
                    continue;
                }

                if (string.IsNullOrEmpty(previousWebResult))
                {
                    previousWebResult = nextWebResult;
                    Wait(seconds);
                    continue;
                }

                var previousDoc = new HtmlDocument();
                previousDoc.LoadHtml(previousWebResult);

                var nextDoc = new HtmlDocument();
                nextDoc.LoadHtml(nextWebResult);

                var previousContent = string.IsNullOrWhiteSpace(cssSelector)
                    ? previousDoc.DocumentNode
                    : previousDoc.DocumentNode.QuerySelector(cssSelector);

                var nextContent = string.IsNullOrWhiteSpace(cssSelector)
                    ? nextDoc.DocumentNode
                    : nextDoc.DocumentNode.QuerySelector(cssSelector);

                if (nextWebResult != previousWebResult)
                {
                    Console.ForegroundColor = ConsoleColor.Red;

                    if (ShowDifferences(previousContent, nextContent))
                    {
                        Console.Beep(800, 5000);

                        previousWebResult = nextWebResult;
                    }

                    Console.ForegroundColor = ConsoleColor.White;
                }

                Wait(seconds);
            }
        }

        private static void ConfigureWatcher(string[] args){
            ConfigureWatcherFromArgs(args);

            if (string.IsNullOrEmpty(url))
            {
                Console.WriteLine("Type the url you want to check: ");
                url = Console.ReadLine();
            }

            if (string.IsNullOrEmpty(cssSelector))
            {
                Console.WriteLine("Type the css selector (empty if none): ");
                cssSelector = Console.ReadLine();
            }

            if(seconds == 0)
            {
                Console.WriteLine("Type the frequency to check the URL (in seconds):");

                string secondsConsole = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(secondsConsole) || !int.TryParse(secondsConsole, out seconds))
                {
                    seconds = 60;
                }
            }
        }

        private static void ConfigureWatcherFromArgs(string[] args){
            if (args.Length > 0)
            {
                url = args[0];
            }
            if (args.Length > 1)
            {
                cssSelector = args[1];
            }
            if(args.Length > 2)
            {
                int.TryParse(args[2], out seconds);
            }
        }

        private static string GetRequestedUrl(HttpClient httpClient, string url, string cssSelector){
            Console.WriteLine($"Requesting {url} at {DateTime.Now} {(!string.IsNullOrEmpty(cssSelector) ? $"with css selector {cssSelector}" : string.Empty)}...");

            using var response = httpClient.GetAsync(url).GetAwaiter().GetResult();
            response.EnsureSuccessStatusCode();
            return response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        }

        private static bool ShowDifferences(HtmlNode previousContent, HtmlNode nextContent)
        {
            if (previousContent == null)
            {
                throw new ArgumentNullException(nameof(previousContent));
            }

            if (nextContent == null)
            {
                throw new ArgumentNullException(nameof(nextContent));
            }

            var diffBuilder = new InlineDiffBuilder(new Differ());
            var diff = diffBuilder.BuildDiffModel(previousContent.InnerHtml, nextContent.InnerHtml);

            if(diff.Lines.TrueForAll(x => x.Type == ChangeType.Unchanged))
            {
                return false;
            }

            Console.WriteLine($"WEB WASN'T THE SAME {DateTime.Now}");

            foreach (var line in diff.Lines)
            {
                switch (line.Type)
                {
                    case ChangeType.Inserted:
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.Write("+ ");
                        break;
                    case ChangeType.Deleted:
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.Write("- ");
                        break;
                    default:
                        Console.ForegroundColor = ConsoleColor.White;
                        Console.Write("  ");
                        break;
                }

                Console.WriteLine(line.Text);
            }

            return true;
        }

        private static void Wait(int seconds = 1)
        {
            Thread.Sleep(1000 * seconds);
        }
    }
}
