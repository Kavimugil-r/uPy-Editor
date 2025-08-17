using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

public class FileExplorer : TreeView
{
    public event Action<string>? OpenRequested;
    public event Action<string>? NewFileRequested;
    public event Action<string>? NewFolderRequested;
    public event Action<string>? DeleteRequested;

    public FileExplorer()
    {
        SelectedItemChanged += OnSelectedItemChanged;
        MouseDoubleClick += OnDoubleClick;
        ContextMenu = new ContextMenu();
        InitializeContextMenu();
    }

    private void InitializeContextMenu()
    {
        var openItem = new MenuItem { Header = "Open" };
        openItem.Click += (s, e) => OpenRequested?.Invoke(GetSelectedPath());
        
        var newFileItem = new MenuItem { Header = "New File" };
        newFileItem.Click += (s, e) => NewFileRequested?.Invoke(GetSelectedPath());
        
        var newFolderItem = new MenuItem { Header = "New Folder" };
        newFolderItem.Click += (s, e) => NewFolderRequested?.Invoke(GetSelectedPath());
        
        var deleteItem = new MenuItem { Header = "Delete" };
        deleteItem.Click += (s, e) => DeleteRequested?.Invoke(GetSelectedPath());

        ContextMenu.Items.Add(openItem);
        ContextMenu.Items.Add(newFileItem);
        ContextMenu.Items.Add(newFolderItem);
        ContextMenu.Items.Add(new Separator());
        ContextMenu.Items.Add(deleteItem);
    }

    public void PopulateFromWalk(List<(string DirPath, List<string> Dirs, List<string> Files)> walkList)
    {
        Items.Clear();
        var rootItem = new TreeViewItem { Header = "/", Tag = "/" };
        Items.Add(rootItem);

        foreach (var (dirPath, dirs, files) in walkList.OrderBy(x => x.DirPath))
        {
            var parent = FindOrCreateParentItem(dirPath);
            
            foreach (var dir in dirs)
            {
                var path = (dirPath.TrimEnd('/') + "/" + dir).Replace("//", "/");
                var item = new TreeViewItem { Header = dir, Tag = path };
                parent.Items.Add(item);
            }

            foreach (var file in files)
            {
                var path = (dirPath.TrimEnd('/') + "/" + file).Replace("//", "/");
                var item = new TreeViewItem { Header = file, Tag = path };
                parent.Items.Add(item);
            }
        }
    }

    private TreeViewItem FindOrCreateParentItem(string dirPath)
    {
        if (dirPath == "/") return (TreeViewItem)Items[0];

        var parts = dirPath.Trim('/').Split('/');
        var currentItem = (TreeViewItem)Items[0];

        foreach (var part in parts)
        {
            var found = currentItem.Items.Cast<TreeViewItem>()
                .FirstOrDefault(i => i.Header.ToString() == part);

            if (found == null)
            {
                var path = string.Join("/", parts.Take(Array.IndexOf(parts, part) + 1));
                found = new TreeViewItem { Header = part, Tag = "/" + path };
                currentItem.Items.Add(found);
            }

            currentItem = found;
        }

        return currentItem;
    }

    private void OnSelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        // Selection changed logic if needed
    }

    private void OnDoubleClick(object sender, MouseButtonEventArgs e)
    {
        var path = GetSelectedPath();
        if (!string.IsNullOrEmpty(path))
        {
            OpenRequested?.Invoke(path);
        }
    }

    private string GetSelectedPath()
    {
        return (SelectedItem as TreeViewItem)?.Tag as string ?? "/";
    }
}