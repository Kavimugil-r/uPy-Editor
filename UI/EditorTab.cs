using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;


public class EditorTab : RichTextBox
{
    public event Action<bool>? ModifiedChanged;

    private string _originalContent;
    private bool _modified;
    public string RemotePath { get; }

    public EditorTab(string path, string content)
    {
        RemotePath = path;
        _originalContent = content;
        Document.Blocks.Clear();
        Document.Blocks.Add(new Paragraph(new Run(content)));
        TextChanged += OnTextChanged;
        ModifiedChanged?.Invoke(false);
    }

    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        var newContent = new TextRange(Document.ContentStart, Document.ContentEnd).Text;
        var isModified = newContent != _originalContent;

        if (isModified != _modified)
        {
            _modified = isModified;
            ModifiedChanged?.Invoke(isModified);
        }
    }

    public bool IsModified() => _modified;

    public void MarkSaved()
    {
        _originalContent = new TextRange(Document.ContentStart, Document.ContentEnd).Text;
        _modified = false;
        ModifiedChanged?.Invoke(false);
    }

    public string GetContent() => new TextRange(Document.ContentStart, Document.ContentEnd).Text;


}