using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace WpfApp1
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly NetworkNode _network = new NetworkNode();
        private readonly Censor _censor = new Censor();

        public ObservableCollection<ChatMessage> Messages { get; } = new ObservableCollection<ChatMessage>();

        private int _myPort = 5000;
        public int MyPort { get => _myPort; set { _myPort = value; OnPropertyChanged(); } }

        private string _mySecretPassword = "0228";
        public string MySecretPassword { get => _mySecretPassword; set { _mySecretPassword = value; OnPropertyChanged(); } }

        private string _partnerIp = "127.0.0.1";
        public string PartnerIp { get => _partnerIp; set { _partnerIp = value; OnPropertyChanged(); } }

        private int _partnerPort = 5001;
        public int PartnerPort { get => _partnerPort; set { _partnerPort = value; OnPropertyChanged(); } }
        
        private string _serverStatusText = "Сервер: остановлен";
        public string ServerStatusText { get => _serverStatusText; set { _serverStatusText = value; OnPropertyChanged(); } }

        private string _attackStatusText = "Атака: ожидание запуска";
        public string AttackStatusText { get => _attackStatusText; set { _attackStatusText = value; OnPropertyChanged(); } }

        private string _bruteForceCounterText = "Текущий пароль: —";
        public string BruteForceCounterText { get => _bruteForceCounterText; set { _bruteForceCounterText = value; OnPropertyChanged(); } }

        private bool _isChatUnlocked;
        public bool IsChatUnlocked { get => _isChatUnlocked; set { _isChatUnlocked = value; OnPropertyChanged(); } }

        private bool _isBusy;
        public bool IsBusy { get => _isBusy; set { _isBusy = value; OnPropertyChanged(); } }

        private string _currentMessageText = string.Empty;
        public string CurrentMessageText { get => _currentMessageText; set { _currentMessageText = value; OnPropertyChanged(); } }

        public ICommand StartServerCommand { get; }
        public ICommand HackChatCommand { get; }
        public ICommand SendMessageCommand { get; }

        public MainViewModel()
        {
            _network.OnStatusChanged += status =>
            {
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (status.StartsWith("Ошибка подключения") || status.StartsWith("Подключение") || status.StartsWith("Сервер закрыл"))
                    {
                        AttackStatusText = $"Атака: {status}";
                    }
                    else
                    {
                        ServerStatusText = $"Сервер: {status}";
                    }
                }));
            };

            _network.OnMessageReceived += rawMsg =>
            {
                string cleanMsg = _censor.Filter(rawMsg);
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    Messages.Add(new ChatMessage
                    {
                        Sender = "Партнёр",
                        Text = cleanMsg,
                        IsMine = false
                    });
                }));
            };

            StartServerCommand = new RelayCommand(_ =>
            {
                string pass = MySecretPassword;
                int port = MyPort;
                Task.Run(() => _network.StartServer(port, pass));
            });

            HackChatCommand = new RelayCommand(async _ =>
            {
                if (IsBusy) return;
                await StartBruteForce();
            });

            SendMessageCommand = new RelayCommand(async _ => await SendMessage());
        }

        private async Task StartBruteForce()
        {
            IsBusy = true;
            AttackStatusText = "Атака: начат взлом партнёра...";
            BruteForceCounterText = "Текущий пароль: запуск...";

            var dictionary = Enumerable.Range(0, 10000).Select(i => i.ToString("D4"));

            string ip = PartnerIp;
            int port = PartnerPort;

            bool success = await Task.Run(() => _network.BruteForcePartner(ip, port, dictionary, currentGuess =>
            {
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    BruteForceCounterText = $"Текущий пароль: {currentGuess}";
                }));
            }));

            IsBusy = false;

            if (success)
            {
                IsChatUnlocked = true;
                AttackStatusText = "Атака: УСПЕХ! Пароль партнёра взломан, чат открыт.";
            }
            else if (!AttackStatusText.Contains("Ошибка"))
            {
                AttackStatusText = "Атака: не удалось подобрать пароль из словаря.";
            }
        }

        private async Task SendMessage()
        {
            if (!IsChatUnlocked || string.IsNullOrWhiteSpace(CurrentMessageText)) return;

            string textToSend = CurrentMessageText.Trim();
            CurrentMessageText = string.Empty;

            await _network.SendMsg(textToSend);

            Messages.Add(new ChatMessage
            {
                Sender = "Вы",
                Text = _censor.Filter(textToSend),
                IsMine = true
            });
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action<object> _execute;
        private readonly Func<object, bool> _canExecute;

        public RelayCommand(Action<object> execute, Func<object, bool> canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter) => _canExecute == null || _canExecute(parameter);
        public void Execute(object parameter) => _execute(parameter);

        public event EventHandler CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }
    }
}
