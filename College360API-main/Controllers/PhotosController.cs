using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;

namespace College360API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class PhotosController : ControllerBase
{
    private readonly string _photoDirectory;

    public PhotosController(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configuredDirectory = configuration["PhotoDirectory"];
        _photoDirectory = string.IsNullOrWhiteSpace(configuredDirectory)
            ? Path.GetFullPath(Path.Combine(environment.ContentRootPath, "..", "..", "New folder"))
            : Path.GetFullPath(Path.IsPathRooted(configuredDirectory)
                ? configuredDirectory
                : Path.Combine(environment.ContentRootPath, configuredDirectory));
    }

    [HttpGet]
    public ActionResult<IEnumerable<PhotoFile>> GetPhotos()
    {
        if (!Directory.Exists(_photoDirectory))
        {
            return Problem(title: "Photo directory is unavailable",
                detail: "Configure PhotoDirectory to a directory containing the original photos.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        var orderedFiles = Directory.EnumerateFiles(_photoDirectory)
            .Where(path => string.Equals(Path.GetExtension(path), ".jpg", StringComparison.OrdinalIgnoreCase)
                || string.Equals(Path.GetExtension(path), ".jpeg", StringComparison.OrdinalIgnoreCase))
            .Select(path => Path.GetFileName(path))
            .OrderBy(name => name, NaturalFileNameComparer.Instance)
            .ToArray();

        var photos = orderedFiles
            .Select((name, index) => new { Name = name, Number = index + 1 })
            .Where(photo => !RemovedPhotos.Contains(photo.Number))
            .Select(photo => new PhotoFile(
                photo.Name,
                $"/photoes/{Uri.EscapeDataString(photo.Name)}",
                Captions[photo.Number - 1] ?? photo.Name))
            .ToArray();

        return Ok(photos);
    }



    // Captions follow the API's existing natural filename order. Null entries
    // retain the source filename for the "do not rename" photos.
    private static readonly string?[] Captions =
    [
        "Main Block Entrance",
        "Lobby",
        "Reception Area",
        "Left Side Entrance from Reception",
        null,
        "Office Room Corridor",
        "Staff Restroom – Ground Floor",
        "Principal Room",
        "Way to Amphitheatre, Exit and Lift – Ground Floor",
        "Electric room",
        "CDC",
        "REMOVE",
        "VISCOM",
        "MD Room",
        "Core Space",
        "Inside Core Space",
        "Ground Floor Staircase",
        "1st Floor Staircase",
        "wending mechine",
        "1st Floor Staircase",
        "1st Floor Entrance",
        "Corridor",
        "Delete",
        "EEE Computer Center and IT Staff Room",
        "IT HOD Room",
        "1st Floor IT Gents Restroom",
        "Final Year IT-A Classroom",
        "Third Year IT-A Classroom",
        "PROG LAB",
        null,
        "DS (Data Structure) Laboratory and 1st Floor Stairs",
        "EEE Corridor",
        "ECE HOD Room",
        "Final Year EEE Classroom",
        "3rd Year EEE Classroom",
        "2nd year EEE Classroom",
        "EEE HOD CABIN",
        "2nd Floor Entrance",
        "MBA Classroom",
        "Second Floor Corridor",
        "2nd Floor Staircase",
        "1st Floor Staircase to 2nd Floor",
        "staff restroom 3rd floor",
        "GD Hall",
        "AIML HOD Room",
        "Final Year IT-B / Third Year IT-B",
        "2nd Year IT-B",
        "Sangamam Hall",
        null,
        "BME Lab Corridor",
        "BME Laboratory",
        "BME Corridor",
        "BME Lab",
        "BME HOD Room",
        "2nd Year CSE",
        "REMOVE",
        "REMOVE",
        "REMOVE"
    ];

    private static readonly HashSet<int> RemovedPhotos = [12, 23, 56, 57, 58];

    public sealed record PhotoFile(string FileName, string ImagePath, string Caption);

    private sealed class NaturalFileNameComparer : IComparer<string>
    {
        public static NaturalFileNameComparer Instance { get; } = new();
        private static readonly Regex Parts = new("(\\d+)", RegexOptions.Compiled);

        public int Compare(string? left, string? right)
        {
            if (ReferenceEquals(left, right)) return 0;
            if (left is null) return -1;
            if (right is null) return 1;

            var leftParts = Parts.Split(left);
            var rightParts = Parts.Split(right);
            for (var index = 0; index < Math.Min(leftParts.Length, rightParts.Length); index++)
            {
                var leftIsNumber = BigInteger.TryParse(leftParts[index], NumberStyles.None, CultureInfo.InvariantCulture, out var leftNumber);
                var rightIsNumber = BigInteger.TryParse(rightParts[index], NumberStyles.None, CultureInfo.InvariantCulture, out var rightNumber);
                var comparison = leftIsNumber && rightIsNumber
                    ? leftNumber.CompareTo(rightNumber)
                    : StringComparer.OrdinalIgnoreCase.Compare(leftParts[index], rightParts[index]);
                if (comparison != 0) return comparison;
            }

            var lengthComparison = leftParts.Length.CompareTo(rightParts.Length);
            if (lengthComparison != 0) return lengthComparison;
            var caseInsensitiveTie = StringComparer.OrdinalIgnoreCase.Compare(left, right);
            return caseInsensitiveTie != 0 ? caseInsensitiveTie : StringComparer.Ordinal.Compare(left, right);
        }
    }
}
