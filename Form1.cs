using System;
using System.Drawing;
using System.Windows.Forms;

namespace TZ6
{
    public partial class Form1 : Form
    {
        private readonly Random _random = new Random();
        private Button btnPlay = null!;
        private Label lblResult = null!;
        private readonly System.Windows.Forms.Timer _animTimer = new System.Windows.Forms.Timer();
        private int _ticks;
        private int _finalNumber;

        public Form1()
        {
            InitializeComponent();
            SetupCustomUI();
        }

        private void SetupCustomUI()
        {
            this.Text = "Рулетка ПК";
            this.Size = new Size(360, 250);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.FormClosing += Form1_FormClosing;

            lblResult = new Label
            {
                Text = "Нажми на кнопку, чтобы испытать удачу...",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(300, 60),
                Location = new Point(22, 20)
            };

            btnPlay = new Button
            {
                Text = "Испытать удачу",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Size = new Size(200, 55),
                Location = new Point(72, 100),
                Cursor = Cursors.Hand
            };
            btnPlay.Click += btnPlay_Click;

            _animTimer.Tick += AnimTimer_Tick;

            this.Controls.Add(lblResult);
            this.Controls.Add(btnPlay);
        }

        private void btnPlay_Click(object? sender, EventArgs e)
        {
            btnPlay.Enabled = false;
            btnPlay.Text = "Крутим...";

            _finalNumber = _random.Next(1, 11);
            _ticks = 0;

            _animTimer.Interval = 40;
            _animTimer.Start();
        }

        private void AnimTimer_Tick(object? sender, EventArgs e)
        {
            _ticks++;

            if (_ticks < 18)
            {
                int fakeNumber = _random.Next(1, 11);
                lblResult.ForeColor = Color.DarkOrange;
                lblResult.Font = new Font("Segoe UI", 24, FontStyle.Bold);
                lblResult.Text = fakeNumber.ToString();

                if (_ticks > 10)
                {
                    _animTimer.Interval += 35;
                }
            }
            else
            {
                _animTimer.Stop();
                lblResult.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                btnPlay.Enabled = true;
                btnPlay.Text = "Испытать удачу";

                ShowResult(_finalNumber);
            }
        }

        private void ShowResult(int number)
        {
            if (number % 2 == 0)
            {
                // ЧЁТНОЕ — ПРОИГРЫШ
                lblResult.ForeColor = Color.Red;
                lblResult.Text = $"Выпало чётное число: {number}";

                MessageBox.Show(
                    "Не повезло! Попробуйте снова.\nЗакрываю программу...",
                    "Проигрыш",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );

                Environment.Exit(0);
            }
            else
            {
                // НЕЧЁТНОЕ — ВЫИГРЫШ
                lblResult.ForeColor = Color.Green;
                lblResult.Text = $"Выпало нечётное число: {number}";

                MessageBox.Show(
                    $"Выпало число {number}! Тебе повезло! Продолжай.",
                    "Победа",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            e.Cancel = true;

            MessageBox.Show(
                "ОШИБКА: Закрытие запрещено! Играй дальше!",
                "Доступ запрещён",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning
            );
        }
    }
}
