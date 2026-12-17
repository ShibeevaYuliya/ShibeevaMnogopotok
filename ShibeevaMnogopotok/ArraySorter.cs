using System;
using System.Threading;

namespace ShibeevaMnogopotok
{
    public class ArraySorter
    {
        private long _totalComparisons;
        private readonly object _locker = new object();

        private readonly object _arrayLock = new object();

        public delegate void SortCompletedHandler(int[] sortedArray, long comparisons, double elapsedMilliseconds);
        public event SortCompletedHandler BubbleSortCompleted;
        public event SortCompletedHandler QuickSortCompleted;
        public event SortCompletedHandler InsertionSortCompleted;
        public event SortCompletedHandler CocktailSortCompleted;
        public event Action<string, int> ProgressChanged;

        public long TotalComparisons => _totalComparisons;

        public int[] GenerateRandomArray(int size)
        {
            Random rand = new Random();
            int[] a = new int[size];
            for (int i = 0; i < size; i++) a[i] = rand.Next(1000);
            return a;
        }

        public int[] CopyArray(int[] source)
        {
            var copy = new int[source.Length];
            Array.Copy(source, copy, source.Length);
            return copy;
        }

        private void ReportProgress(string sortName, int progress)
        {
            ProgressChanged?.Invoke(sortName, Math.Max(0, Math.Min(100, progress)));
        }

        public void BubbleSort(int[] array, CancellationToken token)
        {
            long comparisons = 0;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            ReportProgress("Bubble", 0);

            int totalSteps = Math.Max(1, array.Length - 1);
            int batch = 0;

            for (int i = 0; i < array.Length - 1; i++)
            {
                token.ThrowIfCancellationRequested();

                Monitor.Enter(_arrayLock);
                try
                {
                    for (int j = 0; j < array.Length - 1 - i; j++)
                    {
                        comparisons++;
                        if (array[j] > array[j + 1])
                        {
                            int t = array[j];
                            array[j] = array[j + 1];
                            array[j + 1] = t;
                        }
                    }
                }
                finally
                {
                    Monitor.Exit(_arrayLock);
                }

                if ((++batch & 15) == 0)
                {
                    token.ThrowIfCancellationRequested();
                    Thread.Yield();
                }

                int progress = (i + 1) * 100 / totalSteps;
                ReportProgress("Bubble", progress);
            }

            watch.Stop();
            lock (_locker) _totalComparisons += comparisons;
            ReportProgress("Bubble", 100);
            BubbleSortCompleted?.Invoke(CopyArray(array), comparisons, watch.Elapsed.TotalMilliseconds);
        }

        public void QuickSort(int[] array, CancellationToken token)
        {
            long comparisons = 0;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            int completed = 0;
            ReportProgress("Quick", 0);

            QuickSortRecursive(array, 0, array.Length - 1, ref comparisons, ref completed, token);
            watch.Stop();

            lock (_locker) _totalComparisons += comparisons;
            ReportProgress("Quick", 100);
            QuickSortCompleted?.Invoke(CopyArray(array), comparisons, watch.Elapsed.TotalMilliseconds);
        }

        private void QuickSortRecursive(int[] arr, int left, int right,
                                        ref long comparisons, ref int completed, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (left >= right)
            {
                if (left == right) { completed++; ReportProgress("Quick", Math.Min(99, completed * 100 / arr.Length)); }
                return;
            }

            int pivotIndex = Partition(arr, left, right, ref comparisons, token);
            completed++;
            ReportProgress("Quick", Math.Min(99, completed * 100 / arr.Length));

            QuickSortRecursive(arr, left, pivotIndex - 1, ref comparisons, ref completed, token);
            QuickSortRecursive(arr, pivotIndex + 1, right, ref comparisons, ref completed, token);
        }

        private int Partition(int[] arr, int left, int right, ref long comparisons, CancellationToken token)
        {
            int pivot;
            lock (_arrayLock) pivot = arr[right];

            int i = left - 1;

            lock (_arrayLock)
            {
                for (int j = left; j < right; j++)
                {
                    comparisons++;
                    if (arr[j] < pivot)
                    {
                        i++;
                        int t = arr[i]; arr[i] = arr[j]; arr[j] = t;
                    }
                }
                int t1 = arr[i + 1]; arr[i + 1] = arr[right]; arr[right] = t1;
            }

            if ((comparisons & 1023) == 0) token.ThrowIfCancellationRequested();
            return i + 1;
        }

        public void InsertionSort(int[] array, CancellationToken token)
        {
            long comparisons = 0;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            ReportProgress("Insertion", 0);

            int totalSteps = Math.Max(1, array.Length - 1);

            for (int i = 1; i < array.Length; i++)
            {
                token.ThrowIfCancellationRequested();

                lock (_arrayLock)
                {
                    int key = array[i];
                    int j = i - 1;
                    while (j >= 0 && array[j] > key)
                    {
                        comparisons++;
                        array[j + 1] = array[j];
                        j--;
                    }
                    comparisons++;
                    array[j + 1] = key;
                }

                if ((i & 63) == 0) Thread.Yield();

                int progress = i * 100 / totalSteps;
                ReportProgress("Insertion", progress);
            }

            watch.Stop();
            lock (_locker) _totalComparisons += comparisons;
            ReportProgress("Insertion", 100);
            InsertionSortCompleted?.Invoke(CopyArray(array), comparisons, watch.Elapsed.TotalMilliseconds);
        }

        public void CocktailSort(int[] array, CancellationToken token)
        {
            long comparisons = 0;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            int left = 0, right = array.Length - 1;
            int totalSteps = Math.Max(1, (array.Length + 1) / 2);
            int currentStep = 0;
            ReportProgress("Cocktail", 0);

            while (left < right)
            {
                token.ThrowIfCancellationRequested();
                bool swapped = false;

                lock (_arrayLock)
                {
                    for (int j = left; j < right; j++)
                    {
                        comparisons++;
                        if (array[j] > array[j + 1])
                        {
                            int t = array[j]; array[j] = array[j + 1]; array[j + 1] = t;
                            swapped = true;
                        }
                    }
                }
                if (!swapped) break;
                right--;

                bool swapped2 = false;
                lock (_arrayLock)
                {
                    for (int j = right; j > left; j--)
                    {
                        comparisons++;
                        if (array[j - 1] > array[j])
                        {
                            int t = array[j]; array[j] = array[j - 1]; array[j - 1] = t;
                            swapped2 = true;
                        }
                    }
                }
                if (!swapped2) break;
                left++;

                currentStep++;
                ReportProgress("Cocktail", Math.Min(99, currentStep * 100 / totalSteps));
                Thread.Yield();
            }

            watch.Stop();
            lock (_locker) _totalComparisons += comparisons;
            ReportProgress("Cocktail", 100);
            CocktailSortCompleted?.Invoke(CopyArray(array), comparisons, watch.Elapsed.TotalMilliseconds);
        }
    }
}