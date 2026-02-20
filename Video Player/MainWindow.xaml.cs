using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Video_Player
{
    public partial class MainWindow : Window
    {
        private DispatcherTimer timer;
        private DispatcherTimer hideControlsTimer;
        private bool isPlaying = false;
        private bool isDraggingSlider = false;
        private bool wasPlayingBeforeSeek = false;
        private List<SubtitleEntry> subtitles = new List<SubtitleEntry>();
        private bool subtitlesEnabled = true;
        private double previousVolume = 0.5;
        private bool isFullscreen = false;
        private WindowState previousWindowState;
        private WindowStyle previousWindowStyle;
        private bool isMouseOverControls = false;

        public MainWindow()
        {
            InitializeComponent();
            InitializeTimer();
            SetupDragDrop();
            mediaPlayer.Volume = 0.5;
        }

        private void InitializeTimer()
        {
            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(100);
            timer.Tick += Timer_Tick;

            // Auto-hide controls timer
            hideControlsTimer = new DispatcherTimer();
            hideControlsTimer.Interval = TimeSpan.FromSeconds(3);
            hideControlsTimer.Tick += HideControlsTimer_Tick;
        }

        private void HideControlsTimer_Tick(object sender, EventArgs e)
        {
            if (isFullscreen && !isMouseOverControls)
            {
                controlsOverlay.Visibility = Visibility.Collapsed;
                titleBarOverlay.Visibility = Visibility.Collapsed;
                Mouse.OverrideCursor = Cursors.None;
            }
            hideControlsTimer.Stop();
        }

        private void SetupDragDrop()
        {
            this.AllowDrop = true;
            this.DragEnter += MainWindow_DragEnter;
            this.DragLeave += MainWindow_DragLeave;
            this.Drop += MainWindow_Drop;
        }

        private void MainWindow_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                dropZone.Visibility = Visibility.Visible;
                e.Effects = DragDropEffects.Copy;
            }
        }

        private void MainWindow_DragLeave(object sender, DragEventArgs e)
        {
            dropZone.Visibility = Visibility.Collapsed;
        }

        private void MainWindow_Drop(object sender, DragEventArgs e)
        {
            dropZone.Visibility = Visibility.Collapsed;

            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files.Length > 0)
                {
                    string file = files[0];
                    string extension = Path.GetExtension(file).ToLower();

                    if (IsVideoFile(extension))
                    {
                        LoadVideo(file);
                    }
                    else if (extension == ".srt")
                    {
                        LoadSubtitleFile(file);
                    }
                }
            }
        }

        private bool IsVideoFile(string extension)
        {
            string[] videoExtensions = { ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm" };
            return videoExtensions.Contains(extension);
        }

        // Title Bar Event Handlers
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                // Double-click to maximize/restore
                if (e.ClickCount == 2)
                {
                    MaximizeWindow_Click(sender, e);
                }
                else
                {
                    try
                    {
                        this.DragMove();
                    }
                    catch { }
                }
            }
        }

        private void TitleBar_MouseEnter(object sender, MouseEventArgs e)
        {
            isMouseOverControls = true;
            if (isFullscreen)
            {
                hideControlsTimer.Stop();
            }
        }

        private void TitleBar_MouseLeave(object sender, MouseEventArgs e)
        {
            isMouseOverControls = false;
            if (isFullscreen)
            {
                hideControlsTimer.Stop();
                hideControlsTimer.Start();
            }
        }

        private void MinimizeWindow_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void MaximizeWindow_Click(object sender, RoutedEventArgs e)
        {
            if (this.WindowState == WindowState.Maximized)
            {
                this.WindowState = WindowState.Normal;
                maximizeButton.Content = "🗖";
            }
            else
            {
                this.WindowState = WindowState.Maximized;
                maximizeButton.Content = "🗗";
            }
        }

        private void CloseWindow_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        // Keyboard Shortcuts Handler
        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Space:
                    PlayPause_Click(null, null);
                    e.Handled = true;
                    break;

                case Key.Right:
                    // Skip forward 5 seconds
                    if (mediaPlayer.NaturalDuration.HasTimeSpan)
                    {
                        var newPosition = mediaPlayer.Position + TimeSpan.FromSeconds(5);
                        if (newPosition < mediaPlayer.NaturalDuration.TimeSpan)
                        {
                            mediaPlayer.Position = newPosition;
                        }
                        else
                        {
                            mediaPlayer.Position = mediaPlayer.NaturalDuration.TimeSpan;
                        }
                    }
                    e.Handled = true;
                    break;

                case Key.Left:
                    // Skip backward 5 seconds
                    if (mediaPlayer.NaturalDuration.HasTimeSpan)
                    {
                        var newPosition = mediaPlayer.Position - TimeSpan.FromSeconds(5);
                        if (newPosition < TimeSpan.Zero)
                            newPosition = TimeSpan.Zero;
                        mediaPlayer.Position = newPosition;
                    }
                    e.Handled = true;
                    break;

                case Key.Up:
                    // Increase volume by 5%
                    if (mediaPlayer.Volume < 1.0)
                    {
                        mediaPlayer.Volume = Math.Min(1.0, mediaPlayer.Volume + 0.05);
                        volumeSlider.Value = mediaPlayer.Volume;
                    }
                    e.Handled = true;
                    break;

                case Key.Down:
                    // Decrease volume by 5%
                    if (mediaPlayer.Volume > 0)
                    {
                        mediaPlayer.Volume = Math.Max(0, mediaPlayer.Volume - 0.05);
                        volumeSlider.Value = mediaPlayer.Volume;
                    }
                    e.Handled = true;
                    break;

                case Key.F:
                    ToggleFullscreen();
                    e.Handled = true;
                    break;

                case Key.S:
                    ToggleSubtitles_Click(null, null);
                    e.Handled = true;
                    break;

                case Key.M:
                    ToggleMute();
                    e.Handled = true;
                    break;

                case Key.Escape:
                    if (isFullscreen)
                    {
                        ToggleFullscreen();
                    }
                    e.Handled = true;
                    break;
            }
        }

        private void ToggleFullscreen()
        {
            if (!isFullscreen)
            {
                // Enter fullscreen
                previousWindowState = this.WindowState;
                previousWindowStyle = this.WindowStyle;

                this.WindowStyle = WindowStyle.None;
                this.WindowState = WindowState.Maximized;
                this.Topmost = true;

                // Show controls and title bar initially
                controlsOverlay.Visibility = Visibility.Visible;
                titleBarOverlay.Visibility = Visibility.Visible;

                // Start auto-hide timer
                hideControlsTimer.Stop();
                hideControlsTimer.Start();

                // Add mouse move handler for fullscreen
                this.MouseMove += Window_MouseMove;

                isFullscreen = true;
            }
            else
            {
                // Exit fullscreen
                this.WindowStyle = previousWindowStyle;
                this.WindowState = previousWindowState;
                this.Topmost = false;

                // Show both controls and title bar
                controlsOverlay.Visibility = Visibility.Visible;
                titleBarOverlay.Visibility = Visibility.Visible;
                Mouse.OverrideCursor = null;

                // Remove mouse move handler
                this.MouseMove -= Window_MouseMove;
                hideControlsTimer.Stop();

                isFullscreen = false;
            }
        }

        private void Window_MouseMove(object sender, MouseEventArgs e)
        {
            if (isFullscreen)
            {
                // Show controls and title bar when mouse moves
                controlsOverlay.Visibility = Visibility.Visible;
                titleBarOverlay.Visibility = Visibility.Visible;
                Mouse.OverrideCursor = null;

                // Restart hide timer (only if not over controls)
                if (!isMouseOverControls)
                {
                    hideControlsTimer.Stop();
                    hideControlsTimer.Start();
                }
            }
        }

        private void ToggleMute()
        {
            if (mediaPlayer.Volume > 0)
            {
                previousVolume = mediaPlayer.Volume;
                mediaPlayer.Volume = 0;
                volumeSlider.Value = 0;
            }
            else
            {
                mediaPlayer.Volume = previousVolume;
                volumeSlider.Value = previousVolume;
            }
        }

        private void ControlsOverlay_MouseEnter(object sender, MouseEventArgs e)
        {
            isMouseOverControls = true;
            if (isFullscreen)
            {
                hideControlsTimer.Stop();
            }
        }

        private void ControlsOverlay_MouseLeave(object sender, MouseEventArgs e)
        {
            isMouseOverControls = false;
            if (isFullscreen)
            {
                hideControlsTimer.Stop();
                hideControlsTimer.Start();
            }
        }

        private void ShowMenu_Click(object sender, RoutedEventArgs e)
        {
            menuPopup.Visibility = menuPopup.Visibility == Visibility.Visible
                ? Visibility.Collapsed
                : Visibility.Visible;
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (!isDraggingSlider && mediaPlayer.NaturalDuration.HasTimeSpan)
            {
                progressSlider.Value = mediaPlayer.Position.TotalSeconds;
                UpdateTimeDisplay();
                UpdateSubtitles();
            }
        }

        private void UpdateTimeDisplay()
        {
            if (mediaPlayer.NaturalDuration.HasTimeSpan)
            {
                TimeSpan current = mediaPlayer.Position;
                TimeSpan total = mediaPlayer.NaturalDuration.TimeSpan;
                timeDisplay.Text = $"{FormatTime(current)} / {FormatTime(total)}";
            }
        }

        private string FormatTime(TimeSpan time)
        {
            return time.TotalHours >= 1
                ? time.ToString(@"hh\:mm\:ss")
                : time.ToString(@"mm\:ss");
        }

        private void UpdateSubtitles()
        {
            if (!subtitlesEnabled || subtitles.Count == 0)
            {
                subtitleText.Visibility = Visibility.Collapsed;
                return;
            }

            TimeSpan currentTime = mediaPlayer.Position;
            var currentSubtitle = subtitles.FirstOrDefault(s =>
                currentTime >= s.StartTime && currentTime <= s.EndTime);

            if (currentSubtitle != null)
            {
                subtitleTextBlock.Text = currentSubtitle.Text;
                subtitleText.Visibility = Visibility.Visible;
            }
            else
            {
                subtitleText.Visibility = Visibility.Collapsed;
            }
        }

        private void MediaPlayer_MediaOpened(object sender, RoutedEventArgs e)
        {
            if (mediaPlayer.NaturalDuration.HasTimeSpan)
            {
                progressSlider.Maximum = mediaPlayer.NaturalDuration.TimeSpan.TotalSeconds;
                UpdateTimeDisplay();
            }
        }

        private void MediaPlayer_MediaEnded(object sender, RoutedEventArgs e)
        {
            isPlaying = false;
            playPauseButton.Content = "▶ Play";
            timer.Stop();
            mediaPlayer.Position = TimeSpan.Zero;
        }

        private void PlayPause_Click(object sender, RoutedEventArgs e)
        {
            if (mediaPlayer.Source == null)
            {
                OpenVideo_Click(sender, e);
                return;
            }

            if (isPlaying)
            {
                mediaPlayer.Pause();
                playPauseButton.Content = "▶ Play";
                timer.Stop();
            }
            else
            {
                mediaPlayer.Play();
                playPauseButton.Content = "⏸ Pause";
                timer.Start();
            }
            isPlaying = !isPlaying;
        }

        private void Stop_Click(object sender, RoutedEventArgs e)
        {
            mediaPlayer.Stop();
            mediaPlayer.Position = TimeSpan.Zero;
            isPlaying = false;
            playPauseButton.Content = "▶ Play";
            timer.Stop();
            UpdateTimeDisplay();
        }

        private void ProgressSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            // Update time display while dragging for visual feedback
            if (isDraggingSlider && mediaPlayer.NaturalDuration.HasTimeSpan)
            {
                TimeSpan previewTime = TimeSpan.FromSeconds(progressSlider.Value);
                TimeSpan total = mediaPlayer.NaturalDuration.TimeSpan;
                timeDisplay.Text = $"{FormatTime(previewTime)} / {FormatTime(total)}";
            }
        }

        private void ProgressSlider_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            isDraggingSlider = true;
            wasPlayingBeforeSeek = isPlaying;

            // Pause video immediately
            if (isPlaying)
            {
                mediaPlayer.Pause();
            }

            // If clicked on track (not thumb), jump to that position immediately
            if (e.OriginalSource is System.Windows.Shapes.Rectangle ||
                e.OriginalSource is System.Windows.Controls.Border)
            {
                Slider slider = (Slider)sender;
                Point position = e.GetPosition(slider);
                double newValue = (position.X / slider.ActualWidth) * slider.Maximum;

                slider.Value = newValue;

                if (mediaPlayer.NaturalDuration.HasTimeSpan)
                {
                    mediaPlayer.Position = TimeSpan.FromSeconds(newValue);
                }
            }
        }

        private void ProgressSlider_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            // While dragging, update position in real-time
            if (isDraggingSlider && e.LeftButton == MouseButtonState.Pressed)
            {
                Slider slider = (Slider)sender;
                Point position = e.GetPosition(slider);
                double newValue = Math.Max(0, Math.Min(slider.Maximum, (position.X / slider.ActualWidth) * slider.Maximum));

                slider.Value = newValue;

                if (mediaPlayer.NaturalDuration.HasTimeSpan)
                {
                    mediaPlayer.Position = TimeSpan.FromSeconds(newValue);
                }
            }
        }

        private void ProgressSlider_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (isDraggingSlider)
            {
                isDraggingSlider = false;

                // Final position update
                if (mediaPlayer.NaturalDuration.HasTimeSpan)
                {
                    mediaPlayer.Position = TimeSpan.FromSeconds(progressSlider.Value);
                }

                // Resume playing if it was playing before
                if (wasPlayingBeforeSeek)
                {
                    mediaPlayer.Play();
                }
            }
        }

        private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (mediaPlayer != null)
            {
                mediaPlayer.Volume = volumeSlider.Value;
            }
        }

        private void OpenVideo_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "Video Files|*.mp4;*.avi;*.mkv;*.mov;*.wmv;*.flv;*.webm|All Files|*.*",
                Title = "Select a Video File"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                LoadVideo(openFileDialog.FileName);
            }

            // Close menu popup if open
            menuPopup.Visibility = Visibility.Collapsed;
        }

        private void LoadVideo(string filePath)
        {
            try
            {
                mediaPlayer.Source = new Uri(filePath);
                this.Title = $"Video Player - {Path.GetFileName(filePath)}";
                titleText.Text = $"Video Player - {Path.GetFileName(filePath)}";

                // Auto-load subtitles if they exist
                string subtitlePath = Path.ChangeExtension(filePath, ".srt");
                if (File.Exists(subtitlePath))
                {
                    LoadSubtitleFile(subtitlePath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading video: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadSubtitles_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "Subtitle Files|*.srt|All Files|*.*",
                Title = "Select a Subtitle File"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                LoadSubtitleFile(openFileDialog.FileName);
            }

            // Close menu popup if open
            menuPopup.Visibility = Visibility.Collapsed;
        }

        private void LoadSubtitleFile(string filePath)
        {
            try
            {
                subtitles = SubtitleParser.ParseSRT(filePath);
                MessageBox.Show($"Loaded {subtitles.Count} subtitles successfully!",
                    "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading subtitles: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ToggleSubtitles_Click(object sender, RoutedEventArgs e)
        {
            subtitlesEnabled = !subtitlesEnabled;
            if (!subtitlesEnabled)
            {
                subtitleText.Visibility = Visibility.Collapsed;
            }

            // Close menu popup if open
            menuPopup.Visibility = Visibility.Collapsed;
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }

    // Subtitle data structure
    public class SubtitleEntry
    {
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Text { get; set; }
    }

    // Simple SRT subtitle parser
    public static class SubtitleParser
    {
        public static List<SubtitleEntry> ParseSRT(string filePath)
        {
            var subtitles = new List<SubtitleEntry>();
            var lines = File.ReadAllLines(filePath);

            for (int i = 0; i < lines.Length; i++)
            {
                // Look for sequence number
                if (int.TryParse(lines[i].Trim(), out _))
                {
                    if (i + 1 < lines.Length)
                    {
                        // Parse timestamp line
                        string timeLine = lines[i + 1];
                        if (timeLine.Contains("-->"))
                        {
                            var times = timeLine.Split(new[] { "-->" }, StringSplitOptions.None);
                            if (times.Length == 2)
                            {
                                var subtitle = new SubtitleEntry
                                {
                                    StartTime = ParseTime(times[0].Trim()),
                                    EndTime = ParseTime(times[1].Trim())
                                };

                                // Parse text lines
                                var textLines = new List<string>();
                                i += 2; // Move to text line
                                while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]))
                                {
                                    textLines.Add(lines[i]);
                                    i++;
                                }

                                subtitle.Text = string.Join("\n", textLines);
                                subtitles.Add(subtitle);
                            }
                        }
                    }
                }
            }

            return subtitles;
        }

        private static TimeSpan ParseTime(string timeString)
        {
            // Format: HH:MM:SS,mmm or HH:MM:SS.mmm
            timeString = timeString.Replace(',', '.');
            if (TimeSpan.TryParse(timeString, out TimeSpan result))
            {
                return result;
            }
            return TimeSpan.Zero;
        }
    }
}