using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace WpfApp1
{
    public class ChatMessage
    {
        public string Sender { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public bool IsMine { get; set; }
    }

    public class Censor
    {
        private readonly List<string> _badWords = new List<string>
        {
            "дурак", "идиот", "блин", "черт", "шалапай", "дур", "дебил", "лох", "чурка", "негр", "аутист", "петух", "охломон", "даун", "тупица", "чмо", "мраз", "кретин", "урод", "скотин", "говн"
        };

        public string Filter(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return input;

            string result = input;
            foreach (var word in _badWords)
            {
                string pattern = $@"\b{Regex.Escape(word)}[а-яёa-z]*";
                string len = "";
                for (int i = 0; i < word.Length; i++)
                {
                     len += "*";
                }
                result = Regex.Replace(result, pattern, len, RegexOptions.IgnoreCase);
            }
            return result;
        }
    }
    public class NetworkNode
    {
        private TcpListener _listener;
        private StreamWriter _serverWriter;

        private TcpClient _client;
        private StreamReader _clientReader;
        private StreamWriter _clientWriter;

        public event Action<string> OnMessageReceived;
        public event Action<string> OnStatusChanged;
        
        public async Task StartServer(int port, string secretPassword)
        {
            try
            {
                _listener?.Stop();
                _listener = new TcpListener(IPAddress.Any, port);
                _listener.Start();
                OnStatusChanged?.Invoke($"Сервер запущен на порту {port}. Ожидание взлома...");
                
                using (TcpClient incomingClient = await _listener.AcceptTcpClientAsync())
                {
                    OnStatusChanged?.Invoke("Кто-то подключился и подбирает ваш пароль...");

                    using (var stream = incomingClient.GetStream())
                    using (var reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        _serverWriter = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
                        bool isPartnerAuthenticated = false;

                        while (incomingClient.Connected)
                        {
                            string line = await reader.ReadLineAsync();
                            if (line == null) break;

                            if (!isPartnerAuthenticated)
                            {
                                if (line.StartsWith("AUTH:"))
                                {
                                    string guess = line.Substring(5);
                                    if (guess == secretPassword)
                                    {
                                        isPartnerAuthenticated = true;
                                        await _serverWriter.WriteLineAsync("AUTH_SUCCESS");
                                        OnStatusChanged?.Invoke("Ваш пароль взломали! Партнёр в чате.");
                                    }
                                    else
                                    {
                                        await _serverWriter.WriteLineAsync("AUTH_FAILED");
                                    }
                                }
                            }
                            else
                            {
                                if (line.StartsWith("MSG:"))
                                {
                                    OnMessageReceived?.Invoke(line.Substring(4));
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                OnStatusChanged?.Invoke($"Ошибка сервера: {ex.Message}");
            }
        }
        
        public async Task<bool> BruteForcePartner(string ip, int port, IEnumerable<string> passwords, Action<string> onAttempt)
        {
            try
            {
                OnStatusChanged?.Invoke($"Подключение к {ip}:{port}...");
                _client?.Close();
                _client = new TcpClient();
                await _client.ConnectAsync(ip, port);

                var stream = _client.GetStream();
                _clientReader = new StreamReader(stream, Encoding.UTF8);
                _clientWriter = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

                foreach (var pass in passwords)
                {
                    onAttempt?.Invoke(pass);
                    await _clientWriter.WriteLineAsync($"AUTH:{pass}");

                    string response = await _clientReader.ReadLineAsync();
                    if (response == null)
                    {
                        OnStatusChanged?.Invoke("Сервер закрыл соединение.");
                        return false;
                    }

                    if (response == "AUTH_SUCCESS")
                    {
                        var _ = Task.Run(() => ListenToPartner());
                        return true;
                    }

                    await Task.Delay(5);
                }

                _client.Close();
            }
            catch (Exception ex)
            {
                OnStatusChanged?.Invoke($"Ошибка подключения: {ex.Message}");
            }

            return false;
        }

        private async Task ListenToPartner()
        {
            try
            {
                while (_client != null && _client.Connected && _clientReader != null)
                {
                    string line = await _clientReader.ReadLineAsync();
                    if (line == null) break;

                    if (line.StartsWith("MSG:"))
                    {
                        OnMessageReceived?.Invoke(line.Substring(4));
                    }
                }
            }
            catch { }
        }
        
        public async Task SendMsg(string text)
        {
            string packet = $"MSG:{text}";
            if (_clientWriter != null && _client != null && _client.Connected)
            {
                await _clientWriter.WriteLineAsync(packet);
            }
            else if (_serverWriter != null)
            {
                await _serverWriter.WriteLineAsync(packet);
            }
        }
    }
}
