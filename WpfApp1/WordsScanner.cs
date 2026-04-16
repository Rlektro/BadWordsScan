using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace WpfApp1 
{
    internal class WordsScanner
    {
        private readonly string[] whitelist = { ".txt", ".log", ".csv", ".xml", ".json", ".md", ".ini", ".cfg" };
        private readonly char[] symbols = new char[] { ' ', ',', '.', '!', '?', ';', ':', '\t', '"', '«', '»' };
        //values
        private List<string> _badWords;
        private string _path;
        private (int, string) _countFiles;
        private ScanResult _results;
        //status
        public event Action<ScanStatus> StatusChanged;
        private ScanStatus _status;
        //log
        public event Action<string> LogMessage;
        private readonly object _logLock = new object();
        //stop/pause/progress
        private CancellationTokenSource cts;
        private bool _isPaused;
        private int _progress;
        public event Action<int> ProgressChanged;
        //time
        public readonly Time time;
        public WordsScanner()
        {
            _progress = 0;
            _badWords = new List<string>();
            _path = null;
            _countFiles = (0, "");
            _results = null;
            _status = ScanStatus.Created;
            _isPaused = false;
            time = new Time();
        }
        internal List<string> BadWords
        {
            set
            {
                if (value == null)
                    throw new ArgumentNullException(nameof(value));

                // Удаляем пустые строки и дубликаты, и преобразуем в нижний регистр
                _badWords = value
                    .Where(w => !string.IsNullOrWhiteSpace(w))
                    .Select(w => w.ToLower())
                    .Distinct()
                    .ToList();
                OnLogMessage($"У нас есть запрещенные слова");
                // Сортируем для более эффективного поиска
                _badWords.Sort();
            }
            get { return _badWords; }
        }
        internal string Path
        {
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Путь не может быть пустым или null");
                if (!Directory.Exists(value))
                    throw new ArgumentException("Папка несуществует");
                try
                {
                    if (Directory.GetFileSystemEntries(value).Length == 0)
                        throw new ArgumentException("Папка пустая");
                }
                catch (UnauthorizedAccessException)
                {
                    throw new ArgumentException("Папка недоступна");
                }
                _path = value;
                OnLogMessage($"У нас есть путь: \"{_path}\"");
            }
            get { return _path; }
        }
        internal async Task<int> GetCountFiles()
        {
            if (string.IsNullOrEmpty(_path) || !Directory.Exists(_path))
            {
                throw new InvalidOperationException("Путь не указан");
            }
            if (_countFiles.Item2 == _path)
            {
                return _countFiles.Item1;
            }
            else
            {
                OnLogMessage($"Считаем кол-во файлов!");
                _countFiles.Item1 = await CountFilesInDirectory(new DirectoryInfo(_path)).ConfigureAwait(false);
                _countFiles.Item2 = _path;
                OnLogMessage($"Насчитано {_countFiles.Item1} файла!");
                return _countFiles.Item1;
            }
        }
        internal ScanResult Results
        {
            get { return _results; }
        }
        public ScanStatus Status
        {
            private set
            {
                _status = value;
                StatusChanged.Invoke(value);
            }
            get
            {
                return _status;
            }
        }
        public int Progress
        {
            private set
            {
                _progress = value;
                ProgressChanged.Invoke(value);
            }
            get
            {
                return _progress;
            }
        }
        public void SetBadWordsFromFile(string filePath)
        {
            OnLogMessage($"Загружаются запрещенные слова по пути \"{filePath}\"!  ");
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentNullException("filename");
            try
            {
                var badWords = new List<string>();
                foreach (var line in File.ReadLines(filePath))
                {
                    var lineWords = line.Split(symbols, StringSplitOptions.RemoveEmptyEntries).ToList();
                    badWords.AddRange(lineWords);
                }
                BadWords = badWords;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Ошибка при загрузке файла: {ex.Message}");
            }
        }
        public void SetBadWords(string text)
        {
            if (string.IsNullOrEmpty(text))
                throw new ArgumentNullException("text");
            BadWords = text.Split(symbols, StringSplitOptions.RemoveEmptyEntries).ToList();
        }
        public async Task StartScanAsync()
        {
            if (_status == ScanStatus.Running||_status == ScanStatus.Paused)
            {
                throw new InvalidOperationException("Процесс уже запущен");
            }
            if (BadWords.Count == 0)
            {
                Status = ScanStatus.Failed;
                throw new InvalidOperationException("Нет списка запрещенных слов");
            }
            if (_path == null)
            {
                Status = ScanStatus.Failed;
                throw new InvalidOperationException("Путь не указан");
            }
            if (_countFiles.Item1 == 0)
            {
                throw new InvalidOperationException("В этой директории нет ни одного файла");
            }
            OnLogMessage($"Сканирование по пути \"{_path}\" началось!  ");
            time.Start();
            Status = ScanStatus.Running;
            cts = new CancellationTokenSource();
            _isPaused = false;
            _results = new ScanResult()
            {
                Path = _path,
                WordCount = 0,
                FileCount = 0,
                TopWords = new Dictionary<string, int>(),
                Files = new List<ScanResultEntry>(),
                CountFileChecked = 0,
                Time = TimeSpan.Zero.ToString()
            };
            _progress = 0;
            var directory = new DirectoryInfo(_path);
            try
            {
                _results.CountFileChecked = await ProcessDirectory(directory, cts.Token).ConfigureAwait(false);
                time.Stop();
                if (Progress == _countFiles.Item1)
                {
                    _results.Time = time.GetTime();
                    OnLogMessage("Сканирование успешно закончилось!");
                    Status = ScanStatus.Completed;
                }
                else
                {
                    OnLogMessage("Сканирование завершилось некоректно!");
                    Status = ScanStatus.Failed;
                }
            }
            catch (OperationCanceledException)
            {
                time.Stop();
                Status = ScanStatus.Failed;
                OnLogMessage("Сканирование было отменено!");
            }
        }

        // Event for logging

        private void OnLogMessage(string message)
        {
            lock (_logLock)
            {
                LogMessage?.Invoke(message);
            }
        }
        private async Task<int> ProcessDirectory(DirectoryInfo directory, CancellationToken token)
        {
            int countFileChecked = 0;
            try
            {
                List<Task<ScanResultEntry>> fileTasks = new List<Task<ScanResultEntry>>();
                List<Task<int>> dirTasks = new List<Task<int>>();

                foreach (var file in directory.GetFiles())
                {
                    if (cts.IsCancellationRequested)
                        token.ThrowIfCancellationRequested();
                    while (_isPaused)
                    {
                        await Task.Delay(100, cts.Token).ConfigureAwait(false);
                    }
                    if(whitelist.Contains(file.Extension.ToLower()))
                        fileTasks.Add(ProcessFile(file, token));
                    Progress++;
                }
                foreach (var subDir in directory.GetDirectories())
                {
                    if (cts.IsCancellationRequested)
                        token.ThrowIfCancellationRequested();
                    while (_isPaused)
                    {
                        await Task.Delay(100, cts.Token).ConfigureAwait(false);
                    }
                    dirTasks.Add(ProcessDirectory(subDir, token));
                }
                countFileChecked = (await Task.WhenAll(dirTasks).ConfigureAwait(false)).Sum();
                var files = await Task.WhenAll(fileTasks).ConfigureAwait(false);
                countFileChecked += files.Count();//TODO: Возможно нужен lock
                var filesResults = files.Where(r => r != null);
                lock (_results)
                {
                    _results.Files.AddRange(filesResults);
                }
            }
            catch (UnauthorizedAccessException)
            {
                // Skip inaccessible directories
            }
            catch (OperationCanceledException)
            {
                return 0;
            }
            catch (Exception ex)
            {
                OnLogMessage($"Ошибка при оброботке директории \"{directory.FullName}\": {ex.Message}");
                return 0;
            }
            return countFileChecked;
        }
        private async Task<ScanResultEntry> ProcessFile(FileInfo file, CancellationToken token)
        {
            try
            {
                var entry = new ScanResultEntry
                {
                    FilePath = file.FullName,
                    FileSize = file.Length,
                    FoundWords = new List<string>(),
                    WordCount = 0
                };
                using (var stream = file.OpenRead())
                using (var reader = new StreamReader(stream))
                {
                    
                    string line;
                    while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) != null)
                    {
                        if (cts.IsCancellationRequested)
                            token.ThrowIfCancellationRequested();
                        while (_isPaused)
                        {
                            await Task.Delay(100, cts.Token).ConfigureAwait(false);
                        }
                        var words = line.Split(symbols,
                                      StringSplitOptions.RemoveEmptyEntries);

                        foreach (var word in words)
                        {
                            var lowerWord = word.ToLower();
                            if (_badWords.Contains(lowerWord))
                            {
                                if (!entry.FoundWords.Contains(lowerWord))
                                {
                                    entry.FoundWords.Add(lowerWord);
                                }

                                lock (_results)
                                {
                                    if (!_results.TopWords.ContainsKey(lowerWord))
                                    {
                                        _results.TopWords.Add(lowerWord, 1);
                                    }
                                    else
                                    {
                                        _results.TopWords[lowerWord]++;
                                    }
                                    _results.WordCount++;
                                }
                                entry.WordCount++;
                            }
                        }
                    }
                }
                if (entry.FoundWords.Count > 0)
                {
                    lock (_results)
                    {
                        _results.FileCount++;

                    }
                    return entry;
                }
                else { return null; }
            }
            catch (UnauthorizedAccessException)
            {
                // Skip inaccessible directories
            }
            catch (OperationCanceledException)
            {
                return null;
            }
            catch (Exception ex)
            {
                OnLogMessage($"Ошибка при оброботке файла \"{file.FullName}\": {ex.Message}");
            }
            return null;
        }
        private async Task<int> CountFilesInDirectory(DirectoryInfo directory)
        {

            List<Task<int>> tasks = new List<Task<int>>();
            int count = 0;
            try
            {
                //count += directory.GetFiles().Count(file => whitelist.Contains(file.Extension.ToLower()));TODO: Можно считать только сканируемые файлы
                count += directory.GetFiles().Length;
                foreach (var subDir in directory.GetDirectories())
                {
                    tasks.Add(CountFilesInDirectory(subDir));
                }
                count += (await Task.WhenAll(tasks).ConfigureAwait(false)).Sum();
            }
            catch (UnauthorizedAccessException)
            {
                // Пропускаем недоступные директории
            }
            return count;
        }
        public void PauseScan()
        {
            if (Status == ScanStatus.Running)
            {
                _isPaused = true;
                Status = ScanStatus.Paused;
                time.Stop();
                OnLogMessage($"Процесс приостановленн!");
            }
        }
        public void ResumeScan()
        {
            if (Status == ScanStatus.Paused)
            {
                _isPaused = false;
                Status = ScanStatus.Running;
                time.Resume();
                OnLogMessage($"Процесс возобновлен!");
            }


        }
        public void StopScan()
        {
            if (Status == ScanStatus.Running|| Status == ScanStatus.Paused)
            {
                cts?.Cancel();
                Status = ScanStatus.Failed;
                time.Stop();
            }
        }
        public void SaveResult(string path)
        {
            OnLogMessage($"Идет сохранение результата!");
            OnLogMessage(path);
            path += $"\\scan_result_{DateTime.Now.ToString("yyyyMMddHHmmss")}.txt";
            OnLogMessage(path);
        
            using (FileStream fs = new FileStream(path, FileMode.CreateNew))
            using (StreamWriter sw = new StreamWriter(fs))
            {
                sw.WriteLine($"Путь сканирования: {_results.Path}");
                sw.WriteLine($"Найдено файлов: {_results.FileCount}");
                sw.WriteLine($"Время сканирования: {_results.Time}");
                sw.WriteLine($"Общее кол-во найденных слов: {_results.WordCount}");
                sw.WriteLine($"Кол-во файлов с найденными словами: {_results.Files.Count}");
                sw.WriteLine("\nТоп запрещенных слов:");
                foreach (var word in _results.TopWords.OrderByDescending(w => w.Value))
                {
                    sw.WriteLine($"- {word.Key}: {word.Value} раз");
                }
        
                sw.WriteLine("\nСписок файлов с найденными словами:");
                foreach (var file in _results.Files)
                {
                    sw.WriteLine($"\nФайл: {file.FilePath}");
                    sw.WriteLine($"Размер: {file.FileSize} байт");
                    sw.WriteLine($"Количество найденных слов: {file.WordCount}");
                    sw.WriteLine("Найденные слова:");
                    foreach (var word in file.FoundWords)
                    {
                        sw.WriteLine($"- {word}");
                    }
                }
            }
            OnLogMessage($"Результат сохранен!");
        }
        internal class ScanResult
        {
            public string Time { get; set; }
            public string Path { get; set; }
            public int WordCount { get; set; }
            public int FileCount { get; set; }
            public Dictionary<string, int> TopWords { get; set; }
            public List<ScanResultEntry> Files { get; set; }
            public int CountFileChecked { get; set; }
        }
        internal class ScanResultEntry
        {
            public string FilePath { get; set; }
            public long FileSize { get; set; }
            public List<string> FoundWords { get; set; }
            public int WordCount { get; set; }
        }

    }
    public class Time
    {
        private DispatcherTimer _timer;
        private Stopwatch _sw;
        public event Action<string> TimeChanged;

        public Time()
        {
            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(100);
            _timer.Tick += Tick;
        }
        private void Tick(object sender, EventArgs e)
        {
            TimeChanged.Invoke(_sw.Elapsed.ToString(@"hh\:mm\:ss\.ff"));
        }

        public string GetTime()
        {
            return _sw.Elapsed.ToString(@"hh\:mm\:ss\.ff");
        } 
        public void Start()
        {
            _timer.Start();
            _sw = Stopwatch.StartNew();
        }
        public void Stop()
        {
            _timer.Stop();
            _sw.Stop();
        }
        public void Resume()
        {
            _timer.Start();
            _sw.Start();
        }
    }
    public enum ScanStatus
    {
        Created = 0,
        Running = 1,
        Paused = 2,
        Completed = 3,
        Failed = 4,
        Save = 5

    }
}
