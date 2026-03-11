using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace RaskroiProvodov
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void CalculateButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 1. Парсинг ввода
                var availableStockList = ParseInput(StockInput.Text);
                var requiredPiecesList = ParseInput(RequiredInput.Text);

                // Превращаем в "плоские" списки (например, 2*3м -> [3.0, 3.0])
                List<double> stocks = availableStockList.SelectMany(x => Enumerable.Repeat(x.Length, x.Count)).OrderByDescending(x => x).ToList();
                List<double> demands = requiredPiecesList.SelectMany(x => Enumerable.Repeat(x.Length, x.Count)).OrderByDescending(x => x).ToList();

                List<ResultModel> results = new List<ResultModel>();
                List<double> failedToCut = new List<double>();

                // 2. Основной цикл алгоритма
                foreach (var piece in demands)
                {
                    bool isPlaced = false;

                    // Сначала пытаемся положить в уже начатый хлыст (где меньше всего останется места)
                    var bestExistingBin = results
                        .Where(r => r.CurrentFree >= piece)
                        .OrderBy(r => r.CurrentFree)
                        .FirstOrDefault();

                    if (bestExistingBin != null)
                    {
                        bestExistingBin.AddPiece(piece);
                        isPlaced = true;
                    }
                    else
                    {
                        // Если в начатые не влезло, берем новый хлыст из запаса
                        // Ищем минимальный по длине подходящий хлыст в запасе (чтобы экономить длинные)
                        var bestNewStockIndex = stocks
                            .Select((len, idx) => new { len, idx })
                            .Where(x => x.len >= piece)
                            .OrderBy(x => x.len)
                            .FirstOrDefault();

                        if (bestNewStockIndex != null)
                        {
                            var newBin = new ResultModel(bestNewStockIndex.len);
                            newBin.AddPiece(piece);
                            results.Add(newBin);
                            stocks.RemoveAt(bestNewStockIndex.idx);
                            isPlaced = true;
                        }
                    }

                    if (!isPlaced) failedToCut.Add(piece);
                }

                // 3. Вывод
                UpdateUI(results, stocks, failedToCut);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка! Убедитесь, что формат: Кол-во * Длина (например, 5*1,2)\n\n" + ex.Message);
            }
        }

        private List<(int Count, double Length)> ParseInput(string text)
        {
            var result = new List<(int, double)>();
            var lines = text.Split(new[] { '\n', '\r', ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                var cleanLine = line.Trim();
                if (string.IsNullOrEmpty(cleanLine)) continue;

                var parts = cleanLine.Split('*');
                if (parts.Length == 2)
                {
                    int count = int.Parse(parts[0].Trim());
                    double len = double.Parse(parts[1].Trim().Replace(".", ","));
                    result.Add((count, len));
                }
            }
            return result;
        }

        private void UpdateUI(List<ResultModel> results, List<double> unusedStocks, List<double> failed)
        {
            ResultsListBox.Items.Clear();
            int counter = 1;
            foreach (var res in results)
            {
                res.Header = $"ХЛЫСТ №{counter++} (исходная длина: {res.TotalLength}м)";
                ResultsListBox.Items.Add(res);
            }

            double totalWaste = results.Sum(r => r.CurrentFree);
            string summary = $"--- ОТЧЕТ ---\n" +
                             $"Использовано хлыстов: {results.Count} шт.\n" +
                             $"Общий остаток (обрезки): {Math.Round(totalWaste, 2)} м.\n" +
                             $"Целых в запасе осталось: {unusedStocks.Count} шт.";

            if (failed.Any())
                summary += $"\n\n⚠️ НЕ ХВАТИЛО МАТЕРИАЛА:\n{string.Join("; ", failed)} м.";

            SummaryText.Text = summary;
        }
    }

    public class ResultModel
    {
        public string Header { get; set; }
        public double TotalLength { get; }
        public List<double> Pieces { get; } = new List<double>();
        public double CurrentFree { get; private set; }

        public ResultModel(double length)
        {
            TotalLength = length > 0 ? length : 1;
            CurrentFree = TotalLength;
        }

        public void AddPiece(double p)
        {
            Pieces.Add(p);
            CurrentFree = Math.Round(CurrentFree - p, 2);
        }

        public string DetailList => "Состав: " + string.Join(" + ", Pieces) + " м.";
        public string RemainderText => $"Остаток: {CurrentFree} м.";
        public double FillPercent => Math.Max(0, ((TotalLength - CurrentFree) / TotalLength) * 100);
        public string FillPercentDisplay => $"Заполнено: {Math.Round(FillPercent, 1)}%";
    }
}