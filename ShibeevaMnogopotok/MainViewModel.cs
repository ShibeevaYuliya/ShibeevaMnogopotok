using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ShibeevaMnogopotok
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly ArraySorter _sorter;
        private readonly SynchronizationContext _uiContext;
        private CancellationTokenSource _cancellationTokenSource;

        private SemaphoreSlim _sortSemaphore;

        private int[] _originalArray;
        private int _runningShared;

        [ObservableProperty] private int _arraySize = 30000;
        [ObservableProperty] private string _originalArrayString;
        [ObservableProperty] private string _bubbleSortResult;
        [ObservableProperty] private string _quickSortResult;
        [ObservableProperty] private string _insertionSortResult;
        [ObservableProperty] private string _cocktailSortResult;
        [ObservableProperty] private string _totalComparisons = "Общее число сравнений: 0";
        [ObservableProperty] private bool _canGenerate = true;

        [ObservableProperty] private int _bubbleProgress;
        [ObservableProperty] private int _quickProgress;
        [ObservableProperty] private int _insertionProgress;
        [ObservableProperty] private int _cocktailProgress;

        [ObservableProperty] private int _maxThreads = 2;
        [ObservableProperty] private bool _canChangeThreadCount = true;

        [ObservableProperty] private bool _isSharedRunActive;

        public int[] ThreadOptions { get; } = new[] { 1, 2, 3, 4 };

        public MainViewModel()
        {
            _sorter = new ArraySorter();
            _uiContext = SynchronizationContext.Current ?? new SynchronizationContext();


            _sorter.BubbleSortCompleted += OnBubbleSortCompleted;
            _sorter.QuickSortCompleted += OnQuickSortCompleted;
            _sorter.InsertionSortCompleted += OnInsertionSortCompleted;
            _sorter.CocktailSortCompleted += OnCocktailSortCompleted;
            _sorter.ProgressChanged += OnProgressChanged;
        }

        [RelayCommand(CanExecute = nameof(CanGenerateArray))]
        private void GenerateArray()
        {
            _originalArray = _sorter.GenerateRandomArray(ArraySize);
            OriginalArrayString = "Исходный массив: " +
                string.Join(", ", _originalArray, 0, Math.Min(20, _originalArray.Length)) +
                (ArraySize > 20 ? "..." : "");

            BubbleSortResult = QuickSortResult = InsertionSortResult = CocktailSortResult = null;
            TotalComparisons = "Общее число сравнений: 0";
            BubbleProgress = QuickProgress = InsertionProgress = CocktailProgress = 0;

            NotifyAllCommands();
        }
        private bool CanGenerateArray() => CanGenerate;

        private bool CanSortShared() => _originalArray != null && !IsSharedRunActive;

        [RelayCommand(CanExecute = nameof(CanSortShared))]
        private void SortSharedArray()
        {
            if (_originalArray == null) return;

            IsSharedRunActive = true;
            CanGenerate = false;
            CanChangeThreadCount = false;

            _cancellationTokenSource = new CancellationTokenSource();
            var cts = _cancellationTokenSource;

            BubbleSortResult = QuickSortResult = InsertionSortResult = CocktailSortResult = "Сортируется...";
            BubbleProgress = QuickProgress = InsertionProgress = CocktailProgress = 0;

            int[] shared = _originalArray;

            NotifyAllCommands();
            Interlocked.Exchange(ref _runningShared, 4);

            var threads = new[]
            {
                new Thread(() => RunGuarded(() => _sorter.BubbleSort(shared, cts.Token), cts)) { IsBackground = true, Name = "BubbleThread" },
                new Thread(() => RunGuarded(() => _sorter.QuickSort(shared, cts.Token), cts)) { IsBackground = true, Name = "QuickThread" },
                new Thread(() => RunGuarded(() => _sorter.InsertionSort(shared, cts.Token), cts)) { IsBackground = true, Name = "InsertThread" },
                new Thread(() => RunGuarded(() => _sorter.CocktailSort(shared, cts.Token), cts)) { IsBackground = true, Name = "CocktailThread" },
            };

            foreach (var t in threads) t.Start();
        }

        private void RunGuarded(Action action, CancellationTokenSource cts)
        {
            try { action(); }
            catch (OperationCanceledException) { }
            catch (Exception ex) { _uiContext.Post(_ => TotalComparisons = "Ошибка: " + ex.Message, null); }
            finally
            {
                if (Interlocked.Decrement(ref _runningShared) == 0)
                {
                    _uiContext.Post(_ =>
                    {
                        IsSharedRunActive = false;
                        CanGenerate = true;
                        CanChangeThreadCount = true;

                        _cancellationTokenSource?.Dispose();
                        _cancellationTokenSource = null;

                        NotifyAllCommands();
                    }, null);
                }
            }
        }

        private bool CanSortBubble() => _originalArray != null && BubbleSortResult != "Сортируется..." &&
            !IsSharedRunActive && (_cancellationTokenSource == null || !_cancellationTokenSource.IsCancellationRequested);

        [RelayCommand(CanExecute = nameof(CanSortBubble))]
        private void BubbleSort()
        {
            BubbleProgress = 0;
            int[] arr = _sorter.CopyArray(_originalArray);
            StartSingleSort(t => _sorter.BubbleSort(arr, t), r => BubbleSortResult = r, BubbleSortCommand);
        }

        private bool CanSortQuick() => _originalArray != null && QuickSortResult != "Сортируется..." &&
            !IsSharedRunActive && (_cancellationTokenSource == null || !_cancellationTokenSource.IsCancellationRequested);

        [RelayCommand(CanExecute = nameof(CanSortQuick))]
        private void QuickSort()
        {
            QuickProgress = 0;
            int[] arr = _sorter.CopyArray(_originalArray);
            StartSingleSort(t => _sorter.QuickSort(arr, t), r => QuickSortResult = r, QuickSortCommand);
        }

        private bool CanSortInsertion() => _originalArray != null && InsertionSortResult != "Сортируется..." &&
            !IsSharedRunActive && (_cancellationTokenSource == null || !_cancellationTokenSource.IsCancellationRequested);

        [RelayCommand(CanExecute = nameof(CanSortInsertion))]
        private void InsertionSort()
        {
            InsertionProgress = 0;
            int[] arr = _sorter.CopyArray(_originalArray);
            StartSingleSort(t => _sorter.InsertionSort(arr, t), r => InsertionSortResult = r, InsertionSortCommand);
        }

        private bool CanSortCocktail() => _originalArray != null && CocktailSortResult != "Сортируется..." &&
            !IsSharedRunActive && (_cancellationTokenSource == null || !_cancellationTokenSource.IsCancellationRequested);

        [RelayCommand(CanExecute = nameof(CanSortCocktail))]
        private void CocktailSort()
        {
            CocktailProgress = 0;
            int[] arr = _sorter.CopyArray(_originalArray);
            StartSingleSort(t => _sorter.CocktailSort(arr, t), r => CocktailSortResult = r, CocktailSortCommand);
        }

        private void StartSingleSort(Action<CancellationToken> sortAction, Action<string> setResult, IRelayCommand command)
        {
            if (_cancellationTokenSource == null)
            {
                _cancellationTokenSource = new CancellationTokenSource();
                CanGenerate = false;
                CanChangeThreadCount = false;
                
                _sortSemaphore = new SemaphoreSlim(MaxThreads, MaxThreads);
            }

            var cts = _cancellationTokenSource;
            var semaphore = _sortSemaphore;

            Interlocked.Increment(ref _runningShared);
            setResult("Сортируется...");
            NotifyAllCommands();

            Task.Run(() =>
            {
                bool entered = false;
                try
                {
                    semaphore.Wait(cts.Token);
                    entered = true;
                    sortAction(cts.Token);
                }
                catch (OperationCanceledException) { _uiContext.Post(_ => { setResult("Сортировка отменена"); NotifyAllCommands(); }, null); }
                catch (Exception ex) { _uiContext.Post(_ => { setResult("Ошибка: " + ex.Message); NotifyAllCommands(); }, null); }
                finally
                {
                    if (entered) semaphore.Release();

                    if (Interlocked.Decrement(ref _runningShared) == 0)
                    {
                        _uiContext.Post(_ =>
                        {
                            _cancellationTokenSource?.Dispose();
                            _cancellationTokenSource = null;
                            _sortSemaphore?.Dispose();
                            _sortSemaphore = null;

                            CanGenerate = true;
                            CanChangeThreadCount = true;
                            NotifyAllCommands();
                        }, null);
                    }
                }
            });
        }

        private bool CanCancelAll() => _cancellationTokenSource != null && !_cancellationTokenSource.IsCancellationRequested;

        [RelayCommand(CanExecute = nameof(CanCancelAll))]
        private void CancelAll()
        {
            _cancellationTokenSource?.Cancel();
            NotifyAllCommands();
        }

        private void OnBubbleSortCompleted(int[] sorted, long cmp, double ms) =>
            _uiContext.Post(_ => { BubbleSortResult = $"Пузырьковая: {FormatArray(sorted)}, время: {ms:F2} мс, сравнений: {cmp}"; UpdateTotal(); BubbleSortCommand.NotifyCanExecuteChanged(); }, null);

        private void OnQuickSortCompleted(int[] sorted, long cmp, double ms) =>
            _uiContext.Post(_ => { QuickSortResult = $"Быстрая: {FormatArray(sorted)}, время: {ms:F2} мс, сравнений: {cmp}"; UpdateTotal(); QuickSortCommand.NotifyCanExecuteChanged(); }, null);

        private void OnInsertionSortCompleted(int[] sorted, long cmp, double ms) =>
            _uiContext.Post(_ => { InsertionSortResult = $"Вставками: {FormatArray(sorted)}, время: {ms:F2} мс, сравнений: {cmp}"; UpdateTotal(); InsertionSortCommand.NotifyCanExecuteChanged(); }, null);

        private void OnCocktailSortCompleted(int[] sorted, long cmp, double ms) =>
            _uiContext.Post(_ => { CocktailSortResult = $"Шейкерная: {FormatArray(sorted)}, время: {ms:F2} мс, сравнений: {cmp}"; UpdateTotal(); CocktailSortCommand.NotifyCanExecuteChanged(); }, null);

        private void OnProgressChanged(string name, int progress) =>
            _uiContext.Post(_ =>
            {
                switch (name)
                {
                    case "Bubble": BubbleProgress = progress; break;
                    case "Quick": QuickProgress = progress; break;
                    case "Insertion": InsertionProgress = progress; break;
                    case "Cocktail": CocktailProgress = progress; break;
                }
            }, null);

        private void UpdateTotal() => TotalComparisons = $"Общее число сравнений: {_sorter.TotalComparisons}";

        private string FormatArray(int[] arr) =>
            arr.Length <= 10 ? string.Join(", ", arr) : string.Join(", ", arr, 0, 5) + "...";

        private void NotifyAllCommands()
        {
            GenerateArrayCommand.NotifyCanExecuteChanged();
            BubbleSortCommand.NotifyCanExecuteChanged();
            QuickSortCommand.NotifyCanExecuteChanged();
            InsertionSortCommand.NotifyCanExecuteChanged();
            CocktailSortCommand.NotifyCanExecuteChanged();
            CancelAllCommand.NotifyCanExecuteChanged();
            SortSharedArrayCommand.NotifyCanExecuteChanged();
        }
    }
}