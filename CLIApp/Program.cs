using System.CommandLine;

var rootCommand = new RootCommand("Root command for file bundler CLI");

var outputBundleOption = new Option<FileInfo>(
    aliases: new[] { "--output", "-o" },
    description: "File path and name"
    );

var languageBundleOption = new Option<List<string>>(
    aliases: new[] { "--language", "-l" },
    description: "List of programming languages. Use 'all' to include every code file."
    )
{
    IsRequired = true
};

var noteBundleOption = new Option<bool>(
    aliases: new[] { "--note", "-n" },
    description: "Include the source file path as a comment in the bundle",
    getDefaultValue: () => false
    );

var sortBundleOption = new Option<string>(
    aliases: new[] { "--sort", "-s" },
    description: "How to sort the files. 'name'- sort by name, 'type'- sort by type of code"
    );

var removeBundleOption = new Option<bool>(
    aliases: new[] { "--remove-empty-lines", "-r" },
    description: "To remove empty lines",
    getDefaultValue: () => false
    );

var authorBundleOption = new Option<string>(
    aliases: new[] { "--author", "-a" },
    description: "Author name"
    );


var bundleCommand = new Command("bundle", "Bundle code files to a single file");

bundleCommand.SetHandler((FileInfo output, List<string> language, bool note, string sort, bool remove, string author) =>
{
    BundleFiles(output, language, note, sort, remove, author);

}, outputBundleOption, languageBundleOption, noteBundleOption, sortBundleOption, removeBundleOption, authorBundleOption);

void BundleFiles(FileInfo output, List<string> language, bool note, string sort, bool remove, string author)
{
    try
    {
        FileStream fs = File.Create(output.FullName);
        StreamWriter writer = new StreamWriter(fs);
        if (author != null)
        {
            writer.WriteLine("//author: " + author);
            writer.WriteLine(); 
        }
        string[] allFiles = Directory.GetFiles(Directory.GetCurrentDirectory(), "*.*", SearchOption.AllDirectories)
        .Where(f => !f.Contains("\\bin\\") && !f.Contains("\\obj\\") && !f.Contains("\\debug\\"))
        .ToArray();

        List<string> selectedFiles;

        if (language.Contains("all", StringComparer.OrdinalIgnoreCase))
        {
            selectedFiles = allFiles.ToList();
        }
        else
        {
            selectedFiles = allFiles
                .Where(file =>
                {
                    string ext = Path.GetExtension(file).TrimStart('.').ToLower();
                    return language.Contains(ext, StringComparer.OrdinalIgnoreCase);
                })
                .ToList();
        }
        if (sort == null || sort == "name")
        {
            selectedFiles = selectedFiles
            .OrderBy(file => Path.GetFileName(file))
            .ToList();
        }
        else
        {
            selectedFiles = selectedFiles
            .OrderBy(file => Path.GetExtension(file))
            .ThenBy(file => Path.GetFileName(file))
            .ToList();
        }
        foreach (var file in selectedFiles)
        {
            try
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                string fileName = Path.GetFileName(file);
                string relativePath = Path.GetRelativePath(Directory.GetCurrentDirectory(), file);

                // הוספת הערה מקורית אם נדרש
                if (note)
                {
                      writer.WriteLine($"//{fileName} Source: {relativePath}");
                }

                // כתובת הפרטיטור (לקריאות) בין קבצים
                writer.WriteLine("// ---- Begin  ----");

                // קריאת תוכן הקובץ
                var lines = File.ReadAllLines(file);

                if (remove)
                {
                    foreach (var line in lines)
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                        {
                            writer.WriteLine(line);
                        }
                    }
                }
                else
                {
                    foreach (var line in lines)
                        writer.WriteLine(line);
                }

                writer.WriteLine("// ---- End  ----");
                writer.WriteLine(); // שורה ריקה בין קבצים
            }
            catch (Exception exFile)
            {
                Console.WriteLine($"Warning: Failed to include file '{file}': {exFile.Message}");
            }
        } // end foreach
    }
    catch (DirectoryNotFoundException ex)
    {
        Console.WriteLine("Error: File path is invalid");
    }
}
var createRspCommand = new Command("create-rsp", "Bundle code files to a single file step by step");

rootCommand.AddCommand(bundleCommand);
rootCommand.AddCommand(createRspCommand);
rootCommand.InvokeAsync(args);
