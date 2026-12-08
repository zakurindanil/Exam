using Common;
using HtmlAgilityPack;
using Newtonsoft.Json;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Timers;

namespace Pasrer;

public class Program
{
    public static float TimeUpdate = 60;
    public static int Month = 1;
    public static List<News> News = new List<News>();
    public static string Url = "https://pspu.ru/";
    public static System.Timers.Timer Timer;

    public static Stream file = File.Create("debug.txt");
    public static TextWriterTraceListener listner = new TextWriterTraceListener(file);

    public static async Task Main(string[] args)
    {
        Trace.Listeners.Add(listner);
        Trace.AutoFlush = true;

        Console.WriteLine("Введите частоту обновления:");
        string update = Console.ReadLine();
        if (update != "")
            TimeUpdate = Convert.ToInt32(update);

        Console.WriteLine("Введите месяц:");
        string period = Console.ReadLine();
        if (period != "")
            Month = Convert.ToInt32(period);

        Timer = new System.Timers.Timer(TimeUpdate * 1000);
        Timer.Elapsed += TimerTick;
        Timer.Start();

        await AsyncGetContent();
        StartServer();
    }

    public static async Task<string> GetContent()
    {
        try
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(Url);
            using (HttpWebResponse response =
             (HttpWebResponse)await request.GetResponseAsync())
            {
                Trace.WriteLine($"HTTP: {(int)response.StatusCode}");

                using (StreamReader reader =
                    new StreamReader(response.GetResponseStream()))
                {
                    string content = await reader.ReadToEndAsync();
                    Trace.WriteLine(content);
                    return content;
                }
            }

        }
        catch (Exception ex)
        {
            Trace.WriteLine(ex.ToString());
            return null;
        }
    }
    public static void ParseContent(string content)
    {
        try
        {
            News.Clear();

            HtmlDocument htmlDocument = new HtmlDocument();
            htmlDocument.LoadHtml(content);

            var doc = htmlDocument.DocumentNode;
            var ListNews = doc.SelectNodes(
                "//div[contains(@class, 'news__item')]"
            );

            if (ListNews == null)
                return;

            foreach (var item in ListNews)
            {
                string name = HtmlEntity.DeEntitize(
                    item.SelectSingleNode(".//h5[not(@class)]")?.InnerText ?? "");

                string desc = HtmlEntity.DeEntitize(
                    item.SelectSingleNode(".//p[not(@class)]")?.InnerText ?? "");

                string date = HtmlEntity.DeEntitize(
                    item.SelectSingleNode(".//div[@class='news__date']")?.InnerText ?? "");

                string src = item.SelectSingleNode(".//div[@class='news__title']/a")
                    ?.GetAttributeValue("href", "") ?? "";

                string srcimg = item.SelectSingleNode(".//div[@class='news__image']/a/img")
                    ?.GetAttributeValue("src", "") ?? "";

                if (!DateTime.TryParse(date, out DateTime nDate))
                    continue;

                if (nDate.Month != Month)
                    continue;

                News.Add(new News(name, desc, nDate, src, srcimg));
            }

            Console.WriteLine("Завершил парсинг");
        }
        catch (Exception ex)
        {
            Trace.WriteLine(ex.ToString());
        }
    }

    public static void TimerTick(object sender, ElapsedEventArgs e)
    {
        _ = AsyncGetContent();
    }

    public static async Task AsyncGetContent()
    {
        string content = await GetContent();

        if (content != null)
            ParseContent(content);
    }
    public static void StartServer()
    {
        IPAddress ip = IPAddress.Parse("127.0.0.1");
        IPEndPoint end = new IPEndPoint(ip, 5000);

        Socket listener = new Socket(
            AddressFamily.InterNetwork,
            SocketType.Stream,
            ProtocolType.Tcp);

        listener.Bind(end);
        listener.Listen(10);

        while (true)
        {
            using Socket handler = listener.Accept();

            byte[] bytes = new byte[10000];
            int length = handler.Receive(bytes);

            string message = Encoding.UTF8.GetString(bytes, 0, length);
            Command command = JsonConvert.DeserializeObject<Command>(message);

            if (command?.Message == "start")
            {
                string response = JsonConvert.SerializeObject(News);
                bytes = Encoding.UTF8.GetBytes(response);
                handler.Send(bytes);
            }
        }
    }
}
