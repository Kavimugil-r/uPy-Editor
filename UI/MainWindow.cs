using System;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32; 

public partial class MainWindow : Window
{
    private AmpyManager _ampy;
    private string _port = "COM3";
    private readonly System.Timers.Timer _healthTimer;
    private Label _statusLabel;
    private Label _portLabel;
    private FileExplorer _explorer;
    private TabControl _tabControl;
    private Button _connectButton;

    public MainWindow()
    {
        // InitializeComponent(); // This must be called first in WPF windows
        
        _statusLabel = new Label();
        _portLabel = new Label();
        _explorer = new FileExplorer();
        _tabControl = new TabControl();
        _connectButton = new Button();
        
        _ampy = new AmpyManager(_port);
        InitializeUI();
        
        _healthTimer = new System.Timers.Timer(1000);
        _healthTimer.Elapsed += (s, e) => Dispatcher.Invoke(HealthCheck);
        _healthTimer.Start();
    }

    private void InitializeUI()
    {
        Title = "MicroPython FileSystem Editor";
        Width = 1100;
        Height = 700;

        // Main layout
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Toolbar
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Main content
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Status bar
        Content = grid;

        // Toolbar
        var toolbar = new ToolBar();
        Grid.SetRow(toolbar, 0);
        grid.Children.Add(toolbar);

        // Port selection
        var portLabel = new Label { Content = "Port:" };
        var portCombo = new ComboBox { Width = 120, Margin = new Thickness(5, 0, 5, 0) };
        PopulatePorts(portCombo);
        portCombo.SelectionChanged += (s, e) => OnPortChanged(portCombo.SelectedItem as string);
        
        _connectButton = new Button { Content = "Connect" };
        _connectButton.Click += (s, e) => TryConnect(portCombo.SelectedItem as string);

        toolbar.Items.Add(portLabel);
        toolbar.Items.Add(portCombo);
        toolbar.Items.Add(_connectButton);

        // Toolbar buttons
        AddToolbarButton(toolbar, "Refresh", RefreshTree, "refresh.png");
        AddToolbarButton(toolbar, "Upload", UploadFile, "upload.png");
        AddToolbarButton(toolbar, "Download All", DownloadAll, "download.png");
        toolbar.Items.Add(new Separator());
        AddToolbarButton(toolbar, "New File", () => NewFileAt("/"), "new-file.png");
        AddToolbarButton(toolbar, "New Folder", () => NewFolderAt("/"), "new-folder.png");
        AddToolbarButton(toolbar, "Delete", DeleteSelected, "delete.png");
        toolbar.Items.Add(new Separator());
        AddToolbarButton(toolbar, "Save", SaveCurrent, "save.png");

        // Main content area
        var splitter = new GridSplitter
        {
            Width = 5,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var mainContent = new Grid();
        Grid.SetRow(mainContent, 1);
        grid.Children.Add(mainContent);

        mainContent.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });
        mainContent.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        mainContent.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // File explorer
        _explorer = new FileExplorer();
        Grid.SetColumn(_explorer, 0);
        mainContent.Children.Add(_explorer);

        // Splitter
        Grid.SetColumn(splitter, 1);
        mainContent.Children.Add(splitter);

        // Tab control for editors
        _tabControl = new TabControl();
        _tabControl.SelectionChanged += (s, e) => UpdateSaveButtonState();
        Grid.SetColumn(_tabControl, 2);
        mainContent.Children.Add(_tabControl);

        // Status bar
        var statusBar = new StatusBar();
        Grid.SetRow(statusBar, 2);
        grid.Children.Add(statusBar);

        _statusLabel = new Label { Content = "Disconnected" };
        _portLabel = new Label { Content = $"Port: {_port}" };
        statusBar.Items.Add(_statusLabel);
        statusBar.Items.Add(new Separator());
        statusBar.Items.Add(_portLabel);

        // Wire up events
        _explorer.OpenRequested += OpenPath;
        _explorer.NewFileRequested += NewFileAt;
        _explorer.NewFolderRequested += NewFolderAt;
        _explorer.DeleteRequested += DeleteAt;

