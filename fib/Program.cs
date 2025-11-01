using System.CommandLine;
using System.IO;
using System.Linq;

// אפשרויות פקודה
var bundleOption = new Option<FileInfo>("--output", "file path and name");
var languageOption = new Option<string>("--language", "List of programming languages to include") { IsRequired = true };
var noteOption = new Option<bool>("--note", "Include source file info as comments");
var sortOption = new Option<string>("--sort", () => "name", "Sort by 'name' or 'type'");
var removeEmptyOption = new Option<bool>("--remove-empty-lines", "Remove empty lines");
var authorOption = new Option<string>("--author", "Author name");

// פקודת bundle
var bundleCommand = new Command("bundle", "Bundle code files to a single file");
bundleCommand.AddOption(bundleOption);
bundleCommand.AddOption(languageOption);
bundleCommand.AddOption(noteOption);
bundleCommand.AddOption(sortOption);
bundleCommand.AddOption(removeEmptyOption);
bundleCommand.AddOption(authorOption);

// Handler של הפקודה
bundleCommand.SetHandler((output, language, note, sort, removeEmpty, author) =>
{
    try
    {
        // 1️⃣ צור את הקובץ
        using var bundleFile = File.CreateText(output.FullName);

        // 2️⃣ הוסף שם המחבר אם סופק
        if (!string.IsNullOrEmpty(author))
            bundleFile.WriteLine($"// Author: {author}");

        // 3️⃣ קח את כל הקבצים בתיקיה
        string folderPath = Directory.GetCurrentDirectory();
        var filteredFiles = Directory.GetFiles(folderPath, "*.*", SearchOption.AllDirectories)
            .Where(f => !f.ToLower().Contains("bin") && !f.ToLower().Contains("debug"))
            .Where(f => language.ToLower() == "all" ||
                        language.Split(',').Select(x => x.Trim().ToLower())
                                .Contains(Path.GetExtension(f).TrimStart('.').ToLower()))
            .Where(f => !f.EndsWith(output.Name, StringComparison.OrdinalIgnoreCase)); // ⚠️ סינון הקובץ עצמו

        // 4️⃣ מיין לפי א"ב של שם קובץ או סוג
        filteredFiles = sort.ToLower() == "type"
            ? filteredFiles.OrderBy(f => Path.GetExtension(f))
            : filteredFiles.OrderBy(f => Path.GetFileName(f));

        // 5️⃣ עבור כל קובץ, קרא את התוכן והוסף ל-bundle
        foreach (var file in filteredFiles)
        {
            if (note)
                bundleFile.WriteLine($"// File: {file}");

            var lines = File.ReadAllLines(file);
            if (removeEmpty)
                lines = lines.Where(line => !string.IsNullOrWhiteSpace(line)).ToArray();

            foreach (var line in lines)
                bundleFile.WriteLine(line);

            bundleFile.WriteLine(); // הפרדה בין קבצים
        }

        Console.WriteLine("File was created successfully.");
    }
    catch (DirectoryNotFoundException)
    {
        Console.WriteLine("File path is not valid");
    }

}, bundleOption, languageOption, noteOption, sortOption, removeEmptyOption, authorOption);

// ✅ פקודת create-rsp
var createRspCommand = new Command("create-rsp", "Create a response file for bundle command");

createRspCommand.SetHandler(() =>
{
    // שאלות למשתמש
    Console.WriteLine("Enter language(s) (comma separated) or 'all':");
    string language = Console.ReadLine() ?? "all";

    Console.WriteLine("Enter output file path:");
    string output = Console.ReadLine() ?? "bundle.txt";

    Console.WriteLine("Add source note? (yes/no):");
    string note = Console.ReadLine()?.ToLower() == "yes" ? "--note" : "";

    Console.WriteLine("Sort by (name/type), default 'name':");
    string sort = Console.ReadLine();
    sort = string.IsNullOrWhiteSpace(sort) ? "" : $"--sort {sort}";

    Console.WriteLine("Remove empty lines? (yes/no):");
    string removeEmptyLines = Console.ReadLine()?.ToLower() == "yes" ? "--remove-empty-lines" : "";

    Console.WriteLine("Enter author name (optional):");
    string author = Console.ReadLine();
    author = string.IsNullOrWhiteSpace(author) ? "" : $"--author \"{author}\"";

    // צור תוכן קובץ rsp
    string rspContent = $"bundle --language {language} --output \"{output}\" {note} {sort} {removeEmptyLines} {author}".Trim();

    string rspFileName = "bundle-response.rsp";
    File.WriteAllText(rspFileName, rspContent);
    Console.WriteLine($"Response file '{rspFileName}' created!");
});

// Root command
var rootCommand = new RootCommand("Root command for File Bundle CLI");
rootCommand.AddCommand(bundleCommand);
rootCommand.AddCommand(createRspCommand);

// הפעלת CLI
rootCommand.InvokeAsync(args);

