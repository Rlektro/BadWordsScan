using Microsoft.Win32;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Media;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using WinForms = System.Windows.Forms;

namespace WpfApp1
{
    internal class ApplicationViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        public void OnPropertyChanged([CallerMemberName] string prop = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
        }
        private readonly WordsScanner ws;




        private string consoleText;
        private string statusOutput;
        private Brush directoryPathStatusOutput;
        private Brush badWordsStatusOutput;
        private int countFiles;
        private int progresValue;

        private string textCountWords;
        private string textCountFiles;
        private string textCountBadFiles;
        private string textWorkTime;
        public ApplicationViewModel()
        {
            ws = new WordsScanner();
            consoleText = "Добро пожаловать, это программа для поиска указанных слов в папке";
            statusOutput = "Ждет запуска";
            directoryPathStatusOutput = Brushes.Red;
            badWordsStatusOutput = Brushes.Red;
            countFiles = 0;
            progresValue = 0;
            ws.StatusChanged += OnWriteStatus;
            ws.LogMessage += OnWriteLog;
            ws.ProgressChanged += OnProgressChanged;
            ws.time.TimeChanged += OnTimeChanged;
        }
        private void OnWriteStatus(ScanStatus ss)
        {
            switch (ss)
            {
                case ScanStatus.Created:
                    StatusOutput = "Ждет запуска";
                    break;
                case ScanStatus.Running:
                    StatusOutput = "Выполняется";
                    break;
                case ScanStatus.Paused:
                    StatusOutput = "Приостановлено";
                    break;
                case ScanStatus.Completed:
                    StatusOutput = "Завершено";
                    break;
                case ScanStatus.Failed:
                    StatusOutput = "Остановленно";
                    break;
                default:
                    StatusOutput = "Неизвестно";
                    break;
            }
        }
        private void OnWriteLog(string message)
        {
            ConsoleText += "\n";
            ConsoleText += message;
        }
        private void OnWriteExeptionLog(string message)
        {
            ConsoleText += $"\nERROR: {message}";
        }
        private void OnProgressChanged(int prog)
        {
            Progress = prog;
        }
        private void OnTimeChanged(string time)
        {
            TextWorkTime = time;
        }
        public string ConsoleText
        {
            get { return consoleText; }
            set
            {
                consoleText = value;
                OnPropertyChanged("ConsoleText");
            }
        }
        public string StatusOutput
        {
            get { return statusOutput; }
            set
            {
                statusOutput = value;
                OnPropertyChanged("StatusOutput");
            }
        }

        public Brush DirectoryScanPathReady
        {
            get { return directoryPathStatusOutput; }
            set
            {
                directoryPathStatusOutput = value;
                OnPropertyChanged("DirectoryScanPathReady");
            }
        }
        public Brush BadWordsReady
        {
            get { return badWordsStatusOutput; }
            set
            {
                badWordsStatusOutput = value;
                OnPropertyChanged("BadWordsReady");

            }
        }
        public int CountFiles
        {
            get { return countFiles; }
            set
            {
                countFiles = value;
                OnPropertyChanged("CountFiles");
            }
        }
        public int Progress
        {
            get { return progresValue; }
            set
            {
                progresValue = value;
                OnPropertyChanged("Progress");
            }

        }

        public string TextCountWords
        {
            get { return textCountWords; }
            set
            {
                textCountWords = value;
                OnPropertyChanged("TextCountWords");
            }

        }

        public string TextCountFiles
        {
            get { return textCountFiles; }
            set
            {
                textCountFiles = value;
                OnPropertyChanged("TextCountFiles");
            }

        }

        public string TextCountBadFiles
        {
            get { return textCountBadFiles; }
            set
            {
                textCountBadFiles = value;
                OnPropertyChanged("TextCountBadFiles");
            }

        }

        public string TextWorkTime
        {
            get { return textWorkTime; }
            set
            {
                textWorkTime = value;
                OnPropertyChanged("TextWorkTime");
            }

        }

        private RelayCommand bwUploadFileCommand;

        public RelayCommand BWUploadFileCommand
        {
            get
            {
                return bwUploadFileCommand ??
                    (bwUploadFileCommand = new RelayCommand(async obj =>
                    {
                        try
                        {
                            OpenFileDialog openFileDialog = new OpenFileDialog
                            {
                                DefaultExt = ".txt",
                                Filter = "Text documents (.txt)|*.txt"
                            };
                            if (openFileDialog.ShowDialog() == true)
                            {
                                await Task.Run(()=>ws.SetBadWordsFromFile(openFileDialog.FileName));
                                BadWordsReady = Brushes.Green;
                                return;
                            }
                        }
                        catch (Exception ex)
                        {
                            OnWriteExeptionLog(ex.Message);
                        }
                        if (ws.BadWords == null || ws.BadWords.Count == 0)
                            BadWordsReady = Brushes.Red;
                    }));
            }
        }
        private RelayCommand bwWriteCommand;

