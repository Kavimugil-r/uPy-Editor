using System;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;


public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var app = new Application();
        var mainWindow = new MainWindow();
        app.Run(mainWindow);
    }
}

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        
        // Set application-wide styles
        Resources.Add("WindowBackground", "#f3fff3");
        Resources.Add("TreeBackground", "#f7fff7");
        Resources.Add("EditorBackground", "#ffffff");
        Resources.Add("ToolbarBackground", "#e4ffe4");
        Resources.Add("StatusBarBackground", "#e8ffe8");
    }
}