        RefreshTree();
    }

    private void AddToolbarButton(ToolBar toolbar, string text, Action action, string iconName = null)
    {
        var button = new Button { ToolTip = text, Padding = new Thickness(5) };

        if (!string.IsNullOrEmpty(iconName))
        {
            var stack = new StackPanel { Orientation = Orientation.Horizontal };

            var img = new Image
            {
                Source = new BitmapImage(new Uri($"pack://application:,,,/Resources/Icons/{iconName}", UriKind.Absolute)),
                Width = 16,
                Height = 16
            };

            var label = new TextBlock
            {
                Text = text,
                Margin = new Thickness(5, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            stack.Children.Add(img);
            stack.Children.Add(label);

            button.Content = stack;
        }
        else
        {
            button.Content = text;
        }

        button.Click += (s, e) => action();
        toolbar.Items.Add(button);
    }


    private void PopulatePorts(ComboBox comboBox)
    {
        comboBox.Items.Clear();
        var ports = SerialPort.GetPortNames();
        foreach (var port in ports)
        {
            comboBox.Items.Add(port);
        }
        if (ports.Contains(_port))
        {
            comboBox.SelectedItem = _port;
        }
    }

    private void OnPortChanged(string port)
    {
        if (string.IsNullOrEmpty(port)) return;
        _port = port;
        _ampy = new AmpyManager(_port);
        _portLabel.Content = $"Port: {_port}";
        RefreshTree();
    }

    private void HealthCheck()
    {
        PopulatePorts((ComboBox)((ToolBar)Content).Items[1] as ComboBox);
        var isConnected = _ampy.Ping();
        _statusLabel.Content = isConnected ? "✅ Connected" : "⚠ Disconnected";
        _connectButton.IsEnabled = !isConnected;
    }

    private void TryConnect(string port)
    {
        if (string.IsNullOrEmpty(port))
        {
            MessageBox.Show("Please select a port first", "No Port", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _port = port;
        _ampy = new AmpyManager(_port);

        if (_ampy.Ping())
        {
            _statusLabel.Content = "✅ Connected";
            _portLabel.Content = $"Port: {_port}";
            RefreshTree();
            _connectButton.IsEnabled = false;
        }
        else
        {
            MessageBox.Show($"Unable to connect to {_port}", "Connect Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RefreshTree()
    {
        try
        {
            var walkList = _ampy.Walk("/");
            _explorer.PopulateFromWalk(walkList);
            _statusLabel.Content = "✅ Connected";
        }
        catch (AmpyError ex)
        {
            _statusLabel.Content = $"⚠ {ex.Message}";
        }
    }

    private void OpenPath(string path)
    {
        try
        {
            if (_ampy.IsDir(path)) return;
            
            // Check if file is already open
            foreach (TabItem tab in _tabControl.Items)
            {
                if (tab.Content is EditorTab openEditor && openEditor.RemotePath == path)
                {
                    _tabControl.SelectedItem = tab;
                    return;
                }
            }

            var content = _ampy.GetFile(path);
            var editor = new EditorTab(path, content);
            editor.ModifiedChanged += isModified => MarkTabModified(path, isModified);
            
            var tabItem = new TabItem
            {
                Header = Path.GetFileName(path),
                Content = editor,
                Tag = path
            };
            
            _tabControl.Items.Add(tabItem);
            _tabControl.SelectedItem = tabItem;
        }
        catch (AmpyError ex)
        {
            MessageBox.Show(ex.Message, "Open failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void NewFileAt(string path)
    {
        try
        {
            if (!_ampy.IsDir(path))
            {
                path = Path.GetDirectoryName(path) ?? "/";
            }

            var newPath = (path.TrimEnd('/') + "/untitled.py").Replace("//", "/");
            _ampy.PutFile(newPath, "");
            
            RefreshTree();
            OpenPath(newPath);
        }
        catch (AmpyError ex)
        {
            MessageBox.Show(ex.Message, "New File Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void NewFolderAt(string path)
    {
        try
        {
            if (!_ampy.IsDir(path))
            {
                path = Path.GetDirectoryName(path) ?? "/";
            }

            var newPath = (path.TrimEnd('/') + "/NewFolder").Replace("//", "/");
            _ampy.MkDir(newPath);
            
            RefreshTree();
        }
        catch (AmpyError ex)
        {
            MessageBox.Show(ex.Message, "New Folder Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void DeleteSelected()
    {
        var selectedItem = _explorer.SelectedItem as TreeViewItem;
        if (selectedItem == null)
        {
            MessageBox.Show("Please select a file or folder to delete.", "Delete", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var path = selectedItem.Tag as string;
        if (!string.IsNullOrEmpty(path))
        {
            DeleteAt(path);
        }
    }

    private void DeleteAt(string path)
    {
        try
        {
            var isDir = _ampy.IsDir(path);
            var message = $"Delete {(isDir ? "folder" : "file")} '{path}'?";
            
            if (MessageBox.Show(message, "Delete", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                if (isDir)
                {
                    _ampy.RmDir(path);
                }
                else
                {
                    _ampy.Rm(path);
                }
                
                // Close any open tabs for this path
                for (int i = _tabControl.Items.Count - 1; i >= 0; i--)
                {
                    var tab = _tabControl.Items[i] as TabItem;
                    if (tab?.Tag as string == path)
                    {
                        _tabControl.Items.RemoveAt(i);
                    }
                }
                
                RefreshTree();
            }
        }
        catch (AmpyError ex)
        {
            MessageBox.Show(ex.Message, "Delete failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void UploadFile()
    {
        var dialog = new OpenFileDialog();
        if (dialog.ShowDialog() == true)
        {
            var remoteDir = "/";
            var inputDialog = new InputDialog("Remote Destination", "Remote directory (e.g., /lib or /):", "/");
            if (inputDialog.ShowDialog() == true)
            {
                remoteDir = inputDialog.ResponseText.Trim();
                try
                {
                    _ampy.UploadFile(dialog.FileName, remoteDir);
                    RefreshTree();
                    ShowStatusMessage($"Uploaded to {remoteDir}", 3000);
                }
                catch (AmpyError ex)
                {
                    MessageBox.Show(ex.Message, "Upload failed", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }
    }
    private void DownloadAll()
    {
        var dialog = new Ookii.Dialogs.Wpf.VistaFolderBrowserDialog();
        if (dialog.ShowDialog() == true)
        {
            _ampy.DownloadAll(dialog.SelectedPath, "/");
            ShowStatusMessage($"Downloaded all files to {dialog.SelectedPath}", 5000);
        }
    }
    private void SaveCurrent()
    {
        if (_tabControl.SelectedItem is TabItem tab && tab.Content is EditorTab editor)
        {
            try
            {
                _ampy.PutFile(editor.RemotePath, editor.GetContent());
                editor.MarkSaved();
                ShowStatusMessage($"Saved {editor.RemotePath}", 3000);
            }
            catch (AmpyError ex)
            {
                MessageBox.Show(ex.Message, "Save failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    private void MarkTabModified(string path, bool modified)
    {
        foreach (TabItem tab in _tabControl.Items)
        {
            if (tab.Content is EditorTab editor && editor.RemotePath == path)
            {
                tab.Header = Path.GetFileName(path) + (modified ? " *" : "");
                break;
            }
        }
    }

    private void UpdateSaveButtonState()
    {
        // This would enable/disable the save button based on the current tab's modified state
        // Implementation depends on how you reference the save button
    }

    private void ShowStatusMessage(string message, int timeoutMs)
    {
        _statusLabel.Content = message;
        var timer = new System.Timers.Timer(timeoutMs) { AutoReset = false };
        timer.Elapsed += (s, e) => Dispatcher.Invoke(() => HealthCheck());
        timer.Start();
    }

    protected override void OnClosed(EventArgs e)
    {
        _healthTimer.Stop();
        _healthTimer.Dispose();
        base.OnClosed(e);
    }
}

// Helper class for input dialog
public class InputDialog : Window
{
    private readonly TextBox _textBox;
    
    public string ResponseText => _textBox.Text;

    public InputDialog(string title, string prompt, string defaultValue = "")
    {
        Title = title;
        Width = 300;
        Height = 150;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var stack = new StackPanel { Margin = new Thickness(10) };
        Content = stack;

        stack.Children.Add(new Label { Content = prompt });

        _textBox = new TextBox { Text = defaultValue, Margin = new Thickness(0, 5, 0, 10) };
        stack.Children.Add(_textBox);

        var buttonPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        stack.Children.Add(buttonPanel);

        var okButton = new Button { Content = "OK", IsDefault = true, Width = 70 };
        okButton.Click += (s, e) => { DialogResult = true; Close(); };
        buttonPanel.Children.Add(okButton);

        var cancelButton = new Button { Content = "Cancel", IsCancel = true, Width = 70, Margin = new Thickness(5, 0, 0, 0) };
        cancelButton.Click += (s, e) => { DialogResult = false; Close(); };
        buttonPanel.Children.Add(cancelButton);
    }
}