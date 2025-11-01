using System.CommandLine;
using System.Linq;
var languageOption = new Option<string[]>(
    "--language", "List of programming languages (for example: csharp, cpp, java, py, all)")
{
    IsRequired = true,
    AllowMultipleArgumentsPerToken = true
}; languageOption.AddAlias("-l");
var noteOption = new Option<bool>(
    "--note",
    "Include the source file name and relative path as a comment in the bundle file");
noteOption.AddAlias("-n");
var sortOption = new Option<string>(
    "--sort",
    () => "name",
    "Sort order for copying code files: 'name' (alphabetical by filename) or 'type' (group by language/extension then by name)");
sortOption.AddAlias("-s");
var removeEmptyLinesOption = new Option<bool>(
    "--remove-empty-lines",
    "Remove empty lines from the source code before bundling");
removeEmptyLinesOption.AddAlias("-r");
var authorOption = new Option<string>(
    "--author",
    "Name of the author to include as a comment at the top of the bundle file");
authorOption.AddAlias("-a");
var bundleOption = new Option<FileInfo>("--output", "File path name");
bundleOption.AddAlias("-o");
var bcommand = new Command("bundle", "Bundle code files to a single file");
var createRspCommand = new Command("create-rsp", "Create a response file with a ready bundle command");
var rspOutputOption = new Option<FileInfo>(
    "--output",
    description: "The .rsp file to create (for example: bundle-command.rsp)");
createRspCommand.AddOption(rspOutputOption);
createRspCommand.SetHandler((FileInfo output) =>
{
    Console.WriteLine("🧩 Welcome to the Response File Creator!");
    Console.WriteLine("Let's create your custom bundle command.\n");
    Console.Write("Enter author name: ");
    string author = Console.ReadLine() ?? "";
    if (string.IsNullOrWhiteSpace(author))
    {
        Console.WriteLine("❌ Author name cannot be empty.");
        return;
    }
    Console.Write("Enter languages (comma separated, e.g. csharp,cpp,java,py,all): ");
    string languagesInput = Console.ReadLine() ?? "";
    var languages = languagesInput.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    if (languages.Length == 0)
    {
        Console.WriteLine("❌ You must specify at least one language.");
        return;
    }
    Console.Write("Include note with source path? (yes/no): ");
    string noteInput = Console.ReadLine()?.ToLower() ?? "no";
    bool note = noteInput == "yes" || noteInput == "y";
    Console.Write("Sort files by name or type? (default: name): ");
    string sort = Console.ReadLine()?.ToLower() ?? "name";
    if (sort != "name" && sort != "type")
    {
        Console.WriteLine("❌ Invalid sort option. Use 'name' or 'type'.");
        return;
    }
    Console.Write("Remove empty lines? (yes/no): ");
    string removeInput = Console.ReadLine()?.ToLower() ?? "no";
    bool remove = removeInput == "yes" || removeInput == "y";
    Console.Write("Enter bundle output file name (e.g. bundle.txt): ");
    string bundleFile = Console.ReadLine() ?? "bundle.txt";
    if (string.IsNullOrWhiteSpace(bundleFile))
    {
        Console.WriteLine("❌ Output file name cannot be empty.");
        return;
    }
    string rspPath;
    if (string.IsNullOrWhiteSpace(output.DirectoryName))
        rspPath = Path.Combine(Directory.GetCurrentDirectory(), output.Name);
    else
        rspPath = output.FullName;
    string rspContent = $"bundle --language {string.Join(' ', languages)}" +
                        $"{(note ? " --note" : "")}" +
                        $" --sort {sort}" +
                        $"{(remove ? " --remove-empty-lines" : "")}" +
                        $" --author \"{author}\"" +
                        $" --output \"{bundleFile}\"";
    File.WriteAllText(rspPath, rspContent);
    Console.WriteLine($"\n✅ Response file created: {rspPath}");
    Console.WriteLine("It contains the following command:\n");
    Console.WriteLine(rspContent);
    Console.WriteLine("\nRun it with:");
    Console.WriteLine($"dotnet run -- @\"{output.Name}\"");
}, rspOutputOption);

bcommand.AddOption(bundleOption);
bcommand.AddOption(languageOption);
bcommand.AddOption(sortOption);
bcommand.AddOption(noteOption);
bcommand.AddOption(removeEmptyLinesOption);
bcommand.AddOption(authorOption);
bcommand.SetHandler((output, languages,note,sort, removeEmptyLines, author) =>
{
    Console.WriteLine("Selected languages: " + string.Join(", ", languages));

    if (languages.Contains("all", StringComparer.OrdinalIgnoreCase))
    {
        Console.WriteLine("Including all code files...");
    }
    else
    {
        Console.WriteLine("Including only selected languages...");
    }
    string filePath;
    if (string.IsNullOrWhiteSpace(output.DirectoryName))
    {
        filePath = Path.Combine(Directory.GetCurrentDirectory(), output.Name);
    }
    else
    {
        filePath = output.FullName;
    }
    try
    {
        File.Create(filePath).Close(); 
        Console.WriteLine("File was created");
        if (!string.IsNullOrWhiteSpace(author))
        {
            using var writer = new StreamWriter(filePath, append: true);
            writer.WriteLine("// Author: " + author);
        }
        if (note)
        {
            using var writer = new StreamWriter(filePath, append: true);
            writer.WriteLine("// Source: " + Path.GetFileName(output.FullName));
        }
        var filePaths = Directory.GetFiles(Directory.GetCurrentDirectory(), "*.*", SearchOption.AllDirectories)
    .Where(f => !f.Contains("\\bin\\") && !f.Contains("\\obj\\") && !f.Contains("\\debug\\") && !f.Contains("\\release\\"))
    .Where(f => languages.Contains("all", StringComparer.OrdinalIgnoreCase)
        || languages.Any(lang => Path.GetExtension(f).Equals("." + lang, StringComparison.OrdinalIgnoreCase)))
    .ToList();
        var files = filePaths.Select(f => new FileInfo(f)).ToList();
        files = SortFiles(files, sort).ToList();
        foreach (var file in files)
        {
            Console.WriteLine("Adding file: " + file.Name);

            string[] lines = File.ReadAllLines(file.FullName);

            if (removeEmptyLines)
            {
                lines = lines.Where(line => !string.IsNullOrWhiteSpace(line)).ToArray();
            }
            File.AppendAllLines(filePath, lines);
        }
        Console.WriteLine("✅ Bundling complete!");
    }
    catch (DirectoryNotFoundException)
    {
        Console.WriteLine("Error: File path is invalid");
    }

}, bundleOption, languageOption,noteOption,sortOption, removeEmptyLinesOption, authorOption);
IEnumerable<FileInfo> SortFiles(IEnumerable<FileInfo> files, string sort)
{
    if (string.Equals(sort, "type", StringComparison.OrdinalIgnoreCase))
    {
        var extensionOrder = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { ".cs", 1 },   
            { ".cpp", 2 },  
            { ".cc", 2 },
            { ".c", 2 },
            { ".h", 2 },
            { ".java", 3 }, 
            { ".py", 4 },  
            { ".js", 5 },   
        };
        return files
            .OrderBy(f => {
                var ext = Path.GetExtension(f.Name) ?? "";
                return extensionOrder.TryGetValue(ext, out var ord) ? ord : int.MaxValue;
            })
            .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase);
    }
    else
    {
        return files.OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase);
    }
}
var rootCmnd = new RootCommand("Root command for File Bundler CLI");
rootCmnd.AddCommand(bcommand);
rootCmnd.AddCommand(createRspCommand);
rootCmnd.InvokeAsync(args);