        public RelayCommand BWWriteCommand
        {
            get
            {
                return bwWriteCommand ??
                    (bwWriteCommand = new RelayCommand(obj =>
                    {
                        try
                        {
                            string BadWords = Microsoft.VisualBasic.Interaction.InputBox("Введите текст:");
                            ws.SetBadWords(BadWords);
                            BadWordsReady = Brushes.Green;
                            return;
                        }
                        catch (Exception ex)
                        {
                            OnWriteExeptionLog($"{ex.Message}");
                        }
                        if(ws.BadWords == null || ws.BadWords.Count == 0)
                            BadWordsReady = Brushes.Red;
                    }));
            }
        }
        private RelayCommand selectDirectoryCommand;

        public RelayCommand SelectDirectoryCommand
        {
            get
            {
                return selectDirectoryCommand ??
                    (selectDirectoryCommand = new RelayCommand( obj =>
                    {
                        try
                        {
                            WinForms.FolderBrowserDialog dialog = new WinForms.FolderBrowserDialog();
                            if (dialog.ShowDialog() == WinForms.DialogResult.OK)
                            {
                                ws.Path = dialog.SelectedPath;
                                DirectoryScanPathReady = Brushes.Green;
                                return;
                            }
                        }
                        catch (Exception ex)
                        {
                            OnWriteExeptionLog(ex.Message);
                        }
                        if(ws.Path==null)
                            DirectoryScanPathReady = Brushes.Red;
                    }));
            }
        }
        private RelayCommand countFilesCommand;

        public RelayCommand CountFilesCommand
        {
            get
            {
                return countFilesCommand ??
                    (countFilesCommand = new RelayCommand(async obj =>
                    {
                        await Task.Run(async() =>
                        {
                            try
                            {
                                if (ws.Status == ScanStatus.Save||ws.Status == ScanStatus.Paused || ws.Status == ScanStatus.Running)
                                {
                                    OnWriteLog("Программа занята другим процессом, нет результата");
                                    return;
                                }
                                CountFiles = await ws.GetCountFiles();
                            }
                            catch (Exception ex)
                            {
                                OnWriteExeptionLog(ex.Message);
                            }
                        });
                    }));
            }
        }
        private RelayCommand saveResultCommand;

        public RelayCommand SaveResultCommand
        {
            get
            {
                return saveResultCommand ??
                    (saveResultCommand = new RelayCommand(async obj =>
                    {
                        try
                        {
                            if(ws.Status == ScanStatus.Completed)
                            {
                                WinForms.FolderBrowserDialog dialog = new WinForms.FolderBrowserDialog();
                                if (dialog.ShowDialog() == WinForms.DialogResult.OK)
                                {
                                    await Task.Run(()=>ws.SaveResult(dialog.SelectedPath));
                                    return;
                                }
                            }
                            OnWriteLog("Не удалось сохранить результат!");
                        }
                        catch (Exception ex)
                        {
                            OnWriteLog("Не удалось сохранить результат!");
                            OnWriteExeptionLog(ex.Message);
                        }
                    }));
            }
        }
        private RelayCommand startCommand;

        public RelayCommand StartCommand
        {
            get
            {
                return startCommand ??
                    (startCommand = new RelayCommand(obj =>
                    {
                        if (ws.Status == ScanStatus.Running || ws.Status == ScanStatus.Paused)
                        {
                            OnWriteLog("Процесс уже запущен");
                            return;
                        }
                        Task.Run(async() =>
                        {
                            try
                            {
                                TextCountBadFiles = string.Empty;
                                TextCountFiles = string.Empty;
                                TextCountWords = string.Empty;
                                TextWorkTime = TimeSpan.Zero.ToString();
                                CountFiles = await ws.GetCountFiles();
                                await ws.StartScanAsync();
                                TextCountBadFiles = ws.Results.FileCount.ToString();
                                TextCountFiles = ws.Results.CountFileChecked.ToString();
                                TextCountWords = ws.Results.WordCount.ToString();
                                TextWorkTime = ws.Results.Time.ToString();
                            }
                            catch (Exception ex)
                            {
                                OnWriteExeptionLog(ex.Message);
                            }
                        });
                    }));
            }
        }
        private RelayCommand stopCommand;

        public RelayCommand StopCommand
        {
            get
            {
                return stopCommand ??
                    (stopCommand = new RelayCommand(obj =>
                    {
                        if (ws.Status == ScanStatus.Running || ws.Status == ScanStatus.Paused)
                            ws.StopScan();
                    }));
            }
        }
        private RelayCommand resumeCommand;

        public RelayCommand ResumeCommand
        {
            get
            {
                return resumeCommand ??
                    (resumeCommand = new RelayCommand( obj =>
                    {
                        if (ws.Status == ScanStatus.Paused)
                            ws.ResumeScan();
                    }));
            }
        }
        private RelayCommand pauseCommand;

        public RelayCommand PauseCommand
        {
            get
            {
                return pauseCommand ??
                    (pauseCommand = new RelayCommand( obj =>
                    {
                        if (ws.Status == ScanStatus.Running)
                            ws.PauseScan();
                    }));
            }
        }
    }
}
