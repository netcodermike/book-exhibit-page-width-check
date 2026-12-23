using System.Text.Json;

try
{
    if (args.Length != 1)
        throw new ArgumentException("Pass one path to a JSON input file, such as sample.json.");
    string path = Path.GetFullPath(args[0]);
    using var data = JsonDocument.Parse(File.ReadAllText(path));
    CheckFields(data.RootElement);
    Console.WriteLine(JsonSerializer.Serialize(
        Analyze(data.RootElement),
        new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or FormatException
                               or ArgumentException or InvalidOperationException
                               or KeyNotFoundException or ArithmeticException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static string RequiredText(JsonElement item, string property)
{
    string? value = item.GetProperty(property).GetString();
    if (string.IsNullOrWhiteSpace(value))
        throw new ArgumentException($"{property} needs a value.");
    return value;
}

static void CheckFields(JsonElement node)
{
    if (node.ValueKind == JsonValueKind.Array)
    {
        foreach (var item in node.EnumerateArray()) CheckFields(item);
    }
    else if (node.ValueKind == JsonValueKind.Object)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in node.EnumerateObject())
        {
            if (!keys.Add(field.Name)) throw new ArgumentException($"Duplicate field: {field.Name}");
            CheckFields(field.Value);
        }
    }
}

static object Analyze(JsonElement input)
{
    double openingWidth = input.GetProperty("displayWidthCm").GetDouble();
    if (!double.IsFinite(openingWidth) || openingWidth <= 0)
        throw new ArgumentException("displayWidthCm must be finite and greater than zero.");

    var ids = new HashSet<string>(StringComparer.Ordinal);
    double widest = 0;
    var displays = new List<object>();
    int withinLimitCount = 0;
    foreach (JsonElement book in input.GetProperty("books").EnumerateArray())
    {
        string title = RequiredText(book, "title");
        double leftWidth = book.GetProperty("leftWidthCm").GetDouble();
        double rightWidth = book.GetProperty("rightWidthCm").GetDouble();
        double requestedAngle = book.GetProperty("openingDegrees").GetDouble();
        double flatWidth = leftWidth + rightWidth;
        if (!ids.Add(title))
            throw new ArgumentException($"Book {title} is listed twice.");
        if (!double.IsFinite(flatWidth) || leftWidth <= 0 || rightWidth <= 0)
            throw new ArgumentException($"{title} requires positive widths with a finite sum.");
        if (!double.IsFinite(requestedAngle) || requestedAngle < 0 || requestedAngle > 180)
            throw new ArgumentException($"{title} requires an opening angle from 0 to 180 degrees.");

        double width = flatWidth * Math.Sin(requestedAngle * (Math.PI / 360));
        double clearance = openingWidth - width;
        double scale = Math.Max(openingWidth, width);
        if (Math.Abs(clearance) <= scale * 4e-16)
            clearance = 0;
        double maxAngle = openingWidth >= flatWidth ? 180 : (360 / Math.PI) * Math.Asin(openingWidth / flatWidth);
        bool withinLimit = clearance >= 0;
        if (withinLimit)
            withinLimitCount++;

        widest = Math.Max(widest, width);
        displays.Add(new
        {
            Title = title,
            OpeningDegrees = requestedAngle,
            ProjectedWidthCm = width,
            ClearanceCm = clearance,
            MaximumOpeningDegrees = maxAngle,
            WithinLimit = withinLimit
        });
    }

    return new { MinimumDisplayWidthCm = widest, DisplayWidthCm = openingWidth, WithinLimitCount = withinLimitCount, BookCount = displays.Count, Books = displays };
}
