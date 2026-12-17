using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ShibeevaMnogopotok
{
    public partial class MainViewModelAsync : ObservableObject
    {
        private readonly ArraySorterAsync _sorter;
        private int[] _originalArray;

        private CancellationTokenSource _cts;

        [ObservableProperty] private int _arraySize = 1000;
        [ObservableProperty] private string _originalArrayString;
        [ObservableProperty] private string _bubbleSortResult;
        [ObservableProperty] private string _quickSortResult;
        [ObservableProperty] private string _insertionSortResult;
        [ObservableProperty] private string _cocktailSortResult;
        [ObservableProperty] private string _totalComparisons = "Общее число сравнений: 0";

        [ObservableProperty] private int _bubbleProgress;
        [ObservableProperty] private int _quickProgress;
        [ObservableProperty] private int _insertionProgress;
        [ObservableProperty] private int _cocktailProgress;

        public IAsyncRelayCommand GenerateArrayCommand { get; }
        public IAsyncRelayCommand BubbleSortCommand { get; }
        public IAsyncRelayCommand QuickSortCommand { get; }
        public IAsyncRelayCommand InsertionSortCommand { get; }
        public IAsyncRelayCommand CocktailSortCommand { get; }
        public IAsyncRelayCommand CancelAllCommand { get; }

        public MainViewModelAsync()
        {
            _sorter = new ArraySorterAsync();

            GenerateArrayCommand = new AsyncRelayCommand(GenerateArrayAsync, CanGenerateArray);
            BubbleSortCommand = new AsyncRelayCommand(BubbleSortAsync, CanSortBubble);
            QuickSortCommand = new AsyncRelayCommand(QuickSortAsync, CanSortQuick);
            InsertionSortCommand = new AsyncRelayCommand(InsertionSortAsync, CanSortInsertion);
            CocktailSortCommand = new AsyncRelayCommand(CocktailSortAsync, CanSortCocktail);
            CancelAllCommand = new AsyncRelayCommand(CancelAllAsync, CanCancelAll);
        }

        private bool CanGenerateArray() => !GenerateArrayCommand.IsRunning;
        private bool CanSortBubble() => _originalArray != null && !BubbleSortCommand.IsRunning;
        private bool CanSortQuick() => _originalArray != null && !QuickSortCommand.IsRunning;
        private bool CanSortInsertion() => _originalArray != null && !InsertionSortCommand.IsRunning;
        private bool CanSortCocktail() => _originalArray != null && !CocktailSortCommand.IsRunning;
        private bool CanCancelAll() => _cts != null && !_cts.IsCancellationRequested;

        private async Task GenerateArrayAsync()
        {
            await Task.Delay(100);
            _originalArray = _sorter.GenerateRandomArray(ArraySize);

            OriginalArrayString = "Исходный массив: " +
                string.Join(", ", _originalArray, 0, Math.Min(20, _originalArray.Length)) +
                (ArraySize > 20 ? "..." : "");

            BubbleSortResult = QuickSortResult = InsertionSortResult = CocktailSortResult = null;
            TotalComparisons = "Общее число сравнений: 0";
            BubbleProgress = QuickProgress = InsertionProgress = CocktailProgress = 0;

            BubbleSortCommand.NotifyCanExecuteChanged();
            QuickSortCommand.NotifyCanExecuteChanged();
            InsertionSortCommand.NotifyCanExecuteChanged();
            CocktailSortCommand.NotifyCanExecuteChanged();
        }

        private void EnsureCtsCreated()
        {
            if (_cts == null || _cts.IsCancellationRequested)
            {
                _cts?.Dispose();
                _cts = new CancellationTokenSource();
            }
        }

        private async Task BubbleSortAsync()
        {
            EnsureCtsCreated();
            CancelAllCommand.NotifyCanExecuteChanged();

            BubbleSortResult = "Сортируется...";
            BubbleProgress = 0;
            var progress = new Progress<int>(p => BubbleProgress = p);

            try
            {
                var result = await _sorter.BubbleSortAsync(_originalArray, progress, _cts.Token);
                BubbleSortResult = $"Пузырьковая: {FormatArray(result.SortedArray)}, время: {result.ElapsedMilliseconds:F2} мс, сравнений: {result.Comparisons}";
                UpdateTotalComparisons();
            }
            catch (OperationCanceledException)
            {
                BubbleSortResult = "Сортировка отменена";
            }
            finally
            {
                CheckIfAllFinished();
            }
        }

        private async Task QuickSortAsync()
        {
            EnsureCtsCreated();
            CancelAllCommand.NotifyCanExecuteChanged();

            QuickSortResult = "Сортируется...";
            QuickProgress = 0;
            var progress = new Progress<int>(p => QuickProgress = p);

            try
            {
                var result = await _sorter.QuickSortAsync(_originalArray, progress, _cts.Token);
                QuickSortResult = $"Быстрая: {FormatArray(result.SortedArray)}, время: {result.ElapsedMilliseconds:F2} мс, сравнений: {result.Comparisons}";
                UpdateTotalComparisons();
            }
            catch (OperationCanceledException)
            {
                QuickSortResult = "Сортировка отменена";
            }
            finally
            {
                CheckIfAllFinished();
            }
        }

        private async Task InsertionSortAsync()
        {
            EnsureCtsCreated();
            CancelAllCommand.NotifyCanExecuteChanged();

            InsertionSortResult = "Сортируется...";
            InsertionProgress = 0;
            var progress = new Progress<int>(p => InsertionProgress = p);

            try
            {
                var result = await _sorter.InsertionSortAsync(_originalArray, progress, _cts.Token);
                InsertionSortResult = $"Вставками: {FormatArray(result.SortedArray)}, время: {result.ElapsedMilliseconds:F2} мс, сравнений: {result.Comparisons}";
                UpdateTotalComparisons();
            }
            catch (OperationCanceledException)
            {
                InsertionSortResult = "Сортировка отменена";
            }
            finally
            {
                CheckIfAllFinished();
            }
        }

        private async Task CocktailSortAsync()
        {
            EnsureCtsCreated();
            CancelAllCommand.NotifyCanExecuteChanged();

            CocktailSortResult = "Сортируется...";
            CocktailProgress = 0;
            var progress = new Progress<int>(p => CocktailProgress = p);

            try
            {
                var result = await _sorter.CocktailSortAsync(_originalArray, progress, _cts.Token);
                CocktailSortResult = $"Шейкерная: {FormatArray(result.SortedArray)}, время: {result.ElapsedMilliseconds:F2} мс, сравнений: {result.Comparisons}";
                UpdateTotalComparisons();
            }
            catch (OperationCanceledException)
            {
                CocktailSortResult = "Сортировка отменена";
            }
            finally
            {
                CheckIfAllFinished();
            }
        }

        private async Task CancelAllAsync()
        {
            _cts?.Cancel();
            await Task.Delay(50);
            CancelAllCommand.NotifyCanExecuteChanged();
        }

        private void CheckIfAllFinished()
        {
            if (!BubbleSortCommand.IsRunning && !QuickSortCommand.IsRunning &&
                !InsertionSortCommand.IsRunning && !CocktailSortCommand.IsRunning)
            {
                if (_cts != null && !_cts.IsCancellationRequested)
                {
                    _cts.Dispose();
                    _cts = null;
                }
            }
            CancelAllCommand.NotifyCanExecuteChanged();
        }

        private void UpdateTotalComparisons() => TotalComparisons = $"Общее число сравнений: {_sorter.TotalComparisons}";

        private string FormatArray(int[] arr)
        {
            if (arr == null || arr.Length == 0) return "пусто";
            if (arr.Length <= 10)
                return string.Join(", ", arr);
            else
                return string.Join(", ", arr, 0, 5) + "...";
        }
    }
}