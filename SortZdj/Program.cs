using System.IO.Compression;

namespace SortZdj;

class  Program
{
	static void Main()
	{
		
		var currentDir = Directory.GetCurrentDirectory();
		var watchedDir = Path.Combine(Directory.GetParent(currentDir).Parent.Parent.FullName, "obserwowany folder");
		using var watcher = new FileSystemWatcher(watchedDir);
		watcher.NotifyFilter = NotifyFilters.FileName;
		Console.WriteLine($"Watching {watchedDir}");
		watcher.Filter = "*.*";
		watcher.Created += OnCreated;
		
		watcher.IncludeSubdirectories = true;
		watcher.EnableRaisingEvents = true;
		
		Console.WriteLine("Press enter to exit.");
		Console.ReadLine();
	}

	private static void OnCreated(object sender, FileSystemEventArgs e)
	{
		var ext = Path.GetExtension(e.FullPath).ToLower();
		var dirPath = e.FullPath.Substring(0, e.FullPath.Length - ext.Length);
		if (".zip".Contains(ext))
		{
			ZipFile.ExtractToDirectory(e.FullPath, dirPath, false);
		}
		if (".tar".Contains(ext))
		{
			if (!Directory.Exists(dirPath))
			{
				Directory.CreateDirectory(dirPath);
			}
			System.Formats.Tar.TarFile.ExtractToDirectory(e.FullPath, dirPath,  false);
		}
		if (".png .jpgs .jpeg".Contains(ext))
		{
			Sort.CopyByTime(e);
			Sort.CopyByLocation(e);
		}
	}
}