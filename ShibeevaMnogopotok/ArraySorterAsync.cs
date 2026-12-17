using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace ShibeevaMnogopotok
{
    public class SortResult
    {
        public int[] SortedArray { get; set; }
        public long Comparisons { get; set; }
        public double ElapsedMilliseconds { get; set; }
    }

    public class ArraySorterAsync
    {
        private long _totalComparisons;
        private readonly object _locker = new object();

        public long TotalComparisons => _totalComparisons;

        public int[] GenerateRandomArray(int size)
        {
            Random rand = new Random();
            int[] array = new int[size];
            for (int i = 0; i < size; i++) array[i] = rand.Next(1000);
            return array;
        }

        public async Task<SortResult> BubbleSortAsync(int[] array, IProgress<int> progress, CancellationToken token)
        {
            return await Task.Run(() =>
            {
                int[] arr = (int[])array.Clone();
                long comparisons = 0;
                var watch = Stopwatch.StartNew();
                int totalSteps = Math.Max(1, arr.Length - 1);

                for (int i = 0; i < arr.Length - 1; i++)
                {
                    token.ThrowIfCancellationRequested();
                    for (int j = 0; j < arr.Length - 1 - i; j++)
                    {
                        comparisons++;
                        if (arr[j] > arr[j + 1])
                        {
                            int temp = arr[j]; arr[j] = arr[j + 1]; arr[j + 1] = temp;
                        }
                    }

                    if (i % 10 == 0)
                        progress?.Report((i + 1) * 100 / totalSteps);
                }
                watch.Stop();
                progress?.Report(100);

                lock (_locker) { _totalComparisons += comparisons; }
                return new SortResult { SortedArray = arr, Comparisons = comparisons, ElapsedMilliseconds = watch.Elapsed.TotalMilliseconds };
            }, token);
        }

        public async Task<SortResult> QuickSortAsync(int[] array, IProgress<int> progress, CancellationToken token)
        {
            return await Task.Run(() =>
            {
                int[] arr = (int[])array.Clone();
                long comparisons = 0;
                var watch = Stopwatch.StartNew();
                int completed = 0;

                void Sort(int left, int right)
                {
                    token.ThrowIfCancellationRequested();
                    if (left >= right) { if (left == right) completed++; return; }

                    int pivot = arr[right];
                    int i = left - 1;
                    for (int j = left; j < right; j++)
                    {
                        comparisons++;
                        if (arr[j] < pivot)
                        {
                            i++;
                            int temp = arr[i]; arr[i] = arr[j]; arr[j] = temp;
                        }
                    }
                    int temp1 = arr[i + 1]; arr[i + 1] = arr[right]; arr[right] = temp1;
                    int pivotIndex = i + 1;

                    completed++;
                    if (completed % 50 == 0)
                        progress?.Report(Math.Min(99, completed * 100 / arr.Length));

                    Sort(left, pivotIndex - 1);
                    Sort(pivotIndex + 1, right);
                }

                Sort(0, arr.Length - 1);
                watch.Stop();
                progress?.Report(100);

                lock (_locker) { _totalComparisons += comparisons; }
                return new SortResult { SortedArray = arr, Comparisons = comparisons, ElapsedMilliseconds = watch.Elapsed.TotalMilliseconds };
            }, token);
        }

        public async Task<SortResult> InsertionSortAsync(int[] array, IProgress<int> progress, CancellationToken token)
        {
            return await Task.Run(() =>
            {
                int[] arr = (int[])array.Clone();
                long comparisons = 0;
                var watch = Stopwatch.StartNew();
                int totalSteps = Math.Max(1, arr.Length - 1);

                for (int i = 1; i < arr.Length; i++)
                {
                    token.ThrowIfCancellationRequested();
                    int key = arr[i];
                    int j = i - 1;
                    while (j >= 0 && arr[j] > key)
                    {
                        comparisons++;
                        arr[j + 1] = arr[j];
                        j--;
                    }
                    comparisons++;
                    arr[j + 1] = key;

                    if (i % 100 == 0)
                        progress?.Report(i * 100 / totalSteps);
                }
                watch.Stop();
                progress?.Report(100);

                lock (_locker) { _totalComparisons += comparisons; }
                return new SortResult { SortedArray = arr, Comparisons = comparisons, ElapsedMilliseconds = watch.Elapsed.TotalMilliseconds };
            }, token);
        }

        public async Task<SortResult> CocktailSortAsync(int[] array, IProgress<int> progress, CancellationToken token)
        {
            return await Task.Run(() =>
            {
                int[] arr = (int[])array.Clone();
                long comparisons = 0;
                var watch = Stopwatch.StartNew();
                int left = 0, right = arr.Length - 1;
                int totalSteps = Math.Max(1, (arr.Length + 1) / 2);
                int currentStep = 0;

                while (left < right)
                {
                    token.ThrowIfCancellationRequested();
                    bool swapped = false;
                    for (int j = left; j < right; j++)
                    {
                        comparisons++;
                        if (arr[j] > arr[j + 1])
                        {
                            int temp = arr[j]; arr[j] = arr[j + 1]; arr[j + 1] = temp;
                            swapped = true;
                        }
                    }
                    if (!swapped) break;
                    right--;
                    swapped = false;
                    for (int j = right; j > left; j--)
                    {
                        comparisons++;
                        if (arr[j - 1] > arr[j])
                        {
                            int temp = arr[j]; arr[j] = arr[j - 1]; arr[j - 1] = temp;
                            swapped = true;
                        }
                    }
                    if (!swapped) break;
                    left++;

                    currentStep++;
                    if (currentStep % 10 == 0)
                        progress?.Report(Math.Min(99, currentStep * 100 / totalSteps));
                }
                watch.Stop();
                progress?.Report(100);

                lock (_locker) { _totalComparisons += comparisons; }
                return new SortResult { SortedArray = arr, Comparisons = comparisons, ElapsedMilliseconds = watch.Elapsed.TotalMilliseconds };
            }, token);
        }
    }
}