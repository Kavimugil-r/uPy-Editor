using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

public class AmpyError : Exception
{
    public AmpyError(string message) : base(message) { }
}

public class AmpyManager
{
    private string _port;
    private int _baud;
    private int _timeout;

    public AmpyManager(string port = "COM3", int baud = 115200, int timeout = 7)
    {
        _port = port;
        _baud = baud;
        _timeout = timeout * 1000; // Convert to milliseconds
    }

    private (int ExitCode, string StdOut, string StdErr) RunAmpy(params string[] args)
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "ampy",
                Arguments = $"--port {_port} --baud {_baud} {string.Join(" ", args)}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        try
        {
            process.Start();
            if (!process.WaitForExit(_timeout))
            {
                process.Kill();
                return (1, "", "Timeout");
            }

            return (
                process.ExitCode,
                process.StandardOutput.ReadToEnd().Trim(),
                process.StandardError.ReadToEnd().Trim()
            );
        }
        catch (Exception ex)
        {
            return (1, "", $"Exception: {ex.Message}");
        }
    }

    public bool Ping()
    {
        var result = RunAmpy("ls", "/");
        return result.ExitCode == 0;
    }

    public List<string> ListDir(string path = "/")
    {
        var result = RunAmpy("ls", path);
        if (result.ExitCode != 0)
        {
            throw new AmpyError(result.StdErr ?? "Failed to list directory");
        }
        return result.StdOut.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    public bool IsDir(string path)
    {
        var result = RunAmpy("ls", path);
        return result.ExitCode == 0 && (result.StdOut.Trim() != "" || result.StdErr.Trim() == "");
    }

    public List<(string DirPath, List<string> Dirs, List<string> Files)> Walk(string root = "/")
    {
        var stack = new Stack<string>();
        stack.Push(root.TrimEnd('/') == "" ? "/" : root.TrimEnd('/'));
        var results = new List<(string, List<string>, List<string>)>();

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            List<string> entries;
            
            try
            {
                entries = ListDir(current);
            }
            catch
            {
                entries = new List<string>();
            }

            var dirs = new List<string>();
            var files = new List<string>();

            foreach (var name in entries)
            {
                var fullPath = (current.TrimEnd('/') + "/" + name).Replace("//", "/");
                if (IsDir(fullPath))
                {
                    dirs.Add(name);
                    stack.Push(fullPath);
                }
                else
                {
                    files.Add(name);
                }
            }

            results.Add((current, dirs.OrderBy(x => x).ToList(), files.OrderBy(x => x).ToList()));
        }

        return results;
    }

    public string GetFile(string remotePath)
    {
        var result = RunAmpy("get", remotePath);
        if (result.ExitCode != 0)
        {
            throw new AmpyError(result.StdErr ?? $"Failed to get {remotePath}");
        }
        return result.StdOut;
    }

    public void PutFile(string remotePath, string content)
    {
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile, content, Encoding.UTF8);
            var result = RunAmpy("put", tempFile, remotePath);
            if (result.ExitCode != 0)
            {
                throw new AmpyError(result.StdErr ?? $"Failed to put {remotePath}");
            }
        }
        finally
        {
            try { File.Delete(tempFile); } catch { }
        }
    }

    public void MkDir(string remotePath)
    {
        var result = RunAmpy("mkdir", remotePath);
        if (result.ExitCode != 0)
        {
            throw new AmpyError(result.StdErr ?? $"Failed to mkdir {remotePath}");
        }
    }

    public void Rm(string remotePath)
    {
        var result = RunAmpy("rm", remotePath);
        if (result.ExitCode != 0)
        {
            throw new AmpyError(result.StdErr ?? $"Failed to remove {remotePath}");
        }
    }

    public void RmDir(string remotePath)
    {
        var result = RunAmpy("rmdir", remotePath);
        if (result.ExitCode != 0)
        {
            throw new AmpyError(result.StdErr ?? $"Failed to rmdir {remotePath}");
        }
    }

    public void DownloadAll(string localRoot, string remoteRoot = "/")
    {
        Directory.CreateDirectory(localRoot);
        foreach (var (dirPath, dirs, files) in Walk(remoteRoot))
        {
            var relativePath = dirPath.Substring(remoteRoot.Length).TrimStart('/');
            var destDir = Path.Combine(localRoot, relativePath);
            Directory.CreateDirectory(destDir);

            foreach (var file in files)
            {
                var remoteFilePath = (dirPath.TrimEnd('/') + "/" + file).Replace("//", "/");
                var content = GetFile(remoteFilePath);
                File.WriteAllText(Path.Combine(destDir, file), content, Encoding.UTF8);
            }
        }
    }

    public void UploadFile(string localFile, string remoteDest)
    {
        var remotePath = IsDir(remoteDest) 
            ? (remoteDest.TrimEnd('/') + "/" + Path.GetFileName(localFile)).Replace("//", "/")
            : remoteDest;

        var content = File.ReadAllText(localFile, Encoding.UTF8);
        PutFile(remotePath, content);
    }
}