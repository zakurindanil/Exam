using System.Windows;
using Common;
using Newtonsoft.Json;
using System.Net;
using System.Text;
using System.Net.Sockets;

namespace Terminal
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public static List<News> News = new List<News>();

        public MainWindow()
        {
            InitializeComponent();
        }

        public void LoadNews()
        {
            parentNews.Items.Clear();
            
            foreach (var item in News)
                parentNews.Items.Add(item);
        }

        public void GetContent()
        {
            IPAddress ip = IPAddress.Parse("127.0.0.1");
            IPEndPoint end = new IPEndPoint(ip, 5000);

            using Socket handler = new Socket(
                AddressFamily.InterNetwork,
                SocketType.Stream,
                ProtocolType.Tcp);

            handler.Connect(end);
            
            if (handler.Connected)
            {
                Command command = new Command() { Message = "start" };

                string message = JsonConvert.SerializeObject(command);
                byte[] bytes = Encoding.UTF8.GetBytes(message);
                handler.Send(bytes);

                byte[] buffer = new byte[10000];
                int length = handler.Receive(buffer);

                string response = Encoding.UTF8.GetString(buffer, 0, length);
                News = JsonConvert.DeserializeObject<List<News>>(response);

                LoadNews();
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            GetContent();
        }
    }
}