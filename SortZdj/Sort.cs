using System.Net;
using MetadataExtractor;
using MetadataExtractor.Formats.Exif;
using System.Runtime.Serialization.Json;

namespace SortZdj;

public class Sort
{
    
    public static void CopyByLocation(FileSystemEventArgs e)
    {
        var gpsDirectory = ImageMetadataReader.ReadMetadata(e.FullPath)
            .OfType<GpsDirectory>()
            .FirstOrDefault();
        GeoLocation geoLocation;
        if (gpsDirectory == null)
        {
            Console.WriteLine($"Couldn't find location for image: {e.FullPath}, (No such exif data)");
            return;
        }
        var succes = gpsDirectory.TryGetGeoLocation(out geoLocation);
        if (!succes)
        {
            Console.WriteLine($"Couldn't find location for image: {e.FullPath}");
            return;
        }
        WebClient webClient = new WebClient();
        
        webClient.Headers.Add("User-Agent: Other");
        byte[] jsonData;
        try
        {
            jsonData =
                webClient.DownloadData(
                    $"http://nominatim.openstreetmap.org/reverse?format=json&lat={geoLocation.Latitude}&lon={geoLocation.Longitude}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Couldn't find location for image: {e.FullPath} Cause: {ex.Message}");
            return;
        }

        DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(RootObject));
        RootObject? rootObject = (RootObject?)ser.ReadObject(new MemoryStream(jsonData));

        if (rootObject == null || rootObject.address == null || rootObject.address.country == null || rootObject.address.city == null)
        {
            Console.WriteLine($"Couldn't find obtain location for image: {e.FullPath}");
            return;
        }
        
        string based = System.IO.Directory.GetParent(e.FullPath.Substring(0, e.FullPath.Length - e.Name.Length)).Parent.FullName;
        var targetDir = Path.Combine(based, "Wynik", rootObject.address.country , rootObject.address.city);
        Copy(e, targetDir);
    }

    public static void CopyByTime(FileSystemEventArgs e)
    {
        var directories = ImageMetadataReader.ReadMetadata(e.FullPath);
        var subIfdDirectory = directories.OfType<ExifSubIfdDirectory>().FirstOrDefault();
        string? dateTime = subIfdDirectory?.GetDescription(ExifDirectoryBase.TagDateTimeOriginal);
        if (dateTime == null)
        {
            var gpsDirectory = ImageMetadataReader.ReadMetadata(e.FullPath)
                .OfType<GpsDirectory>()
                .FirstOrDefault();
            dateTime = gpsDirectory?.GetDescription(GpsDirectory.TagDateStamp);
            if (dateTime == null)
            {
                Console.WriteLine($"Couldn't find datetime for image: {e.FullPath}");
                return;
            }
        }
        dateTime = dateTime.Split(" ")[0];
        string[] dateTimeTok = dateTime.Split(":");
        
        string based = System.IO.Directory.GetParent(e.FullPath.Substring(0, e.FullPath.Length - e.Name.Length)).Parent.FullName;
        var targetDir = Path.Combine(based, "Wynik", dateTimeTok[0],  dateTimeTok[1], dateTimeTok[2]);
        Copy(e, targetDir);
    }

    public static void Copy(FileSystemEventArgs e, string targetDir)
    {
        if (!System.IO.Directory.Exists(targetDir))
        {
            System.IO.Directory.CreateDirectory(targetDir);
        }

        if (e.Name == null)
        {
            Console.WriteLine($"Exiting copy Cause: {e.FullPath} is not a file");
            return;
        }

        try
        {
            File.Copy(e.FullPath, Path.Combine(targetDir, Path.GetFileName(e.Name)));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Couldn't process image: {e.FullPath} Cause: {ex.Message}");
        }
    }
}