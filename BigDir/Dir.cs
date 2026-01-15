namespace BigDir;

class Dir
{
    private static long _filesProcessed = 0;
    private static StreamWriter? _logWriter;

    public static void Run()
    {
        string root = @"C:\";
        string logFile = "scan.log";

        Console.WriteLine("Scanning directories (bottom-up)...");

        try
        {
            _logWriter = new StreamWriter(logFile) { AutoFlush = true };
            ProcessDirectoriesBottomUp(root);
        }
        catch (Exception ex)
        {
            Log($"Error at root: {ex.Message}");
        }
        finally
        {
            _logWriter?.Dispose();
        }

        Console.WriteLine();
        Console.WriteLine($"Done. Total files processed: {_filesProcessed:N0}");
    }

    static void ProcessDirectoriesBottomUp(string root)
    {
        var stack = new Stack<(string path, bool visited)>();
        var dirSizes = new Dictionary<string, long>();

        stack.Push((root, false));

        while (stack.Count > 0)
        {
            var (path, visited) = stack.Pop();

            if (!visited)
            {
                // Push back marked as visited
                stack.Push((path, true));

                try
                {
                    foreach (var dir in Directory.EnumerateDirectories(path))
                        stack.Push((dir, false));
                }
                catch { }
            }
            else
            {
                // Compute size now (all subdirectories already processed)
                long size = 0;

                // Files
                try
                {
                    foreach (var file in Directory.EnumerateFiles(path))
                    {
                        try
                        {
                            FileInfo info = new FileInfo(file);
                            size += info.Length;

                            long total = Interlocked.Increment(ref _filesProcessed);
                            if (total % 500 == 0) // throttle updates
                                Console.Write($"\rFiles processed: {total:N0}  ");
                        }
                        catch { }
                    }
                }
                catch { }

                // Add subdirectory sizes
                try
                {
                    foreach (var dir in Directory.EnumerateDirectories(path))
                    {
                        if (dirSizes.TryGetValue(dir, out long subSize))
                            size += subSize;
                    }
                }
                catch { }

                dirSizes[path] = size;

                const long LIMIT = 200L * 1024L * 1024L;
                if (size >= LIMIT)
                    Log($"{BytesToReadable(size)} -> {path}");
            }
        }
    }

    static string BytesToReadable(long bytes)
    {
        double gb = bytes / 1024.0 / 1024.0 / 1024.0;
        double mb = bytes / 1024.0 / 1024.0;

        if (gb >= 1)
            return $"{gb:F2} GB";

        return $"{mb:F2} MB";
    }

    static void Log(string message)
    {
        Console.WriteLine(message);
        _logWriter?.WriteLine(message);
    }
}