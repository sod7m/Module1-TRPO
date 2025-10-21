using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Mudule1
{
    public partial class Form1 : Form
    {
        private int[,] matrix;
        private int rowsNoZero;
        private int maxRepeated;
        private object lockObj = new object();
        private Semaphore sem = new Semaphore(0, 2);

        public Form1()
        {
            InitializeComponent();
            txtMatrix.Text = "1 2 3\r\n0 4 5\r\n6 7 8\r\n2 9 2";
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            listLogs.Items.Clear();
            lblResult.Text = "Результати:";

            if (!ParseMatrix())
            {
                MessageBox.Show("Помилка вводу матриці!");
                return;
            }

            btnStart.Enabled = false;
            rowsNoZero = 0;
            maxRepeated = int.MinValue;
            sem = new Semaphore(0, 2);

            Thread t1 = new Thread(CountRowsNoZero);
            Thread t2 = new Thread(FindMaxRepeated);
            Thread t3 = new Thread(ShowResults);

            t1.Start();
            t2.Start();
            t3.Start();
        }

        private bool ParseMatrix()
        {
            try
            {
                string[] lines = txtMatrix.Text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                int rows = lines.Length;
                int cols = lines[0].Split(' ').Length;

                matrix = new int[rows, cols];

                for (int i = 0; i < rows; i++)
                {
                    string[] nums = lines[i].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    for (int j = 0; j < cols; j++)
                    {
                        matrix[i, j] = int.Parse(nums[j]);
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void CountRowsNoZero()
        {
            AddLog("Потік 1: Запуск...");
            Thread.Sleep(300);

            int count = 0;
            for (int i = 0; i < matrix.GetLength(0); i++)
            {
                bool hasZero = false;
                for (int j = 0; j < matrix.GetLength(1); j++)
                {
                    if (matrix[i, j] == 0)
                    {
                        hasZero = true;
                        break;
                    }
                }
                if (!hasZero) count++;
            }

            lock (lockObj)
            {
                rowsNoZero = count;
            }

            AddLog($"Потік 1: Знайдено {count} рядків без нулів");
            sem.Release();
        }

        private void FindMaxRepeated()
        {
            AddLog("Потік 2: Запуск...");
            Thread.Sleep(400);

            Dictionary<int, int> freq = new Dictionary<int, int>();

            for (int i = 0; i < matrix.GetLength(0); i++)
            {
                for (int j = 0; j < matrix.GetLength(1); j++)
                {
                    int val = matrix[i, j];
                    if (freq.ContainsKey(val))
                        freq[val]++;
                    else
                        freq[val] = 1;
                }
            }

            int max = int.MinValue;
            bool found = false;

            foreach (var item in freq)
            {
                if (item.Value > 1 && item.Key > max)
                {
                    max = item.Key;
                    found = true;
                }
            }

            lock (lockObj)
            {
                if (found)
                    maxRepeated = max;
            }

            AddLog(found ? $"Потік 2: Макс повторюване: {max}" : "Потік 2: Немає повторюваних");
            sem.Release();
        }

        private void ShowResults()
        {
            AddLog("Потік 3: Очікування...");

            sem.WaitOne();
            sem.WaitOne();

            lock (lockObj)
            {
                string result = $"Результати:\nРядків без нулів: {rowsNoZero}\n";
                if (maxRepeated != int.MinValue)
                    result += $"Макс повторюване: {maxRepeated}";
                else
                    result += "Повторюваних немає";

                SetResult(result);
            }

            AddLog("Потік 3: Завершено");
            EnableButton();
        }

        private void AddLog(string msg)
        {
            if (listLogs.InvokeRequired)
            {
                listLogs.Invoke(new Action(() => listLogs.Items.Add(msg)));
            }
            else
            {
                listLogs.Items.Add(msg);
            }
        }

        private void SetResult(string text)
        {
            if (lblResult.InvokeRequired)
            {
                lblResult.Invoke(new Action(() => lblResult.Text = text));
            }
            else
            {
                lblResult.Text = text;
            }
        }

        private void EnableButton()
        {
            if (btnStart.InvokeRequired)
            {
                btnStart.Invoke(new Action(() => btnStart.Enabled = true));
            }
            else
            {
                btnStart.Enabled = true;
            }
        }
    }
}